using UnityEngine.Scripting.APIUpdating;
using System;
using System.Globalization;
using System.Reflection;
using UnityEngine;
namespace EB.PSXFramework
{
    [MovedFrom("PSXFramework")]
    public enum PSXCamcorderClock
    {
        SystemClock, SimulatedClock, TapeTime
    }
    [MovedFrom("PSXFramework")]
    public enum PSXCamcorderStyle
    {
        Recording, Playback, SecurityCamera, Custom
    }
    public enum PSXCamcorderTextBackend
    {
        Auto, TextMeshPro, LegacyText
    }
    /// <summary>Updates an existing, non-interactive Canvas. Never creates UI at runtime.</summary>
    [DisallowMultipleComponent, AddComponentMenu("PSX Ultimate Framework/Media/Camcorder Overlay")]
    [MovedFrom("PSXFramework")]
    public sealed class PSXCamcorderOverlay : MonoBehaviour
    {
        [Header("Style")]
        [Tooltip("Choose the displayed camera status.")] public PSXCamcorderStyle style = PSXCamcorderStyle.Recording;
        [Tooltip("Color of the labels, independent of the REC dot.")] public Color textColor = Color.white;
        [Tooltip("Color of the separate recording indicator.")] public Color recordingColor = new Color(1, .35f, .3f);
        [Range(12, 100), Tooltip("Text size at the 1080p reference resolution.")] public int fontSize = 36;
        [Range(.01f, .15f), Tooltip("Screen edge margin at reference resolution.")] public float margin = .045f;
        [Header("Text backend (rebuild Canvas after changing)")]
        [Tooltip("Auto prefers an available TMP font. Legacy Text uses a standard Unity Font.")] public PSXCamcorderTextBackend textBackend;
        [Tooltip("Optional TMP Font Asset, assigned by the Inspector.")] public UnityEngine.Object tmpFontAsset;
        [Tooltip("Font for Legacy Text. Can be Home Video from your local copy.")] public Font fallbackFont;
        [Header("Indicators")]
        [Tooltip("Display framing guides.")] public bool showGuides = true;
        [Tooltip("Display the battery indicator.")] public bool showBattery = true;
        [Tooltip("Display the selected clock's date.")] public bool showDate = true;
        [Tooltip("Display the selected clock's time.")] public bool showTime = true;
        [Tooltip("Display the tape counter.")] public bool showCounter = true;
        [Tooltip("Blink only the dot; REC remains fixed.")] public bool blinkRecord = true;
        [Range(.15f, 3f), Tooltip("Full blink cycles per second.")] public float blinkHz = 1;
        [Range(0, 1), Tooltip("Battery fill fraction.")] public float battery = .8f;
        [Tooltip("Tape speed label.")] public string tapeMode = "SP";
        [Tooltip("Name shown in Security Camera mode.")] public string cameraName = "CAM 01";
        [Tooltip("Status shown in Custom mode.")] public string customStatus = "REC";
        [Header("Clock")]
        [Tooltip("Use the system clock, fictional time or elapsed tape time.")] public PSXCamcorderClock clock = PSXCamcorderClock.SimulatedClock;
        [Tooltip("YYYY-MM-DD HH:mm:ss, invariant format.")] public string simulatedStart = "1998-10-31 23:47:08";
        [Range(0, 100), Tooltip("Simulated seconds per real second.")] public float clockSpeed = 1;
        [Range(1, 60), Tooltip("Frames per second of the displayed timecode.")] public int timecodeFPS = 30;
        [Header("Canvas bindings (generated in Editor)")]
        [Tooltip("The generated Canvas. No UI objects are created in Play Mode.")] public Canvas overlayCanvas;
        [Tooltip("Four TMP or Legacy Text labels.")] public Component topLeft, topRight, bottomLeft, bottomRight;
        [Tooltip("Independent dot with a fixed RectTransform.")] public Component recordIndicator;
        [Tooltip("Parent of the four framing guides.")] public GameObject guidesRoot;
        double started;
        bool useLabels;
        readonly Component[] labels = new Component[4];
        readonly PropertyInfo[] textProps = new PropertyInfo[4], colorProps = new PropertyInfo[4], sizeProps = new PropertyInfo[4];
        readonly string[] lines = new string[4], lastLines = new string[4];
        readonly Color[] lastColors = new Color[4];
        readonly float[] lastSizes = new float[4];
        PropertyInfo dotColor;
        Color lastDotColor = new Color(-1, -1, -1, -1);
        DateTime baseDate = new DateTime(1998, 10, 31, 23, 47, 8);
        string parsedDate;
        float lastMargin = -1, lastFontSize = -1;
        void OnEnable()
        {
            started = Time.unscaledTimeAsDouble;
            BindLabels();
            if (overlayCanvas != null) overlayCanvas.enabled = true;
            Refresh();
        }
        void OnDisable()
        {
            if (overlayCanvas != null) overlayCanvas.enabled = false;
            foreach (var label in labels) if (label is Behaviour b) b.enabled = false;
            if (recordIndicator != null) recordIndicator.gameObject.SetActive(false);
            if (guidesRoot != null) guidesRoot.SetActive(false);
        }
        public void ResetTape() => started = Time.unscaledTimeAsDouble;
        public void BindLabels()
        {
            foreach (var label in labels) if (label is Behaviour old) old.enabled = false;
            labels[0] = topLeft;
            labels[1] = topRight;
            labels[2] = bottomLeft;
            labels[3] = bottomRight;
            useLabels = true;
            // Cached reflection preserves optional TMP/uGUI integration without a hard package reference.
            for (int i = 0; i < labels.Length; i++)
            {
                var type = labels[i] != null ? labels[i].GetType() : null;
                textProps[i] = type?.GetProperty("text");
                colorProps[i] = type?.GetProperty("color");
                sizeProps[i] = type?.GetProperty("fontSize");
                if (textProps[i] == null || !textProps[i].CanWrite || textProps[i].PropertyType != typeof(string)) useLabels = false;
                lastLines[i] = null;
                lastSizes[i] = -1;
                lastColors[i] = new Color(-1, -1, -1, -1);
            }
            foreach (var label in labels) if (label is Behaviour b) b.enabled = useLabels;
            dotColor = recordIndicator != null ? recordIndicator.GetType().GetProperty("color") : null;
            lastMargin = lastFontSize = -1;
            lastDotColor = new Color(-1, -1, -1, -1);
        }
        void Update()
        {
            if (topLeft != labels[0] || topRight != labels[1] || bottomLeft != labels[2] || bottomRight != labels[3]) BindLabels();
            Refresh();
        }
        string Tape(double elapsed)
        {
            int fps = Mathf.Clamp(timecodeFPS, 1, 60);
            long f = (long)Math.Floor(Math.Max(0, elapsed) * fps);
            return $"{f / fps / 3600:00}:{f / fps / 60 % 60:00}:{f / fps % 60:00}:{f % fps:00}";
        }
        void UpdateLayout()
        {
            if (overlayCanvas == null || (lastMargin == margin && lastFontSize == fontSize)) return;
            lastMargin = margin;
            lastFontSize = fontSize;
            float m = Mathf.Clamp(margin, .01f, .15f) * 1080f;
            float dotSize = Mathf.Max(8, fontSize * .42f);
            for (int i = 0; i < labels.Length; i++)
            {
                if (labels[i] == null || !(labels[i].transform is RectTransform rect)) continue;
                bool right = i % 2 == 1, bottom = i >= 2;
                // Reserve the dot slot even when it is invisible or the mode changes.
                rect.anchoredPosition = new Vector2(right ? -m : m + (i == 0 ? dotSize + 10 : 0), bottom ? m : -m);
                rect.sizeDelta = new Vector2(850, Mathf.Max(100, fontSize * 3f));
            }
            if (recordIndicator != null && recordIndicator.transform is RectTransform dot)
            {
                dot.anchoredPosition = new Vector2(m, -m - fontSize * .5f);
                dot.sizeDelta = Vector2.one * dotSize;
            }
            if (guidesRoot != null && guidesRoot.transform is RectTransform guides)
            {
                float inset = Mathf.Max(4, m - 12);
                guides.offsetMin = Vector2.one * inset;
                guides.offsetMax = -Vector2.one * inset;
            }
        }
        void Refresh()
        {
            if (!useLabels) return;
            double elapsed = Math.Max(0, Time.unscaledTimeAsDouble - started);
            if (parsedDate != simulatedStart)
            {
                parsedDate = simulatedStart;
                if (!DateTime.TryParseExact(simulatedStart, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out baseDate))
                baseDate = new DateTime(1998, 10, 31, 23, 47, 8);
            }
            DateTime now = clock == PSXCamcorderClock.SystemClock ? DateTime.Now : baseDate.AddSeconds(Math.Min(Math.Max(0, (DateTime.MaxValue - baseDate).TotalSeconds - 1), Math.Min(315360000, elapsed * Mathf.Clamp(clockSpeed, 0, 100))));
            bool recording = style == PSXCamcorderStyle.Recording || (style == PSXCamcorderStyle.Custom && customStatus == "REC");
            lines[0] = style == PSXCamcorderStyle.Recording ? "REC" : style == PSXCamcorderStyle.Playback ? "PLAY" : style == PSXCamcorderStyle.SecurityCamera ? cameraName : customStatus;
            int bars = Mathf.Clamp(Mathf.RoundToInt(battery * 5), 0, 5);
            lines[1] = (showBattery ? "[" + new string('|', bars) + new string('-', 5 - bars) + "] " : "") + tapeMode;
            lines[2] = (showDate && clock != PSXCamcorderClock.TapeTime ? now.ToString("MMM dd yyyy", CultureInfo.InvariantCulture).ToUpperInvariant() : "") + (showDate && showTime && clock != PSXCamcorderClock.TapeTime ? "\n" : "") + (showTime ? (clock == PSXCamcorderClock.TapeTime ? Tape(elapsed) : now.ToString("HH:mm:ss", CultureInfo.InvariantCulture)) : "");
            lines[3] = showCounter && !(showTime && clock == PSXCamcorderClock.TapeTime) ? Tape(elapsed) : "";
            for (int i = 0; i < labels.Length; i++)
            {
                if (labels[i] == null)
                {
                    BindLabels();
                    return;
                }
                if (lines[i] != lastLines[i])
                {
                    textProps[i].SetValue(labels[i], lines[i]);
                    lastLines[i] = lines[i];
                }
                if (colorProps[i] != null && colorProps[i].CanWrite && colorProps[i].PropertyType == typeof(Color) && textColor != lastColors[i])
                {
                    colorProps[i].SetValue(labels[i], textColor);
                    lastColors[i] = textColor;
                }
                if (sizeProps[i] != null && sizeProps[i].CanWrite && lastSizes[i] != fontSize)
                {
                    if (sizeProps[i].PropertyType == typeof(float)) sizeProps[i].SetValue(labels[i], (float)fontSize);
                    else if (sizeProps[i].PropertyType == typeof(int)) sizeProps[i].SetValue(labels[i], fontSize);
                    lastSizes[i] = fontSize;
                }
            }
            if (recordIndicator != null)
            {
                bool visible = recording && (!blinkRecord || elapsed * Mathf.Clamp(blinkHz, .15f, 3f) % 1 < .5);
                if (recordIndicator.gameObject.activeSelf != visible) recordIndicator.gameObject.SetActive(visible);
                if (dotColor != null && dotColor.CanWrite && dotColor.PropertyType == typeof(Color) && recordingColor != lastDotColor)
                {
                    dotColor.SetValue(recordIndicator, recordingColor);
                    lastDotColor = recordingColor;
                }
            }
            if (guidesRoot != null && guidesRoot.activeSelf != showGuides) guidesRoot.SetActive(showGuides);
            UpdateLayout();
        }
    }
}

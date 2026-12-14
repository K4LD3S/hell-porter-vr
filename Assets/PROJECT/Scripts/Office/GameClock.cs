using System;
using UnityEngine;

[DisallowMultipleComponent]
public class GameClock : MonoBehaviour
{
    [Min(0.01f)]
    public float nightRealSeconds = 480f;

    public float startHour = 0f;
    public float endHour = 6f;

    [Min(0f)]
    [Tooltip("Multiplicador del rellotge. 1 = normal; 20 = vint vegades més ràpid.")]
    public float clockSpeed = 1f;

    public float CurrentHour { get; private set; }
    public bool IsPaused => paused;
    public bool HasEnded => ended;

    public event Action<int> OnHourChanged;
    public event Action OnNightEnd;
    public event Action OnNightReset;

    float t;
    int lastHour = -1;
    bool ended;
    bool paused;
    int resetVersion;

    void Awake()
    {
        CurrentHour = startHour;
    }

    void Start()
    {
        // Conserva l'inici automàtic del rellotge original.
        ResetNight();
    }

    void Update()
    {
        if (ended || paused || clockSpeed <= 0f)
            return;

        int version = resetVersion;
        float duration = Mathf.Max(0.01f, nightRealSeconds);

        // Només accelerem aquest rellotge: no canviem Time.timeScale.
        t = Mathf.Min(t + Time.deltaTime * clockSpeed, duration);
        float progress = Mathf.Clamp01(t / duration);
        CurrentHour = Mathf.Lerp(startHour, endHour, progress);

        int currentHour = Mathf.FloorToInt(CurrentHour);

        // Notifica també les hores travessades entre dos fotogrames.
        while (lastHour < currentHour)
        {
            lastHour++;
            OnHourChanged?.Invoke(lastHour);

            // Un receptor pot haver reiniciat la nit durant l'esdeveniment.
            if (version != resetVersion)
                return;
        }

        if (progress >= 1f)
        {
            ended = true;
            OnNightEnd?.Invoke();
        }
    }

    public void SetSpeed(float speed)
    {
        clockSpeed = Mathf.Max(0f, speed);
    }

    public void Pause()
    {
        paused = true;
    }

    public void Resume()
    {
        paused = false;
    }

    public void ResetNight()
    {
        resetVersion++;
        t = 0f;
        CurrentHour = startHour;
        lastHour = Mathf.FloorToInt(startHour) - 1;
        ended = false;
        paused = false;

        // Conserva clockSpeed per poder repetir la mateixa prova accelerada.
        OnNightReset?.Invoke();
    }
}

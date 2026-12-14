
using UnityEngine;
using TMPro;

public class BatteryDisplay : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BatterySystem batterySystem;
    [SerializeField] private TMP_Text batteryText;

    private int lastDisplayedValue = -1;

    private void OnEnable()
    {
        if (batterySystem != null)
        {
            batterySystem.OnBatteryChanged += UpdateBatteryText;
        }
    }

    private void Start()
    {
        if (batteryText == null)
            batteryText = GetComponent<TMP_Text>();

        if (batterySystem != null)
            UpdateBatteryText(batterySystem.CurrentBattery);
    }

    private void OnDisable()
    {
        if (batterySystem != null)
        {
            batterySystem.OnBatteryChanged -= UpdateBatteryText;
        }
    }

    private void UpdateBatteryText(float battery)
    {
        int percentage = Mathf.RoundToInt(battery);

        if (percentage == lastDisplayedValue)
            return;

        lastDisplayedValue = percentage;

        if (batteryText != null)
            batteryText.text = "BATTERY: " + percentage + "%";
    }
}

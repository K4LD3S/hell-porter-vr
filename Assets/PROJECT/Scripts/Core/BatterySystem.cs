
using System;
using UnityEngine;

public class BatterySystem : MonoBehaviour
{
    [Header("Battery")]
    [SerializeField, Range(0, 100)]
    private float currentBattery = 100f;

    [SerializeField, Range(0, 100)]
    private float lowThreshold = 10f;

    [Header("Energy per second")]
    [SerializeField] private float rechargeRate = 0.10f;
    [SerializeField] private float baseDrain = 0.06f;
    [SerializeField] private float doorDrain = 0.18f;
    [SerializeField] private float lightDrain = 0.09f;

    private bool leftDoorClosed;
    private bool rightDoorClosed;
    private bool leftLightOn;
    private bool rightLightOn;
    private bool depleted;

    public float CurrentBattery => currentBattery;
    public bool IsLow => currentBattery <= lowThreshold;
    public bool IsEmpty => depleted;

    public event Action<float> OnBatteryChanged;
    public event Action OnBatteryLow;
    public event Action OnBatteryRecovered;
    public event Action OnBatteryEmpty;

    private void Awake()
    {
        ResetBattery();
    }

    private void Update()
    {
        if (depleted) return;

        float consumption = baseDrain;

        if (leftDoorClosed) consumption += doorDrain;
        if (rightDoorClosed) consumption += doorDrain;
        if (leftLightOn) consumption += lightDrain;
        if (rightLightOn) consumption += lightDrain;

        float variation = (rechargeRate - consumption)
                          * Time.deltaTime;

        ApplyCharge(currentBattery + variation);
    }

    private void ApplyCharge(float value)
    {
        float previous = currentBattery;
        currentBattery = Mathf.Clamp(value, 0f, 100f);

        if (Mathf.Approximately(previous, currentBattery))
            return;

        bool wasLow = previous <= lowThreshold;
        bool nowLow = currentBattery <= lowThreshold;

        OnBatteryChanged?.Invoke(currentBattery);

        if (!wasLow && nowLow)
            OnBatteryLow?.Invoke();

        if (wasLow && !nowLow)
            OnBatteryRecovered?.Invoke();

        if (currentBattery <= 0f && !depleted)
        {
            depleted = true;
            OnBatteryEmpty?.Invoke();
        }
    }

    public void SetLeftDoorClosed(bool closed)
    {
        leftDoorClosed = closed;
    }

    public void SetRightDoorClosed(bool closed)
    {
        rightDoorClosed = closed;
    }

    public void SetLeftLightOn(bool active)
    {
        leftLightOn = active;
    }

    public void SetRightLightOn(bool active)
    {
        rightLightOn = active;
    }

    public void ResetBattery()
    {
        currentBattery = 100f;
        depleted = false;

        leftDoorClosed = false;
        rightDoorClosed = false;
        leftLightOn = false;
        rightLightOn = false;

        OnBatteryChanged?.Invoke(currentBattery);
    }

#if UNITY_EDITOR
    public void DebugSetBattery(float value)
    {
        if (value > 0f) depleted = false;
        ApplyCharge(value);
    }
#endif
}


using UnityEngine;

public class BatteryDebugTools : MonoBehaviour
{
    [SerializeField] private BatterySystem battery;

    private bool leftDoor;
    private bool rightDoor;
    private bool leftLight;
    private bool rightLight;

    private void OnEnable()
    {
        if (battery == null) return;

        battery.OnBatteryLow += Low;
        battery.OnBatteryRecovered += Recovered;
        battery.OnBatteryEmpty += Empty;
    }

    private void OnDisable()
    {
        if (battery == null) return;

        battery.OnBatteryLow -= Low;
        battery.OnBatteryRecovered -= Recovered;
        battery.OnBatteryEmpty -= Empty;
    }

    private void Low()
    {
        Debug.Log("BATTERY LOW: 10%");
    }

    private void Recovered()
    {
        Debug.Log("BATTERY RECOVERED: Above 10%");
    }

    private void Empty()
    {
        Debug.Log("BATTERY EMPTY: GAME OVER");
    }

    [ContextMenu("Test/Toggle Left Door")]
    private void ToggleLeftDoor()
    {
        leftDoor = !leftDoor;
        battery.SetLeftDoorClosed(leftDoor);
    }

    [ContextMenu("Test/Toggle Right Door")]
    private void ToggleRightDoor()
    {
        rightDoor = !rightDoor;
        battery.SetRightDoorClosed(rightDoor);
    }

    [ContextMenu("Test/Toggle Left Light")]
    private void ToggleLeftLight()
    {
        leftLight = !leftLight;
        battery.SetLeftLightOn(leftLight);
    }

    [ContextMenu("Test/Toggle Right Light")]
    private void ToggleRightLight()
    {
        rightLight = !rightLight;
        battery.SetRightLightOn(rightLight);
    }

#if UNITY_EDITOR
    [ContextMenu("Test/Set Battery 11%")]
    private void Battery11()
    {
        battery.DebugSetBattery(11f);
    }

    [ContextMenu("Test/Set Battery 9%")]
    private void Battery9()
    {
        battery.DebugSetBattery(9f);
    }

    [ContextMenu("Test/Set Battery 0%")]
    private void Battery0()
    {
        battery.DebugSetBattery(0f);
    }
#endif

    [ContextMenu("Test/Reset Battery")]
    private void ResetTest()
    {
        leftDoor = false;
        rightDoor = false;
        leftLight = false;
        rightLight = false;
        battery.ResetBattery();
    }
}

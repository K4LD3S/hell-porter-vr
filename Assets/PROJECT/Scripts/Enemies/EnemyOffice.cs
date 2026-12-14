
using UnityEngine;

public enum EnemySide
{
    Left,
    Right
}

public class EnemyOffice : MonoBehaviour
{
    [Header("Positions")]
    [SerializeField] private Transform peekLeft;
    [SerializeField] private Transform peekRight;
    [SerializeField] private Transform doorLeft;
    [SerializeField] private Transform doorRight;

    [Header("Lights")]
    [SerializeField] private Light leftLight;
    [SerializeField] private Light rightLight;

    [Header("Battery")]
    [SerializeField] private BatterySystem battery;

    [Header("Debug")]
    [SerializeField] private bool leftDoorClosed;
    [SerializeField] private bool rightDoorClosed;
    [SerializeField] private bool leftLightOn;
    [SerializeField] private bool rightLightOn;

    // ENEMY APPROACH RESERVATIONS
    private EnemyAI leftApproachOwner;
    private EnemyAI rightApproachOwner;

    private void Start()
    {
        ResetOffice();
    }

    // POSITION REFERENCES
    public Transform PeekPoint(EnemySide side)
    {
        return side == EnemySide.Left
            ? peekLeft
            : peekRight;
    }

    public Transform DoorPoint(EnemySide side)
    {
        return side == EnemySide.Left
            ? doorLeft
            : doorRight;
    }

    // DOOR AND LIGHT STATES
    public bool IsDoorClosed(EnemySide side)
    {
        return side == EnemySide.Left
            ? leftDoorClosed
            : rightDoorClosed;
    }

    public bool IsLightOn(EnemySide side)
    {
        return side == EnemySide.Left
            ? leftLightOn
            : rightLightOn;
    }

    // DOOR CONTROLS
    public void SetLeftDoor(bool closed)
    {
        leftDoorClosed = closed;

        if (battery)
            battery.SetLeftDoorClosed(closed);
    }

    public void SetRightDoor(bool closed)
    {
        rightDoorClosed = closed;

        if (battery)
            battery.SetRightDoorClosed(closed);
    }

    // LIGHT CONTROLS
    public void SetLeftLight(bool on)
    {
        leftLightOn = on;

        if (leftLight)
            leftLight.enabled = on;

        if (battery)
            battery.SetLeftLightOn(on);
    }

    public void SetRightLight(bool on)
    {
        rightLightOn = on;

        if (rightLight)
            rightLight.enabled = on;

        if (battery)
            battery.SetRightLightOn(on);
    }

    // RESERVE AN APPROACH
    // Only one enemy can own each side.
    public bool TryReserveApproach(
        EnemySide side,
        EnemyAI enemy)
    {
        if (enemy == null)
            return false;

        if (side == EnemySide.Left)
        {
            if (leftApproachOwner != null &&
                leftApproachOwner != enemy)
            {
                return false;
            }

            leftApproachOwner = enemy;

            Debug.Log(
                enemy.name + " reserved LEFT approach"
            );

            return true;
        }

        if (rightApproachOwner != null &&
            rightApproachOwner != enemy)
        {
            return false;
        }

        rightApproachOwner = enemy;

        Debug.Log(
            enemy.name + " reserved RIGHT approach"
        );

        return true;
    }

    // RELEASE AN APPROACH
    public void ReleaseApproach(
        EnemySide side,
        EnemyAI enemy)
    {
        if (side == EnemySide.Left)
        {
            if (leftApproachOwner == enemy)
            {
                leftApproachOwner = null;

                Debug.Log(
                    enemy.name + " released LEFT approach"
                );
            }
        }
        else
        {
            if (rightApproachOwner == enemy)
            {
                rightApproachOwner = null;

                Debug.Log(
                    enemy.name + " released RIGHT approach"
                );
            }
        }
    }

    // RESET OFFICE
    public void ResetOffice()
    {
        // Release all enemy positions.
        leftApproachOwner = null;
        rightApproachOwner = null;

        // Reset doors and lights.
        SetLeftDoor(false);
        SetRightDoor(false);

        SetLeftLight(false);
        SetRightLight(false);
    }

    // DEBUG TOOLS
    [ContextMenu("Test/Toggle Left Door")]
    private void TestLeftDoor()
    {
        if (Application.isPlaying)
            SetLeftDoor(!leftDoorClosed);
    }

    [ContextMenu("Test/Toggle Right Door")]
    private void TestRightDoor()
    {
        if (Application.isPlaying)
            SetRightDoor(!rightDoorClosed);
    }

    [ContextMenu("Test/Toggle Left Light")]
    private void TestLeftLight()
    {
        if (Application.isPlaying)
            SetLeftLight(!leftLightOn);
    }

    [ContextMenu("Test/Toggle Right Light")]
    private void TestRightLight()
    {
        if (Application.isPlaying)
            SetRightLight(!rightLightOn);
    }
}

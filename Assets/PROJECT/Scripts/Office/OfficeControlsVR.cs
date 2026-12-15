
using UnityEngine;

public class OfficeControlsVR : MonoBehaviour
{
    [Header("Existing Game Systems")]
    [SerializeField] private EnemyOffice enemyOffice;

    [Header("Door Objects")]
    [SerializeField] private Transform leftDoor;
    [SerializeField] private Transform rightDoor;

    [Header("Closed Position - Local Offset")]
    [SerializeField] private Vector3 leftClosedOffset =
        new Vector3(0f, -2.5f, 0f);

    [SerializeField] private Vector3 rightClosedOffset =
        new Vector3(0f, -2.5f, 0f);

    [Header("Door Animation")]
    [SerializeField, Min(0.01f)]
    private float doorSpeed = 2.5f;

    [Header("Door Indicators")]
    [SerializeField] private DoorIndicator leftDoorIndicator;
    [SerializeField] private DoorIndicator rightDoorIndicator;

    // ========================================
    // AUDIO - DOORS
    // ========================================

    [Header("Audio - Door Sources")]
    [SerializeField] private AudioSource leftDoorAudio;
    [SerializeField] private AudioSource rightDoorAudio;

    [Header("Audio - Door Clips")]
    [SerializeField] private AudioClip doorOpenSound;
    [SerializeField] private AudioClip doorCloseSound;

    // ========================================
    // AUDIO - BUTTONS
    // ========================================

    [Header("Audio - Button Sources")]
    [SerializeField] private AudioSource leftDoorButtonAudio;
    [SerializeField] private AudioSource rightDoorButtonAudio;
    [SerializeField] private AudioSource leftLightButtonAudio;
    [SerializeField] private AudioSource rightLightButtonAudio;

    [Header("Audio - Button Clips")]
    [SerializeField] private AudioClip buttonClickSound;

    [Header("Audio - Light Clips")]
    [SerializeField] private AudioClip lightOnSound;
    [SerializeField] private AudioClip lightOffSound;

    // ========================================
    // INTERNAL VARIABLES
    // ========================================

    private Vector3 leftOpenPosition;
    private Vector3 rightOpenPosition;

    private bool indicatorsInitialized;
    private bool lastLeftDoorClosed;
    private bool lastRightDoorClosed;

    // ========================================
    // INITIALIZATION
    // ========================================

    private void Awake()
    {
        if (enemyOffice == null)
        {
            enemyOffice = FindFirstObjectByType<EnemyOffice>();
        }

        // Initial positions are considered OPEN.
        if (leftDoor != null)
        {
            leftOpenPosition = leftDoor.localPosition;
        }

        if (rightDoor != null)
        {
            rightOpenPosition = rightDoor.localPosition;
        }
    }

    private void Start()
    {
        if (enemyOffice == null)
        {
            Debug.LogError(
                "OfficeControlsVR: EnemyOffice is missing!"
            );

            enabled = false;
            return;
        }

        // Default state: doors OPEN.
        enemyOffice.SetLeftDoor(false);
        enemyOffice.SetRightDoor(false);

        // Default state: lights OFF.
        enemyOffice.SetLeftLight(false);
        enemyOffice.SetRightLight(false);

        // Restore initial door positions.
        UpdateDoorPositions(true);

        // Initialize indicators without playing sounds.
        UpdateIndicators(true);
    }

    private void Update()
    {
        if (enemyOffice == null)
            return;

        UpdateDoorPositions(false);
        UpdateIndicators(false);
    }

    // ========================================
    // DOOR ANIMATION
    // ========================================

    private void UpdateDoorPositions(bool instant)
    {
        UpdateDoor(
            leftDoor,
            leftOpenPosition,
            leftClosedOffset,
            enemyOffice.IsDoorClosed(EnemySide.Left),
            instant
        );

        UpdateDoor(
            rightDoor,
            rightOpenPosition,
            rightClosedOffset,
            enemyOffice.IsDoorClosed(EnemySide.Right),
            instant
        );
    }

    private void UpdateDoor(
        Transform door,
        Vector3 openPosition,
        Vector3 closedOffset,
        bool isClosed,
        bool instant)
    {
        if (door == null)
            return;

        Vector3 targetPosition = isClosed
            ? openPosition + closedOffset
            : openPosition;

        if (instant)
        {
            door.localPosition = targetPosition;
        }
        else
        {
            door.localPosition = Vector3.MoveTowards(
                door.localPosition,
                targetPosition,
                doorSpeed * Time.deltaTime
            );
        }
    }

    // ========================================
    // DOOR INDICATORS
    // ========================================

    private void UpdateIndicators(bool force)
    {
        if (enemyOffice == null)
            return;

        bool leftClosed =
            enemyOffice.IsDoorClosed(EnemySide.Left);

        bool rightClosed =
            enemyOffice.IsDoorClosed(EnemySide.Right);

        if (force ||
            !indicatorsInitialized ||
            leftClosed != lastLeftDoorClosed)
        {
            if (leftDoorIndicator != null)
            {
                leftDoorIndicator.SetDoorState(
                    leftClosed
                );
            }

            lastLeftDoorClosed = leftClosed;
        }

        if (force ||
            !indicatorsInitialized ||
            rightClosed != lastRightDoorClosed)
        {
            if (rightDoorIndicator != null)
            {
                rightDoorIndicator.SetDoorState(
                    rightClosed
                );
            }

            lastRightDoorClosed = rightClosed;
        }

        indicatorsInitialized = true;
    }

    // ========================================
    // AUDIO SYSTEM
    // ========================================

    private void PlaySound(
        AudioSource source,
        AudioClip clip)
    {
        if (source == null || clip == null)
            return;

        source.PlayOneShot(clip);
    }

    // ========================================
    // LEFT DOOR BUTTON
    // ========================================

    [ContextMenu("Test/Toggle Left Door")]
    public void ToggleLeftDoor()
    {
        if (enemyOffice == null)
            return;

        bool closeDoor =
            !enemyOffice.IsDoorClosed(EnemySide.Left);

        enemyOffice.SetLeftDoor(closeDoor);

        UpdateIndicators(true);

        // Button click.
        PlaySound(
            leftDoorButtonAudio,
            buttonClickSound
        );

        // Door movement sound.
        PlaySound(
            leftDoorAudio,
            closeDoor ? doorCloseSound : doorOpenSound
        );

        Debug.Log(
            "LEFT DOOR: " +
            (closeDoor ? "CLOSED" : "OPEN")
        );
    }

    // ========================================
    // RIGHT DOOR BUTTON
    // ========================================

    [ContextMenu("Test/Toggle Right Door")]
    public void ToggleRightDoor()
    {
        if (enemyOffice == null)
            return;

        bool closeDoor =
            !enemyOffice.IsDoorClosed(EnemySide.Right);

        enemyOffice.SetRightDoor(closeDoor);

        UpdateIndicators(true);

        // Button click.
        PlaySound(
            rightDoorButtonAudio,
            buttonClickSound
        );

        // Door movement sound.
        PlaySound(
            rightDoorAudio,
            closeDoor ? doorCloseSound : doorOpenSound
        );

        Debug.Log(
            "RIGHT DOOR: " +
            (closeDoor ? "CLOSED" : "OPEN")
        );
    }

    // ========================================
    // LEFT LIGHT BUTTON
    // ========================================

    [ContextMenu("Test/Toggle Left Light")]
    public void ToggleLeftLight()
    {
        if (enemyOffice == null)
            return;

        bool turnOn =
            !enemyOffice.IsLightOn(EnemySide.Left);

        enemyOffice.SetLeftLight(turnOn);

        // Button click.
        PlaySound(
            leftLightButtonAudio,
            buttonClickSound
        );

        // Light switch sound.
        PlaySound(
            leftLightButtonAudio,
            turnOn ? lightOnSound : lightOffSound
        );

        Debug.Log(
            "LEFT LIGHT: " +
            (turnOn ? "ON" : "OFF")
        );
    }

    // ========================================
    // RIGHT LIGHT BUTTON
    // ========================================

    [ContextMenu("Test/Toggle Right Light")]
    public void ToggleRightLight()
    {
        if (enemyOffice == null)
            return;

        bool turnOn =
            !enemyOffice.IsLightOn(EnemySide.Right);

        enemyOffice.SetRightLight(turnOn);

        // Button click.
        PlaySound(
            rightLightButtonAudio,
            buttonClickSound
        );

        // Light switch sound.
        PlaySound(
            rightLightButtonAudio,
            turnOn ? lightOnSound : lightOffSound
        );

        Debug.Log(
            "RIGHT LIGHT: " +
            (turnOn ? "ON" : "OFF")
        );
    }
}

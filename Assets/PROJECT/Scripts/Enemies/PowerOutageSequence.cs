
using System.Collections;
using UnityEngine;

public class PowerOutageSequence : MonoBehaviour
{
    [Header("Game Systems")]
    [SerializeField] private BatterySystem battery;
    [SerializeField] private EnemyOffice office;

    [Header("Enemies")]
    [Tooltip("Include every enemy used by EnemyDirector.")]
    [SerializeField] private EnemyAI[] allEnemies;

    [Tooltip("Enemy that performs the final jumpscare.")]
    [SerializeField] private EnemyAI blackoutEnemy;

    [Header("Controls To Disable")]
    [Tooltip("Drag the four XR Simple Interactable components.")]
    [SerializeField] private Behaviour[] buttonInteractables;

    [Header("Blackout Timing")]
    [SerializeField, Min(0f)]
    private float blackoutDelay = 4f;

    [Header("Optional Sound")]
    [SerializeField] private AudioSource blackoutSound;

    [Header("Debug")]
    [SerializeField] private bool blackoutActive;

    private Coroutine blackoutRoutine;

    public bool IsBlackoutActive => blackoutActive;

    private void Update()
    {
        if (blackoutActive)
            return;

        if (battery == null)
            return;

        // Detect zero battery.
        if (battery.IsEmpty)
        {
            StartBlackout();
        }
    }

    public void StartBlackout()
    {
        // Prevent the sequence from starting twice.
        if (blackoutActive)
            return;

        blackoutActive = true;

        blackoutRoutine = StartCoroutine(
            BlackoutRoutine()
        );
    }

    private IEnumerator BlackoutRoutine()
    {
        Debug.Log("POWER OUTAGE STARTED!");

        // 1. TURN OFF BOTH LIGHTS
        if (office != null)
        {
            office.SetLeftLight(false);
            office.SetRightLight(false);

            // 2. OPEN BOTH DOORS
            office.SetLeftDoor(false);
            office.SetRightDoor(false);
        }

        // 3. DISABLE ALL FOUR VR BUTTONS
        if (buttonInteractables != null)
        {
            foreach (Behaviour interactable in buttonInteractables)
            {
                if (interactable != null)
                    interactable.enabled = false;
            }
        }

        // 4. STOP NORMAL ENEMY ATTACKS
        if (allEnemies != null)
        {
            foreach (EnemyAI enemy in allEnemies)
            {
                if (enemy != null)
                    enemy.EnterBlackout();
            }
        }

        // Ensure the selected enemy is prepared.
        if (blackoutEnemy != null &&
            !blackoutEnemy.IsBlackoutLocked)
        {
            blackoutEnemy.EnterBlackout();
        }

        // 5. PLAY POWER FAILURE SOUND
        if (blackoutSound != null)
            blackoutSound.Play();

        Debug.Log(
            "Doors open. Lights off. Waiting for enemy..."
        );

        // 6. WAIT IN DARKNESS
        yield return new WaitForSecondsRealtime(
            blackoutDelay
        );

        // 7. TRIGGER THE FINAL ENEMY
        if (blackoutEnemy != null)
        {
            Debug.Log("BLACKOUT JUMPSCARE!");

            blackoutEnemy.TriggerBlackoutJumpscare();
        }
        else
        {
            Debug.LogError(
                "PowerOutageSequence: Blackout Enemy is missing!"
            );
        }

        blackoutRoutine = null;
    }

    // OPTIONAL: CALL THIS WHEN STARTING A NEW NIGHT
    public void ResetBlackout()
    {
        if (blackoutRoutine != null)
        {
            StopCoroutine(blackoutRoutine);
            blackoutRoutine = null;
        }

        blackoutActive = false;

        // Reactivate the VR controls.
        if (buttonInteractables != null)
        {
            foreach (Behaviour interactable in buttonInteractables)
            {
                if (interactable != null)
                    interactable.enabled = true;
            }
        }

        // Unlock enemies for the next night.
        if (allEnemies != null)
        {
            foreach (EnemyAI enemy in allEnemies)
            {
                if (enemy != null)
                    enemy.ResetEnemy();
            }
        }
    }
}

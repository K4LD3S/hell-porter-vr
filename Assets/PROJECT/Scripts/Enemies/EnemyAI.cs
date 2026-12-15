
using System;
using System.Collections;
using UnityEngine;

public enum EnemyState
{
    Idle,
    OnCamera,
    Peeking,
    AtDoor,
    Jumpscare
}

public class EnemyAI : MonoBehaviour
{
    [Header("Visual")]
    [SerializeField] private GameObject visualRoot;
    [SerializeField] private Collider hitbox;

    [Header("Rage")]
    [SerializeField, Range(0, 100)]
    private float initialRage = 0f;

    [SerializeField] private float ragePerSecond = 0.12f;
    [SerializeField] private float batteryRageBonus = 0.28f;

    [Header("Camera Duration")]
    [SerializeField] private float cameraSlow = 12f;
    [SerializeField] private float cameraFast = 4f;

    [Header("Peeking Duration")]
    [SerializeField] private float peekSlow = 9f;
    [SerializeField] private float peekFast = 3f;

    [Header("At Door Duration")]
    [SerializeField] private float doorSlow = 5f;
    [SerializeField] private float doorFast = 2.5f;

    [Header("Throwable Objects")]
    [SerializeField] private float minHitSpeed = 1.5f;

    [Header("Debug")]
    [SerializeField] private EnemyState state;

    [SerializeField, Range(0, 100)]
    private float rage;

    private EnemyOffice office;
    private EnemySide side;
    private Coroutine attackRoutine;

    private bool approachReserved;
    private bool blackoutLocked;

    private Transform originalParent;
    private Vector3 originalLocalPosition;
    private Quaternion originalLocalRotation;

    public EnemyState State => state;
    public float Rage => rage;
    public bool IsBlackoutLocked => blackoutLocked;

    public event Action<EnemyAI> OnRetreated;
    public event Action<EnemyAI> OnCaught;

    private void Awake()
    {
        originalParent = transform.parent;
        originalLocalPosition = transform.localPosition;
        originalLocalRotation = transform.localRotation;

        if (hitbox == null)
            hitbox = GetComponent<Collider>();

        ResetEnemy();
    }

    // RAGE SYSTEM
    public void TickRage(
        float batteryPercent,
        float deltaTime)
    {
        if (blackoutLocked)
            return;

        float batteryPressure =
            1f - Mathf.Clamp01(batteryPercent / 100f);

        float increase =
            ragePerSecond +
            batteryRageBonus * batteryPressure;

        rage = Mathf.Clamp(
            rage + increase * deltaTime,
            0f,
            100f
        );
    }

    // START NORMAL ATTACK
    public bool StartAttack(
        Transform cameraPoint,
        EnemySide attackSide,
        EnemyOffice targetOffice)
    {
        // No normal attacks during a blackout.
        if (blackoutLocked)
            return false;

        if (state != EnemyState.Idle)
            return false;

        if (cameraPoint == null ||
            targetOffice == null)
            return false;

        if (targetOffice.PeekPoint(attackSide) == null ||
            targetOffice.DoorPoint(attackSide) == null)
            return false;

        office = targetOffice;
        side = attackSide;

        attackRoutine = StartCoroutine(
            AttackCycle(cameraPoint)
        );

        return true;
    }

    // NORMAL ATTACK CYCLE
    private IEnumerator AttackCycle(Transform cameraPoint)
    {
        state = EnemyState.OnCamera;

        MoveTo(cameraPoint);
        ShowVisual(true);

        if (hitbox != null)
            hitbox.enabled = false;

        yield return new WaitForSeconds(
            Duration(cameraSlow, cameraFast)
        );

        // Wait until the corridor is available.
        while (!office.TryReserveApproach(side, this))
        {
            state = EnemyState.OnCamera;
            ShowVisual(true);
            yield return null;
        }

        approachReserved = true;

        // PEEKING
        state = EnemyState.Peeking;
        MoveTo(office.PeekPoint(side));
        ShowVisual(office.IsLightOn(side));

        float timeLeft = Duration(peekSlow, peekFast);

        while (timeLeft > 0f)
        {
            if (office.IsDoorClosed(side))
            {
                Retreat();
                yield break;
            }

            ShowVisual(office.IsLightOn(side));

            timeLeft -= Time.deltaTime;
            yield return null;
        }

        // AT DOOR
        state = EnemyState.AtDoor;
        MoveTo(office.DoorPoint(side));
        ShowVisual(true);

        if (hitbox != null)
            hitbox.enabled = true;

        timeLeft = Duration(doorSlow, doorFast);

        while (timeLeft > 0f &&
               state == EnemyState.AtDoor)
        {
            timeLeft -= Time.deltaTime;
            yield return null;
        }

        if (state == EnemyState.AtDoor)
            TriggerJumpscare();

        attackRoutine = null;
    }

    private float Duration(float slow, float fast)
    {
        return Mathf.Lerp(
            slow,
            fast,
            rage / 100f
        );
    }

    private void MoveTo(Transform point)
    {
        if (point == null)
            return;

        transform.SetPositionAndRotation(
            point.position,
            point.rotation
        );
    }

    private void RestoreOriginalPosition()
    {
        transform.SetParent(originalParent, false);

        transform.localPosition = originalLocalPosition;
        transform.localRotation = originalLocalRotation;
    }

    private void ShowVisual(bool visible)
    {
        if (visualRoot != null)
            visualRoot.SetActive(visible);
    }

    private void ReleaseApproach()
    {
        if (!approachReserved)
            return;

        if (office != null)
            office.ReleaseApproach(side, this);

        approachReserved = false;
    }

    // DISPLAY JUMPSCARE IN FRONT OF VR PLAYER
    public void ShowJumpscare(Transform jumpscarePoint)
    {
        if (state != EnemyState.Jumpscare)
            return;

        if (jumpscarePoint == null)
        {
            Debug.LogWarning(
                name + ": Missing JumpscarePoint!"
            );
            return;
        }

        transform.SetParent(jumpscarePoint, false);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;

        ShowVisual(true);

        if (hitbox != null)
            hitbox.enabled = false;
    }

    private void TriggerJumpscare()
    {
        state = EnemyState.Jumpscare;

        if (hitbox != null)
            hitbox.enabled = false;

        ShowVisual(true);
        ReleaseApproach();

        Debug.Log(name + " JUMPSCARE!");

        // EnemyDirector handles the winner and Game Over.
        OnCaught?.Invoke(this);
    }

    // RETREAT
    private void Retreat()
    {
        ReleaseApproach();

        state = EnemyState.Idle;
        ShowVisual(false);

        if (hitbox != null)
            hitbox.enabled = false;

        RestoreOriginalPosition();
        attackRoutine = null;

        Debug.Log(name + " retreated.");

        OnRetreated?.Invoke(this);
    }

    // THROWABLE DEFENSE
    private void OnCollisionEnter(Collision collision)
    {
        if (state != EnemyState.AtDoor)
            return;

        bool throwable =
            collision.collider.CompareTag("Throwable") ||
            (collision.rigidbody != null &&
             collision.rigidbody.CompareTag("Throwable"));

        if (!throwable)
            return;

        if (collision.relativeVelocity.magnitude <
            minHitSpeed)
            return;

        Debug.Log(name + " stopped by throwable!");

        if (attackRoutine != null)
        {
            StopCoroutine(attackRoutine);
            attackRoutine = null;
        }

        Retreat();
    }

    // NEW: POWER OUTAGE
    public void EnterBlackout()
    {
        // Stop any attack currently in progress.
        ResetEnemy();

        // Block normal attacks until the next night.
        blackoutLocked = true;

        Debug.Log(name + " waiting during blackout.");
    }

    // NEW: FORCED BLACKOUT JUMPSCARE
    public void TriggerBlackoutJumpscare()
    {
        if (!blackoutLocked)
        {
            Debug.LogWarning(
                name + ": Enemy was not prepared for blackout."
            );
            return;
        }

        if (state == EnemyState.Jumpscare)
            return;

        // Reuse the normal jumpscare event.
        TriggerJumpscare();
    }

    // RESET FOR NEW NIGHT
    public void ResetEnemy()
    {
        if (attackRoutine != null)
        {
            StopCoroutine(attackRoutine);
            attackRoutine = null;
        }

        ReleaseApproach();
        RestoreOriginalPosition();

        rage = initialRage;
        state = EnemyState.Idle;
        blackoutLocked = false;

        ShowVisual(false);

        if (hitbox != null)
            hitbox.enabled = false;
    }

    [ContextMenu("Test/Force Jumpscare")]
    private void TestForceJumpscare()
    {
        if (!Application.isPlaying)
            return;

        if (state == EnemyState.Idle ||
            state == EnemyState.Jumpscare)
            return;

        if (attackRoutine != null)
        {
            StopCoroutine(attackRoutine);
            attackRoutine = null;
        }

        TriggerJumpscare();
    }
}

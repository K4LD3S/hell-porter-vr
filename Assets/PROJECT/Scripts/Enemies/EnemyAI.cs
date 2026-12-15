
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

    // APPROACH RESERVATION
    private bool approachReserved = false;

    // ORIGINAL POSITION
    private Transform originalParent;
    private Vector3 originalLocalPosition;
    private Quaternion originalLocalRotation;

    public EnemyState State => state;
    public float Rage => rage;

    public event Action<EnemyAI> OnRetreated;
    public event Action<EnemyAI> OnCaught;

    private void Awake()
    {
        // Save the original hierarchy and position.
        originalParent = transform.parent;
        originalLocalPosition = transform.localPosition;
        originalLocalRotation = transform.localRotation;

        if (hitbox == null)
            hitbox = GetComponent<Collider>();

        ResetEnemy();
    }

    // ========================================
    // RAGE SYSTEM
    // ========================================

    public void TickRage(
        float batteryPercent,
        float deltaTime)
    {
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

    // ========================================
    // START ATTACK
    // ========================================

    public bool StartAttack(
        Transform cameraPoint,
        EnemySide attackSide,
        EnemyOffice targetOffice)
    {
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

    // ========================================
    // STATE MACHINE
    // ========================================

    private IEnumerator AttackCycle(
        Transform cameraPoint)
    {
        // STATE 1: ON CAMERA
        state = EnemyState.OnCamera;

        MoveTo(cameraPoint);
        ShowVisual(true);

        if (hitbox)
            hitbox.enabled = false;

        yield return new WaitForSeconds(
            Duration(cameraSlow, cameraFast)
        );

        // Wait until this side is available.
        while (!office.TryReserveApproach(side, this))
        {
            state = EnemyState.OnCamera;
            ShowVisual(true);

            yield return null;
        }

        approachReserved = true;

        // STATE 2: PEEKING
        state = EnemyState.Peeking;

        MoveTo(office.PeekPoint(side));

        ShowVisual(office.IsLightOn(side));

        float timeLeft =
            Duration(peekSlow, peekFast);

        while (timeLeft > 0f)
        {
            // Door closed: retreat immediately.
            if (office.IsDoorClosed(side))
            {
                Retreat();
                yield break;
            }

            ShowVisual(office.IsLightOn(side));

            timeLeft -= Time.deltaTime;

            yield return null;
        }

        // STATE 3: AT DOOR
        state = EnemyState.AtDoor;

        MoveTo(office.DoorPoint(side));
        ShowVisual(true);

        if (hitbox)
            hitbox.enabled = true;

        timeLeft = Duration(doorSlow, doorFast);

        while (timeLeft > 0f &&
               state == EnemyState.AtDoor)
        {
            timeLeft -= Time.deltaTime;
            yield return null;
        }

        // STATE 4: JUMPSCARE REQUEST
        if (state == EnemyState.AtDoor)
        {
            TriggerJumpscare();
        }

        attackRoutine = null;
    }

    // ========================================
    // DURATION DEPENDS ON RAGE
    // ========================================

    private float Duration(
        float slow,
        float fast)
    {
        return Mathf.Lerp(
            slow,
            fast,
            rage / 100f
        );
    }

    // ========================================
    // POSITION
    // ========================================

    private void MoveTo(Transform point)
    {
        if (point == null)
            return;

        transform.SetPositionAndRotation(
            point.position,
            point.rotation
        );
    }

    // NEW: Restore initial position.
    private void RestoreOriginalPosition()
    {
        // Restore original parent.
        transform.SetParent(originalParent, false);

        // Restore original local position.
        transform.localPosition =
            originalLocalPosition;

        // Restore original local rotation.
        transform.localRotation =
            originalLocalRotation;
    }

    // ========================================
    // VISIBILITY
    // ========================================

    private void ShowVisual(bool visible)
    {
        if (visualRoot != null)
            visualRoot.SetActive(visible);
    }

    // ========================================
    // RELEASE APPROACH
    // ========================================

    private void ReleaseApproach()
    {
        if (!approachReserved)
            return;

        if (office != null)
            office.ReleaseApproach(side, this);

        approachReserved = false;
    }

    // ========================================
    // JUMPSCARE VISUAL
    // ========================================

    public void ShowJumpscare(
        Transform jumpscarePoint)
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

        if (hitbox)
            hitbox.enabled = false;
    }

    // ========================================
    // JUMPSCARE REQUEST
    // ========================================

    private void TriggerJumpscare()
    {
        state = EnemyState.Jumpscare;

        if (hitbox)
            hitbox.enabled = false;

        ShowVisual(true);

        ReleaseApproach();

        Debug.Log(name + " JUMPSCARE!");

        OnCaught?.Invoke(this);
    }

    // ========================================
    // RETREAT - CORRECTED
    // ========================================

    private void Retreat()
    {
        // Release the reserved side.
        ReleaseApproach();

        // Return to IDLE.
        state = EnemyState.Idle;

        // Hide enemy.
        ShowVisual(false);

        // Disable collision.
        if (hitbox)
            hitbox.enabled = false;

        // NEW: Physically move back to start.
        RestoreOriginalPosition();

        // Attack cycle has finished.
        attackRoutine = null;

        Debug.Log(
            name + " returned to its original position."
        );

        // Notify EnemyDirector.
        OnRetreated?.Invoke(this);
    }

    // ========================================
    // THROWABLE OBJECT DEFENSE
    // ========================================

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

        Debug.Log(
            name + " stopped by throwable!"
        );

        if (attackRoutine != null)
        {
            StopCoroutine(attackRoutine);
            attackRoutine = null;
        }

        Retreat();
    }

    // ========================================
    // RESET
    // ========================================

    public void ResetEnemy()
    {
        if (attackRoutine != null)
        {
            StopCoroutine(attackRoutine);
            attackRoutine = null;
        }

        ReleaseApproach();

        // Reuse the same restore function.
        RestoreOriginalPosition();

        rage = initialRage;
        state = EnemyState.Idle;

        ShowVisual(false);

        if (hitbox)
            hitbox.enabled = false;
    }

    // ========================================
    // DEBUG TOOLS
    // ========================================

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

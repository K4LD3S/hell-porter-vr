
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[Serializable]
public class CameraSpawn
{
    public Transform point;
    public EnemySide side;
}

public class EnemyDirector : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BatterySystem battery;
    [SerializeField] private EnemyOffice office;
    [SerializeField] private EnemyAI[] enemies;
    [SerializeField] private CameraSpawn[] cameraPoints;

    [Header("Attack Settings")]
    [SerializeField, Range(1, 3)]
    private int maxSimultaneousEnemies = 2;

    [SerializeField] private float firstAttackDelay = 12f;
    [SerializeField] private float slowInterval = 20f;
    [SerializeField] private float fastInterval = 7f;

    [Header("Jumpscare Settings")]
    [SerializeField] private Transform jumpscarePoint;
    [SerializeField] private float gameOverDelay = 1.5f;
    [SerializeField] private GameObject gameOverText;

    [Header("Events")]
    [SerializeField] private UnityEvent onJumpscare;
    [SerializeField] private UnityEvent onGameOver;

    [Header("Testing")]
    [SerializeField] private bool autoStartForTesting = true;

    private readonly HashSet<EnemyAI> activeEnemies = new();
    private readonly Dictionary<EnemyAI, int> enemyCameras = new();
    private readonly HashSet<int> reservedCameras = new();

    private float attackTimer;
    private bool nightRunning;
    private bool jumpscareTriggered;
    private bool pausedByGameOver = false;

    private Coroutine gameOverRoutine;

    public EnemyAI JumpscareEnemy { get; private set; }

    public bool IsNightRunning =>
    nightRunning && !jumpscareTriggered;

    public event Action<EnemyAI> OnJumpscareStarted;

    // ========================================
    // ENEMY EVENTS
    // ========================================

    private void OnEnable()
    {
        if (enemies == null)
            return;

        foreach (EnemyAI enemy in enemies)
        {
            if (!enemy) continue;

            enemy.OnRetreated += HandleRetreat;
            enemy.OnCaught += HandleCaught;
        }
    }

    private void OnDisable()
    {
        if (enemies != null)
        {
            foreach (EnemyAI enemy in enemies)
            {
                if (!enemy) continue;

                enemy.OnRetreated -= HandleRetreat;
                enemy.OnCaught -= HandleCaught;
            }
        }

        ResumeGame();

        if (gameOverRoutine != null)
        {
            StopCoroutine(gameOverRoutine);
            gameOverRoutine = null;
        }
    }

    private void Start()
    {
        if (gameOverText)
            gameOverText.SetActive(false);

        if (autoStartForTesting)
            BeginNight();
    }

    // ========================================
    // UPDATE
    // ========================================

    private void Update()
    {
        if (!nightRunning || jumpscareTriggered)
            return;

        // Battery blackout is managed separately.
        if (battery != null && battery.IsEmpty)
            return;

        float batteryLevel = battery
            ? battery.CurrentBattery
            : 100f;

        foreach (EnemyAI enemy in enemies)
        {
            if (enemy)
            {
                enemy.TickRage(
                    batteryLevel,
                    Time.deltaTime
                );
            }
        }

        attackTimer -= Time.deltaTime;

        if (attackTimer <= 0f)
        {
            TryStartAttack();
            attackTimer = CalculateInterval();
        }
    }

    // ========================================
    // START NIGHT
    // ========================================

    public void BeginNight()
    {
        ResumeGame();

        if (gameOverRoutine != null)
        {
            StopCoroutine(gameOverRoutine);
            gameOverRoutine = null;
        }

        foreach (EnemyAI enemy in enemies)
        {
            if (enemy)
                enemy.ResetEnemy();
        }

        if (office)
            office.ResetOffice();

        activeEnemies.Clear();
        enemyCameras.Clear();
        reservedCameras.Clear();

        JumpscareEnemy = null;
        jumpscareTriggered = false;

        if (gameOverText)
            gameOverText.SetActive(false);

        // First three hours: only one enemy.
        AllowOneEnemy();

        attackTimer = firstAttackDelay;
        nightRunning = true;

        Debug.Log("ENEMY NIGHT STARTED");
    }

    // ========================================
    // END NIGHT
    // ========================================

    public void EndNight()
    {
        nightRunning = false;

        if (gameOverRoutine != null)
        {
            StopCoroutine(gameOverRoutine);
            gameOverRoutine = null;
        }

        foreach (EnemyAI enemy in enemies)
        {
            if (enemy)
                enemy.ResetEnemy();
        }

        activeEnemies.Clear();
        enemyCameras.Clear();
        reservedCameras.Clear();
    }

    // ========================================
    // CHECK IF A SIDE IS OCCUPIED
    // ========================================

    private bool IsSideOccupied(EnemySide side)
    {
        foreach (KeyValuePair<EnemyAI, int> entry
                 in enemyCameras)
        {
            int cameraIndex = entry.Value;

            if (cameraIndex < 0 ||
                cameraIndex >= cameraPoints.Length)
                continue;

            CameraSpawn spawn = cameraPoints[cameraIndex];

            if (spawn != null && spawn.side == side)
                return true;
        }

        return false;
    }

    // ========================================
    // RANDOM ENEMY ATTACK
    // ========================================

    private void TryStartAttack()
    {
        if (battery != null && battery.IsEmpty)
            return;

        if (!office ||
            enemies == null ||
            cameraPoints == null)
            return;

        if (activeEnemies.Count >= maxSimultaneousEnemies)
            return;

        // Find an enemy that is available.
        List<EnemyAI> availableEnemies = new();

        foreach (EnemyAI enemy in enemies)
        {
            if (enemy &&
                enemy.State == EnemyState.Idle &&
                !enemy.IsBlackoutLocked)
            {
                availableEnemies.Add(enemy);
            }
        }

        if (availableEnemies.Count == 0)
            return;

        // Find cameras on unoccupied sides.
        List<int> availableCameras = new();

        for (int i = 0; i < cameraPoints.Length; i++)
        {
            if (cameraPoints[i] == null ||
                cameraPoints[i].point == null)
                continue;

            if (reservedCameras.Contains(i))
                continue;

            EnemySide cameraSide =
                cameraPoints[i].side;

            // NEW:
            // If another enemy is already
            // attacking from this side,
            // do not select this camera.
            if (IsSideOccupied(cameraSide))
                continue;

            availableCameras.Add(i);
        }

        if (availableCameras.Count == 0)
            return;

        // Select a random enemy.
        EnemyAI selectedEnemy = availableEnemies[
            UnityEngine.Random.Range(
                0,
                availableEnemies.Count
            )
        ];

        // Select a random available camera.
        int cameraIndex = availableCameras[
            UnityEngine.Random.Range(
                0,
                availableCameras.Count
            )
        ];

        CameraSpawn spawn = cameraPoints[cameraIndex];

        bool started = selectedEnemy.StartAttack(
            spawn.point,
            spawn.side,
            office
        );

        if (!started)
            return;

        activeEnemies.Add(selectedEnemy);
        enemyCameras[selectedEnemy] = cameraIndex;
        reservedCameras.Add(cameraIndex);

        Debug.Log(
            selectedEnemy.name +
            " started attacking from " +
            spawn.point.name +
            " | SIDE: " +
            spawn.side
        );
    }

    // ========================================
    // ATTACK FREQUENCY
    // ========================================

    private float CalculateInterval()
    {
        float totalRage = 0f;
        int count = 0;

        foreach (EnemyAI enemy in enemies)
        {
            if (!enemy)
                continue;

            totalRage += enemy.Rage;
            count++;
        }

        float averageRage = count > 0
            ? totalRage / count
            : 0f;

        float interval = Mathf.Lerp(
            slowInterval,
            fastInterval,
            averageRage / 100f
        );

        return Mathf.Max(
            0.5f,
            interval * UnityEngine.Random.Range(
                0.85f,
                1.15f
            )
        );
    }

    // ========================================
    // ENEMY RETREAT
    // ========================================

    private void HandleRetreat(EnemyAI enemy)
    {
        activeEnemies.Remove(enemy);

        if (enemyCameras.TryGetValue(
            enemy,
            out int index))
        {
            reservedCameras.Remove(index);
            enemyCameras.Remove(enemy);
        }

        Debug.Log(enemy.name + " retreated.");
    }

    // ========================================
    // JUMPSCARE
    // ========================================

    private void HandleCaught(EnemyAI enemy)
    {
        if (enemy == null || jumpscareTriggered)
            return;

        bool batteryEmpty =
            battery != null && battery.IsEmpty;

        if (batteryEmpty)
        {
            // Only a blackout-prepared enemy
            // can trigger Game Over.
            if (!enemy.IsBlackoutLocked)
                return;
        }
        else
        {
            if (!nightRunning)
                return;

            if (!activeEnemies.Contains(enemy))
                return;
        }

        jumpscareTriggered = true;
        nightRunning = false;

        JumpscareEnemy = enemy;

        Debug.Log(
            "JUMPSCARE WINNER: " + enemy.name
        );

        // Hide other enemies.
        foreach (EnemyAI other in enemies)
        {
            if (other != null && other != enemy)
                other.ResetEnemy();
        }

        activeEnemies.Clear();
        enemyCameras.Clear();
        reservedCameras.Clear();

        // Show winning enemy in front of VR camera.
        enemy.ShowJumpscare(jumpscarePoint);

        // Events for sound and animation.
        OnJumpscareStarted?.Invoke(enemy);
        onJumpscare?.Invoke();

        gameOverRoutine = StartCoroutine(
            GameOverSequence()
        );
    }

    // ========================================
    // GAME OVER
    // ========================================

    private IEnumerator GameOverSequence()
    {
        yield return new WaitForSecondsRealtime(
            Mathf.Max(0f, gameOverDelay)
        );

        if (gameOverText != null)
            gameOverText.SetActive(true);

        Debug.Log("GAME OVER");

        onGameOver?.Invoke();

        pausedByGameOver = true;
        Time.timeScale = 0f;

        Debug.Log("GAME PAUSED");

        gameOverRoutine = null;
    }

    // ========================================
    // RESUME GAME
    // ========================================

    private void ResumeGame()
    {
        if (pausedByGameOver)
        {
            Time.timeScale = 1f;
            pausedByGameOver = false;

            Debug.Log("GAME RESUMED");
        }
    }

    // ========================================
    // TESTING
    // ========================================

    [ContextMenu("Test/Force Random Attack")]
    private void TestAttack()
    {
        if (Application.isPlaying &&
            nightRunning &&
            !jumpscareTriggered)
        {
            TryStartAttack();
        }
    }

    [ContextMenu("Test/Restart Night")]
    private void TestRestart()
    {
        if (Application.isPlaying)
            BeginNight();
    }

    // ========================================
    // DIFFICULTY PROGRESSION
    // ========================================

    public void AllowOneEnemy()
    {
        maxSimultaneousEnemies = 1;

        Debug.Log(
            "[DIFFICULTY] Maximum enemies: 1"
        );
    }

    public void AllowTwoEnemies()
    {
        maxSimultaneousEnemies = 2;

        Debug.Log(
            "[DIFFICULTY] Maximum enemies: 2"
        );
    }

    // Kept for compatibility with existing
    // references, but not used in this timeline.
    public void AllowThreeEnemies()
    {
        maxSimultaneousEnemies = 3;

        Debug.Log(
            "[DIFFICULTY] Maximum enemies: 3"
        );
    }
}

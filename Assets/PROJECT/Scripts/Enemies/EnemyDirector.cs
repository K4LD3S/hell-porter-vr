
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
    private int maxSimultaneousEnemies = 3;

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

    public event Action<EnemyAI> OnJumpscareStarted;

    // SUBSCRIBE TO ENEMY EVENTS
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

        // Prevent Unity from remaining paused.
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

    private void Update()
    {
        if (!nightRunning || jumpscareTriggered)
            return;

        if (battery && battery.IsEmpty)
        {
            EndNight();
            return;
        }

        float batteryLevel = battery
            ? battery.CurrentBattery : 100f;

        // Increase rage independently for each enemy.
        foreach (EnemyAI enemy in enemies)
        {
            if (enemy)
                enemy.TickRage(batteryLevel, Time.deltaTime);
        }

        attackTimer -= Time.deltaTime;

        if (attackTimer <= 0f)
        {
            TryStartAttack();
            attackTimer = CalculateInterval();
        }
    }

    // START NIGHT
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

         // Reset difficulty at the beginning of each night
        AllowOneEnemy();

        attackTimer = firstAttackDelay;
        nightRunning = true;

        Debug.Log("ENEMY NIGHT STARTED");
    }

    // END NIGHT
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

    // RANDOM ENEMY ATTACK
    private void TryStartAttack()
    {
        if (!office || enemies == null ||
            cameraPoints == null)
            return;

        if (activeEnemies.Count >= maxSimultaneousEnemies)
            return;

        List<EnemyAI> availableEnemies = new();

        foreach (EnemyAI enemy in enemies)
        {
            if (enemy && enemy.State == EnemyState.Idle)
                availableEnemies.Add(enemy);
        }

        if (availableEnemies.Count == 0)
            return;

        List<int> availableCameras = new();

        for (int i = 0; i < cameraPoints.Length; i++)
        {
            if (cameraPoints[i] == null ||
                cameraPoints[i].point == null)
                continue;

            if (!reservedCameras.Contains(i))
                availableCameras.Add(i);
        }

        if (availableCameras.Count == 0)
            return;

        EnemyAI selectedEnemy = availableEnemies[
            UnityEngine.Random.Range(
                0, availableEnemies.Count)
        ];

        int cameraIndex = availableCameras[
            UnityEngine.Random.Range(
                0, availableCameras.Count)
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
            spawn.point.name
        );
    }

    // ATTACK FREQUENCY BASED ON RAGE
    private float CalculateInterval()
    {
        float totalRage = 0f;
        int count = 0;

        foreach (EnemyAI enemy in enemies)
        {
            if (!enemy) continue;

            totalRage += enemy.Rage;
            count++;
        }

        float averageRage = count > 0
            ? totalRage / count : 0f;

        float interval = Mathf.Lerp(
            slowInterval,
            fastInterval,
            averageRage / 100f
        );

        return Mathf.Max(
            0.5f,
            interval * UnityEngine.Random.Range(0.85f, 1.15f)
        );
    }

    // ENEMY RETREATS
    private void HandleRetreat(EnemyAI enemy)
    {
        activeEnemies.Remove(enemy);

        if (enemyCameras.TryGetValue(enemy, out int index))
        {
            reservedCameras.Remove(index);
            enemyCameras.Remove(enemy);
        }

        Debug.Log(enemy.name + " retreated.");
    }

    // JUMPSCARE - ONLY ONE ENEMY CAN WIN
    private void HandleCaught(EnemyAI enemy)
    {
        if (!nightRunning || jumpscareTriggered)
            return;

        if (!activeEnemies.Contains(enemy))
            return;

        // Prevent any other jumpscare.
        jumpscareTriggered = true;
        nightRunning = false;

        JumpscareEnemy = enemy;

        Debug.Log("JUMPSCARE WINNER: " + enemy.name);

        // Stop and hide all other enemies.
        foreach (EnemyAI other in enemies)
        {
            if (other != null && other != enemy)
                other.ResetEnemy();
        }

        activeEnemies.Clear();
        enemyCameras.Clear();
        reservedCameras.Clear();

        // Move the winning enemy in front of the VR player.
        enemy.ShowJumpscare(jumpscarePoint);

        // Trigger sound or animation events.
        OnJumpscareStarted?.Invoke(enemy);
        onJumpscare?.Invoke();

        // Start GAME OVER sequence.
        gameOverRoutine = StartCoroutine(
            GameOverSequence()
        );
    }

    // GAME OVER SEQUENCE
    private IEnumerator GameOverSequence()
    {
        // Wait until the jumpscare finishes.
        yield return new WaitForSecondsRealtime(
            Mathf.Max(0f, gameOverDelay)
        );

        // Show GAME OVER in front of the player.
        if (gameOverText != null)
        {
            gameOverText.SetActive(true);
        }

        Debug.Log("GAME OVER");

        // Notify other game systems.
        onGameOver?.Invoke();

        // Freeze gameplay.
        pausedByGameOver = true;
        Time.timeScale = 0f;

        Debug.Log("GAME PAUSED");

        gameOverRoutine = null;
    }

    // RESUME GAME
    private void ResumeGame()
    {
        if (pausedByGameOver)
        {
            Time.timeScale = 1f;
            pausedByGameOver = false;

            Debug.Log("GAME RESUMED");
        }
    }

    // DEBUG TOOLS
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
    
    // NIGHT DIFFICULTY PROGRESSION

    public void AllowOneEnemy()
    {
        maxSimultaneousEnemies = 1;
        Debug.Log("[DIFFICULTY] Maximum enemies: 1");
    }

    public void AllowTwoEnemies()
    {
        maxSimultaneousEnemies = 2;
        Debug.Log("[DIFFICULTY] Maximum enemies: 2");
    }

    public void AllowThreeEnemies()
    {
        maxSimultaneousEnemies = 3;
        Debug.Log("[DIFFICULTY] Maximum enemies: 3");
    }

}

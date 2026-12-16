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
    [SerializeField, Range(1, 3)] private int maxSimultaneousEnemies = 1;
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

    private readonly HashSet<EnemyAI> activeEnemies = new HashSet<EnemyAI>();
    private readonly Dictionary<EnemyAI, int> enemyCameras = new Dictionary<EnemyAI, int>();
    private readonly HashSet<int> reservedCameras = new HashSet<int>();

    private float attackTimer;
    private bool nightRunning;
    private bool jumpscareTriggered;
    private bool pausedByGameOver;
    private Coroutine gameOverRoutine;

    public EnemyAI JumpscareEnemy { get; private set; }
    public event Action<EnemyAI> OnJumpscareStarted;

    private void OnEnable()
    {
        if (enemies == null)
            return;

        foreach (EnemyAI enemy in enemies)
        {
            if (enemy == null) continue;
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
                if (enemy == null) continue;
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
        if (gameOverText != null)
            gameOverText.SetActive(false);

        if (autoStartForTesting)
            BeginNight();
    }

    private void Update()
    {
        if (!nightRunning || jumpscareTriggered)
            return;

        if (battery != null && battery.IsEmpty)
            return;

        float batteryLevel = battery != null ? battery.CurrentBattery : 100f;

        if (enemies != null)
        {
            foreach (EnemyAI enemy in enemies)
            {
                if (enemy != null)
                    enemy.TickRage(batteryLevel, Time.deltaTime);
            }
        }

        attackTimer -= Time.deltaTime;
        if (attackTimer <= 0f)
        {
            TryStartAttack();
            attackTimer = CalculateInterval();
        }
    }

    public void BeginNight()
    {
        ResumeGame();

        if (gameOverRoutine != null)
        {
            StopCoroutine(gameOverRoutine);
            gameOverRoutine = null;
        }

        if (enemies != null)
        {
            foreach (EnemyAI enemy in enemies)
                if (enemy != null) enemy.ResetEnemy();
        }

        if (office != null)
            office.ResetOffice();

        activeEnemies.Clear();
        enemyCameras.Clear();
        reservedCameras.Clear();

        JumpscareEnemy = null;
        jumpscareTriggered = false;

        if (gameOverText != null)
            gameOverText.SetActive(false);

        AllowOneEnemy();
        attackTimer = firstAttackDelay;
        nightRunning = true;
        Debug.Log("ENEMY NIGHT STARTED");
    }

    public void EndNight()
    {
        nightRunning = false;

        if (gameOverRoutine != null)
        {
            StopCoroutine(gameOverRoutine);
            gameOverRoutine = null;
        }

        if (enemies != null)
        {
            foreach (EnemyAI enemy in enemies)
                if (enemy != null) enemy.ResetEnemy();
        }

        activeEnemies.Clear();
        enemyCameras.Clear();
        reservedCameras.Clear();
    }


    private void TryStartAttack()
    {
        if ((battery != null && battery.IsEmpty) ||
            office == null || enemies == null || cameraPoints == null ||
            activeEnemies.Count >= maxSimultaneousEnemies)
            return;

        List<EnemyAI> availableEnemies = new List<EnemyAI>();
        foreach (EnemyAI enemy in enemies)
        {
            if (enemy != null && enemy.State == EnemyState.Idle && !enemy.IsBlackoutLocked)
                availableEnemies.Add(enemy);
        }

        if (availableEnemies.Count == 0)
            return;

        List<int> availableCameras = new List<int>();
        for (int i = 0; i < cameraPoints.Length; i++)
        {
            if (cameraPoints[i] == null || cameraPoints[i].point == null)
                continue;

            if (reservedCameras.Contains(i))
                continue;

            availableCameras.Add(i);
        }

        if (availableCameras.Count == 0)
            return;

        EnemyAI selectedEnemy = availableEnemies[UnityEngine.Random.Range(0, availableEnemies.Count)];
        int cameraIndex = availableCameras[UnityEngine.Random.Range(0, availableCameras.Count)];
        CameraSpawn spawn = cameraPoints[cameraIndex];

        if (!selectedEnemy.StartAttack(spawn.point, spawn.side, office))
            return;

        activeEnemies.Add(selectedEnemy);
        enemyCameras[selectedEnemy] = cameraIndex;
        reservedCameras.Add(cameraIndex);

        Debug.Log(selectedEnemy.name + " started attacking from " + spawn.point.name +
                  " | SIDE: " + spawn.side);
    }

    private float CalculateInterval()
    {
        float totalRage = 0f;
        int count = 0;

        if (enemies != null)
        {
            foreach (EnemyAI enemy in enemies)
            {
                if (enemy == null) continue;
                totalRage += enemy.Rage;
                count++;
            }
        }

        float averageRage = count > 0 ? totalRage / count : 0f;
        float interval = Mathf.Lerp(slowInterval, fastInterval, averageRage / 100f);

        return Mathf.Max(0.5f, interval * UnityEngine.Random.Range(0.85f, 1.15f));
    }

    private void HandleRetreat(EnemyAI enemy)
    {
        activeEnemies.Remove(enemy);

        int index;
        if (enemyCameras.TryGetValue(enemy, out index))
        {
            reservedCameras.Remove(index);
            enemyCameras.Remove(enemy);
        }

        Debug.Log(enemy.name + " retreated.");
    }

    private void HandleCaught(EnemyAI enemy)
    {
        if (enemy == null || jumpscareTriggered)
            return;

        bool batteryEmpty = battery != null && battery.IsEmpty;

        if (batteryEmpty)
        {
            if (!enemy.IsBlackoutLocked)
                return;
        }
        else
        {
            if (!nightRunning || !activeEnemies.Contains(enemy))
                return;
        }

        jumpscareTriggered = true;
        nightRunning = false;
        JumpscareEnemy = enemy;

        Debug.Log("JUMPSCARE WINNER: " + enemy.name);

        if (enemies != null)
        {
            foreach (EnemyAI other in enemies)
            {
                if (other != null && other != enemy)
                    other.ResetEnemy();
            }
        }

        activeEnemies.Clear();
        enemyCameras.Clear();
        reservedCameras.Clear();

        enemy.ShowJumpscare(jumpscarePoint);
        OnJumpscareStarted?.Invoke(enemy);
        onJumpscare?.Invoke();

        gameOverRoutine = StartCoroutine(GameOverSequence());
    }

    private IEnumerator GameOverSequence()
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(0f, gameOverDelay));

        if (gameOverText != null)
            gameOverText.SetActive(true);

        Debug.Log("GAME OVER");
        onGameOver?.Invoke();

        pausedByGameOver = true;
        Time.timeScale = 0f;
        Debug.Log("GAME PAUSED");
        gameOverRoutine = null;
    }

    private void ResumeGame()
    {
        if (pausedByGameOver)
        {
            Time.timeScale = 1f;
            pausedByGameOver = false;
            Debug.Log("GAME RESUMED");
        }
    }

    [ContextMenu("Test/Force Random Attack")]
    private void TestAttack()
    {
        if (Application.isPlaying && nightRunning && !jumpscareTriggered)
            TryStartAttack();
    }

    [ContextMenu("Test/Restart Night")]
    private void TestRestart()
    {
        if (Application.isPlaying)
            BeginNight();
    }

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

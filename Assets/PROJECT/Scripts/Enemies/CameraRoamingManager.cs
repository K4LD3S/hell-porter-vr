
using System.Collections.Generic;
using UnityEngine;

public class CameraRoamingManager : MonoBehaviour
{
    [Header("Enemies")]
    [SerializeField] private EnemyAI[] enemies;

    [Header("Camera Roaming Points")]
    [SerializeField] private Transform[] roamingPoints;

    [Header("Movement Settings")]
    [SerializeField, Min(0.5f)]
    private float minMoveInterval = 8f;

    [SerializeField, Min(0.5f)]
    private float maxMoveInterval = 15f;

    [Header("Game References")]
    [SerializeField] private GameClock clock;
    [SerializeField] private BatterySystem battery;
    [SerializeField] private EnemyDirector director;

    private int[] currentPoints;
    private float[] moveTimers;

    private void Start()
    {
        if (enemies == null || roamingPoints == null ||
            roamingPoints.Length == 0)
        {
            Debug.LogError(
                "[ROAMING] Missing enemies or camera points."
            );
            enabled = false;
            return;
        }

        currentPoints = new int[enemies.Length];
        moveTimers = new float[enemies.Length];

        for (int i = 0; i < enemies.Length; i++)
        {
            currentPoints[i] = -1;

            if (enemies[i] != null)
                MoveToRandomCamera(i);
        }
    }

    private void Update()
    {
        if (currentPoints == null)
            return;

        bool nightActive = IsNightActive();

        for (int i = 0; i < enemies.Length; i++)
        {
            EnemyAI enemy = enemies[i];

            if (enemy == null)
                continue;

            // An attacking enemy is controlled
            // exclusively by EnemyAI.
            if (enemy.State != EnemyState.Idle)
            {
                currentPoints[i] = -1;
                continue;
            }

            // Hide roaming enemies at victory,
            // blackout or game over.
            if (!nightActive || enemy.IsBlackoutLocked)
            {
                enemy.SetRoamingVisual(false, null);
                currentPoints[i] = -1;
                continue;
            }

            moveTimers[i] -= Time.deltaTime;

            bool needsNewPosition =
                currentPoints[i] < 0 ||
                moveTimers[i] <= 0f ||
                IsAttackCameraOccupied(currentPoints[i]);

            if (needsNewPosition)
            {
                MoveToRandomCamera(i);
            }
            else
            {
                enemy.SetRoamingVisual(
                    true,
                    roamingPoints[currentPoints[i]]
                );
            }
        }
    }

    private bool IsNightActive()
    {
        if (battery != null && battery.IsEmpty)
            return false;

        if (director != null &&
            director.JumpscareEnemy != null)
            return false;

        if (clock != null &&
            clock.CurrentHour >= clock.endHour)
            return false;

        return true;
    }

    private void MoveToRandomCamera(int enemyIndex)
    {
        EnemyAI enemy = enemies[enemyIndex];

        if (enemy == null ||
            enemy.State != EnemyState.Idle)
            return;

        List<int> available = new List<int>();

        for (int i = 0; i < roamingPoints.Length; i++)
        {
            if (roamingPoints[i] == null)
                continue;

            if (IsRoamingCameraOccupied(i, enemyIndex))
                continue;

            if (IsAttackCameraOccupied(i))
                continue;

            available.Add(i);
        }

        // Try not to choose the same camera
        // twice in a row.
        if (available.Count > 1)
            available.Remove(currentPoints[enemyIndex]);

        if (available.Count == 0)
        {
            enemy.SetRoamingVisual(false, null);
            currentPoints[enemyIndex] = -1;
            moveTimers[enemyIndex] = 1f;
            return;
        }

        int selected = available[
            Random.Range(0, available.Count)
        ];

        currentPoints[enemyIndex] = selected;

        enemy.SetRoamingVisual(
            true,
            roamingPoints[selected]
        );

        moveTimers[enemyIndex] = Random.Range(
            minMoveInterval,
            Mathf.Max(minMoveInterval, maxMoveInterval)
        );

        Debug.Log(
            "[ROAMING] " + enemy.name +
            " moved to " + roamingPoints[selected].name
        );
    }

    private bool IsRoamingCameraOccupied(
        int pointIndex,
        int excludedEnemyIndex)
    {
        for (int i = 0; i < enemies.Length; i++)
        {
            if (i == excludedEnemyIndex)
                continue;

            if (enemies[i] == null)
                continue;

            if (enemies[i].State != EnemyState.Idle)
                continue;

            if (currentPoints[i] == pointIndex)
                return true;
        }

        return false;
    }

    private bool IsAttackCameraOccupied(int pointIndex)
    {
        Transform point = roamingPoints[pointIndex];

        if (point == null)
            return false;

        foreach (EnemyAI enemy in enemies)
        {
            if (enemy == null)
                continue;

            if (enemy.State != EnemyState.OnCamera)
                continue;

            // Avoid overlapping a roaming enemy
            // with an enemy already attacking
            // at the same camera position.
            if (Vector3.Distance(
                    enemy.transform.position,
                    point.position) < 0.25f)
                return true;
        }

        return false;
    }

    private void OnDisable()
    {
        if (enemies == null)
            return;

        foreach (EnemyAI enemy in enemies)
        {
            if (enemy != null &&
                enemy.State == EnemyState.Idle)
            {
                enemy.SetRoamingVisual(false, null);
            }
        }
    }
}

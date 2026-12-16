
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(EventScheduler))]
public sealed class NightEventLogger : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameFlowManager gameFlowManager;
    [SerializeField] private EnemyDirector enemyDirector;

    [Header("Victory Settings")]
    [SerializeField] private GameObject victoryText;
    [SerializeField] private string victoryEventId = "night_victory";

    [Header("Difficulty Settings")]
    [SerializeField] private string twoEnemiesEventId = "enemy_allow_2";

    [Header("Debug")]
    [SerializeField] private bool victoryTriggered = false;

    private EventScheduler scheduler;

    private void OnEnable()
    {
        scheduler = GetComponent<EventScheduler>();

        if (scheduler != null)
        {
            scheduler.OnEventTriggered += HandleEvent;
        }
    }

    private void Start()
    {
        if (victoryText != null)
            victoryText.SetActive(false);
    }

    private void OnDisable()
    {
        if (scheduler != null)
        {
            scheduler.OnEventTriggered -= HandleEvent;
        }
    }

    private void HandleEvent(string eventId)
    {
        Debug.Log("[ESDEVENIMENT] " + eventId, this);

        if (victoryTriggered)
            return;

        // DIFFICULTY INCREASE AT 03:00
        if (eventId == twoEnemiesEventId)
        {
            if (enemyDirector != null)
            {
                enemyDirector.AllowTwoEnemies();

                Debug.Log(
                    "[DIFFICULTY] Two enemies unlocked!"
                );
            }

            return;
        }

        // VICTORY AT 06:00
        if (eventId == victoryEventId)
        {
            if (enemyDirector != null &&
                enemyDirector.JumpscareEnemy != null)
            {
                return;
            }

            TriggerVictory();
        }
    }

    private void TriggerVictory()
    {
        victoryTriggered = true;

        Debug.Log("VICTORY! NIGHT SURVIVED!");

        if (enemyDirector != null)
        {
            enemyDirector.EndNight();
        }

        if (victoryText != null)
        {
            victoryText.SetActive(true);
        }

        if (gameFlowManager != null)
        {
            gameFlowManager.HandleVictory();
        }
        else
        {
            Debug.LogError(
                "NightEventLogger: GameFlowManager is missing!"
            );
        }
    }
}


using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameFlowManager : MonoBehaviour
{
    [Header("Menu Scene")]
    [SerializeField]
    private string menuSceneName = "MainMenu";

    [Header("Return Delays")]
    [SerializeField, Min(0f)]
    private float gameOverReturnDelay = 4f;

    [SerializeField, Min(0f)]
    private float victoryReturnDelay = 5f;

    [Header("Debug")]
    [SerializeField]
    private bool returningToMenu = false;

    private Coroutine returnRoutine;

    // ========================================
    // GAME OVER
    // ========================================

    public void HandleGameOver()
    {
        if (returningToMenu)
            return;

        Debug.Log("GAME OVER - Returning to menu");

        StartReturn(gameOverReturnDelay);
    }

    // ========================================
    // VICTORY
    // ========================================

    public void HandleVictory()
    {
        if (returningToMenu)
            return;

        Debug.Log("VICTORY - Returning to menu");

        StartReturn(victoryReturnDelay);
    }

    // ========================================
    // RETURN SEQUENCE
    // ========================================

    private void StartReturn(float delay)
    {
        returningToMenu = true;

        returnRoutine = StartCoroutine(
            ReturnToMenuAfterDelay(delay)
        );
    }

    private IEnumerator ReturnToMenuAfterDelay(
        float delay)
    {
        // Works even if Game Over pauses the game.
        yield return new WaitForSecondsRealtime(delay);

        ReturnToMenu();
    }

    // ========================================
    // LOAD MENU
    // ========================================

    public void ReturnToMenu()
    {
        if (!Application.isPlaying)
            return;

        // Undo the pause from EnemyDirector.
        Time.timeScale = 1f;

        Debug.Log("LOADING MAIN MENU");

        SceneManager.LoadScene(
            menuSceneName,
            LoadSceneMode.Single
        );
    }

    private void OnDisable()
    {
        if (returnRoutine != null)
        {
            StopCoroutine(returnRoutine);
            returnRoutine = null;
        }
    }

    // ========================================
    // DEBUG
    // ========================================

    [ContextMenu("Test/Return To Menu")]
    private void TestReturnToMenu()
    {
        if (Application.isPlaying)
            ReturnToMenu();
    }
}

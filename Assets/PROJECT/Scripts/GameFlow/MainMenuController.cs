
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [Header("Scene Settings")]
    [SerializeField]
    private string gameSceneName = "Main_01";

    private bool isLoading = false;

    // Called by the VR START GAME button.
    public void StartGame()
    {
        if (!Application.isPlaying || isLoading)
            return;

        isLoading = true;

        // Ensure gameplay is not paused.
        Time.timeScale = 1f;

        Debug.Log("STARTING NEW GAME");

        SceneManager.LoadScene(
            gameSceneName,
            LoadSceneMode.Single
        );
    }
}

using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameOverManager : MonoBehaviour
{
    [Header("References")]
    public PlayerHealth playerHealth;
    public GameObject gameOverPanel;
    public CanvasGroup panelCanvasGroup;   // Optional, for the fade-in
    public Button restartButton;
    public Button quitButton;              // Optional

    [Header("Behaviour")]
    [Tooltip("Player scripts to switch off on death (Player Input, Player Movement, Combo Controller...)")]
    public Behaviour[] disableOnDeath;
    public float showDelay = 1.0f;         // Pause before the screen appears
    public float fadeDuration = 1.0f;
    public bool freezeTimeOnGameOver = true;

    private bool shown;

    [Tooltip("If ticked, disables every script on the Player object except PlayerHealth.")]
    public bool disableAllPlayerScripts = true;

    void Awake()
    {
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (restartButton != null) restartButton.onClick.AddListener(Restart);
        if (quitButton != null) quitButton.onClick.AddListener(QuitGame);
    }

    void OnEnable()
    {
        if (playerHealth != null) playerHealth.onDeath.AddListener(ShowGameOver);
    }

    void OnDisable()
    {
        if (playerHealth != null) playerHealth.onDeath.RemoveListener(ShowGameOver);
    }

    public void ShowGameOver()
    {
        if (shown) return;
        shown = true;
        StartCoroutine(GameOverRoutine());
    }

    private IEnumerator GameOverRoutine()
    {
        // Stop the player from moving or attacking
        //foreach (Behaviour b in disableOnDeath)
        //{
        //    if (b != null) b.enabled = false;
        //}

        // Stop the player from moving or attacking
        if (disableAllPlayerScripts && playerHealth != null)
        {
            foreach (MonoBehaviour mb in playerHealth.GetComponents<MonoBehaviour>())
            {
                if (mb != playerHealth) mb.enabled = false;
            }
        }

        foreach (Behaviour b in disableOnDeath)
        {
            if (b != null) b.enabled = false;
        }


        // Short beat so the final hit can be seen
        yield return new WaitForSeconds(showDelay);

        gameOverPanel.SetActive(true);

        // Mouse cursor for the buttons
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Fade in (unscaled time so it still works if the game is frozen)
        if (panelCanvasGroup != null)
        {
            panelCanvasGroup.alpha = 0f;
            float t = 0f;
            while (t < fadeDuration)
            {
                t += Time.unscaledDeltaTime;
                panelCanvasGroup.alpha = Mathf.Clamp01(t / fadeDuration);
                yield return null;
            }
            panelCanvasGroup.alpha = 1f;
        }

        if (freezeTimeOnGameOver) Time.timeScale = 0f;
    }

    public void Restart()
    {
        Time.timeScale = 1f; // Always reset, or the reloaded scene stays frozen
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
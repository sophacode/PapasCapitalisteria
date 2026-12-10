using UnityEngine;
using UnityEngine.SceneManagement;

public class EndGame : MonoBehaviour
{
    private const string EndGameSceneName = "EndGame";
    private const string MainMenuSceneName = "MainMenu";

    private static bool endingWasWon;
    private static float finalMoneyStatus;
    private static float finalMoralsStatus;
    private static bool endingConfigured;

    public static void LoadEnding(bool wasWon, float moneyStatus, float moralsStatus)
    {
        endingWasWon = wasWon;
        finalMoneyStatus = Mathf.Clamp01(moneyStatus);
        finalMoralsStatus = Mathf.Clamp01(moralsStatus);
        endingConfigured = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(EndGameSceneName);
    }

    private void Start()
    {
        Time.timeScale = 1f;
        AudioManager.PauseBackgroundMusic();
        if (!endingConfigured)
        {
            endingWasWon = false;
            finalMoneyStatus = 0f;
            finalMoralsStatus = 0f;
        }

        endingConfigured = false;
        DialogueManager dialogueManager = FindAnyObjectByType<DialogueManager>();
        if (dialogueManager == null)
        {
            Debug.LogError("The EndGame scene requires a DialogueManager.", this);
            return;
        }

        dialogueManager.StartEndingDialogue(
            endingWasWon,
            finalMoneyStatus,
            finalMoralsStatus,
            ReturnToMainMenu);
    }

    private static void ReturnToMainMenu()
    {
        AudioManager.ResumeBackgroundMusic();
        SceneManager.LoadScene(MainMenuSceneName);
    }
}
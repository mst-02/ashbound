using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public bool isGameOver = false;
    public bool isVictory = false;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    public void TriggerGameOver(string reason)
    {
        if (isGameOver || isVictory) return;

        isGameOver = true;
        Debug.Log("GAME OVER: " + reason);

        Time.timeScale = NetworkGameBridge.IsOnlineSession ? 1f : 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void TriggerVictory(string message)
    {
        if (isGameOver || isVictory) return;

        isVictory = true;
        Debug.Log("VICTORY! ESCAPED ASHBOUND: " + message);

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}

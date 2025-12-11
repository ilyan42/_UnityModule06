using UnityEngine;

public class GameManager : MonoBehaviour
{
    public GameObject gameOverUI;
    public GameObject victoryUI;
    public bool isGameOver = false;
    public bool isVictory = false;
    public TMPro.TMP_Text keyText;

    void Start()
    {
        if (gameOverUI != null)
            gameOverUI.SetActive(false);
        if (victoryUI != null)
            victoryUI.SetActive(false);
        if (keyText != null)
            keyText.text = "0 / 3";
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            triggerVictory();
        }
    }

    public void triggerGameOver()
    {
        if (isGameOver) return;

        isGameOver = true;
        if (gameOverUI != null)
            gameOverUI.SetActive(true);
        Debug.Log("Game Over triggered");
    }

    public void triggerVictory()
    {
        if (isVictory) return;

        isVictory = true;
        if (victoryUI != null)
            victoryUI.SetActive(true);
        Debug.Log("Victory triggered");
    }
}
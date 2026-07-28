using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameResultUI : MonoBehaviour
{
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TMP_Text resultText;

    public void ShowVictory()
    {
        resultPanel.SetActive(true);
        resultText.text = "ПОБЕДА!";
    }

    public void ShowDefeat()
    {
        resultPanel.SetActive(true);
        resultText.text = "ПОРАЖЕНИЕ";
    }

    public void RestartGame()
    {
        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }
}
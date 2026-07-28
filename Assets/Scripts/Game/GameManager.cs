using UnityEngine;

public class GameManager : MonoBehaviour
{
    [SerializeField] private Health radiantThrone;
    [SerializeField] private Health direThrone;
    [SerializeField] private GameResultUI resultUI;

    private bool gameEnded;
    public bool GameEnded => gameEnded;
    
    private void Start()
    {
        if (radiantThrone != null)
        {
            radiantThrone.OnDeath += OnRadiantThroneDestroyed;
        }

        if (direThrone != null)
        {
            direThrone.OnDeath += OnDireThroneDestroyed;
        }
    }

    private void OnDestroy()
    {
        if (radiantThrone != null)
        {
            radiantThrone.OnDeath -= OnRadiantThroneDestroyed;
        }

        if (direThrone != null)
        {
            direThrone.OnDeath -= OnDireThroneDestroyed;
        }
    }

    private void OnDireThroneDestroyed(Health throne)
    {

        EndGame(true);
    }

    private void OnRadiantThroneDestroyed(Health throne)
    {

        EndGame(false);
    }

    private void EndGame(bool victory)
    {
        if (gameEnded)
            return;

        gameEnded = true;

        Debug.Log("GAME MANAGER: Показываем результат");

        if (resultUI == null)
        {
            Debug.LogError("GAME MANAGER: ResultUI = NULL!");
            return;
        }

        if (victory)
        {
            resultUI.ShowVictory();
        }
        else
        {
            resultUI.ShowDefeat();
        }
    }
}
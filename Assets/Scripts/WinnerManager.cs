using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using Unity.Netcode;
using static Unity.Collections.AllocatorManager;

public class WinnerManager : MonoBehaviour
{
    [Header("UI Elements")]
    public TextMeshProUGUI winnerText;
    public Button returnButton;

    private void Start()
    {
        // Get winner info from PlayerPrefs
        bool heroWon = PlayerPrefs.GetInt("HeroWon", 0) == 1;

        // Display winner
        if (heroWon)
        {
            winnerText.text = "HERO WINS!";
            winnerText.color = Color.green;
        }
        else
        {
            winnerText.text = "VILLAIN WINS!";
            winnerText.color = Color.red;
        }

        // Add button listener
        returnButton.onClick.AddListener(OnReturnClicked);

        // Shutdown network
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.Shutdown();
        }
    }

    private void OnReturnClicked()
    {
        // Make sure network is fully shutdown
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
        {
            NetworkManager.Singleton.Shutdown();
        }

        // Return to main menu
        SceneManager.LoadScene("MainMenu");
    }

    private void OnDestroy()
    {
        if (returnButton != null)
            returnButton.onClick.RemoveListener(OnReturnClicked);
    }
}
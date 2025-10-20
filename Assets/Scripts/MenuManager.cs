using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;
using UnityEngine.SceneManagement;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using Unity.Netcode.Transports.UTP;
using TMPro;
using System.Threading.Tasks;

public class MainMenuManager : MonoBehaviour
{
    [Header("UI Buttons")]
    public Button hostButton;
    public Button joinButton;

    [Header("Join Code UI")]
    public TMP_InputField joinCodeInput;
    public TextMeshProUGUI joinCodeDisplay;
    public TextMeshProUGUI statusText; // Shows "Waiting for player..." etc.

    [Header("Player Prefab")]
    [SerializeField] private GameObject playerPrefab;

    private bool isWaitingForPlayer = false;

    private async void Start()
    {
        // Initialize Unity Services
        await InitializeUnityServices();

        hostButton.onClick.AddListener(async () => await OnHostClicked());
        joinButton.onClick.AddListener(async () => await OnJoinClicked());

        // Hide status text initially
        if (statusText != null)
        {
            statusText.text = "";
        }
    }

    private async Task InitializeUnityServices()
    {
        try
        {
            await UnityServices.InitializeAsync();
            
            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
                Debug.Log("Signed in anonymously: " + AuthenticationService.Instance.PlayerId);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("Failed to initialize Unity Services: " + e);
        }
    }

    private async Task OnHostClicked()
    {
        Debug.Log("Host button clicked!");

        // Disable button to prevent multiple clicks
        hostButton.interactable = false;

        try
        {
            // Show loading status
            if (statusText != null)
            {
                statusText.text = "Creating lobby...";
            }

            // Allocate Relay with max 1 connection (host + 1 client = 2 players total)
            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(1);

            // Get join code
            string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
            Debug.Log("Join Code: " + joinCode);

            // Display join code to host
            if (joinCodeDisplay != null)
            {
                joinCodeDisplay.text = $"Join Code: {joinCode}";
            }

            // Configure transport
            var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            transport.SetHostRelayData(
                allocation.RelayServer.IpV4,
                (ushort)allocation.RelayServer.Port,
                allocation.AllocationIdBytes,
                allocation.Key,
                allocation.ConnectionData
            );

            // Start as host
            if (NetworkManager.Singleton.StartHost())
            {
                Debug.Log("Host started successfully with Relay!");
                
                // Update status
                if (statusText != null)
                {
                    statusText.text = "Waiting for player to join...";
                }

                // Subscribe to client connected event
                NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
                
                isWaitingForPlayer = true;
            }
            else
            {
                Debug.LogError("Failed to start host!");
                hostButton.interactable = true;
                
                if (statusText != null)
                {
                    statusText.text = "Failed to start host!";
                }
            }
        }
        catch (RelayServiceException e)
        {
            Debug.LogError("Relay allocation failed: " + e);
            hostButton.interactable = true;
            
            if (statusText != null)
            {
                statusText.text = "Failed to create lobby!";
            }
        }
    }

    private void OnClientConnected(ulong clientId)
    {
        // Only proceed if we're the host and waiting for a player
        if (!NetworkManager.Singleton.IsHost || !isWaitingForPlayer)
            return;

        // Check if this is a new client (not the host)
        if (clientId != NetworkManager.Singleton.LocalClientId)
        {
            Debug.Log($"Client {clientId} connected! Starting game...");
            
            isWaitingForPlayer = false;

            // Update status
            if (statusText != null)
            {
                statusText.text = "Player joined! Starting game...";
            }

            // Unsubscribe from event
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;

            // Load game scene (this will be synced to all clients)
            NetworkManager.Singleton.SceneManager.LoadScene("GameScene", LoadSceneMode.Single);
        }
    }

    private async Task OnJoinClicked()
    {
        Debug.Log("Join button clicked!");

        if (string.IsNullOrEmpty(joinCodeInput.text))
        {
            Debug.LogError("Join code is empty!");
            
            if (statusText != null)
            {
                statusText.text = "Please enter a join code!";
            }
            return;
        }

        // Disable button
        joinButton.interactable = false;

        try
        {
            // Show connecting status
            if (statusText != null)
            {
                statusText.text = "Connecting...";
            }

            // Join allocation using join code
            JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(joinCodeInput.text);

            // Configure transport
            var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            transport.SetClientRelayData(
                joinAllocation.RelayServer.IpV4,
                (ushort)joinAllocation.RelayServer.Port,
                joinAllocation.AllocationIdBytes,
                joinAllocation.Key,
                joinAllocation.ConnectionData,
                joinAllocation.HostConnectionData
            );

            // Start as client
            if (NetworkManager.Singleton.StartClient())
            {
                Debug.Log("Client started successfully with Relay!");
                
                if (statusText != null)
                {
                    statusText.text = "Connected! Waiting for host...";
                }
            }
            else
            {
                Debug.LogError("Failed to start client!");
                joinButton.interactable = true;
                
                if (statusText != null)
                {
                    statusText.text = "Failed to connect!";
                }
            }
        }
        catch (RelayServiceException e)
        {
            Debug.LogError("Failed to join Relay: " + e);
            joinButton.interactable = true;
            
            if (statusText != null)
            {
                statusText.text = "Invalid join code or connection failed!";
            }
        }
    }

    private void OnDestroy()
    {
        // Clean up event subscriptions
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
        }

        if (hostButton != null)
            hostButton.onClick.RemoveAllListeners();
        if (joinButton != null)
            joinButton.onClick.RemoveAllListeners();
    }
}
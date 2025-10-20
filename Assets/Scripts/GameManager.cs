using UnityEngine;
using Unity.Netcode;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class GameManager : NetworkBehaviour
{
    [Header("Prefabs")]
    public GameObject heroPrefab;
    public GameObject villainPrefab;

    [Header("Spawn Points")]
    public Transform heroSpawnPoint;
    public Transform villainSpawnPoint;

    private Dictionary<ulong, GameObject> playerObjects = new Dictionary<ulong, GameObject>();
    private NetworkVariable<int> playersSpawned = new NetworkVariable<int>(0);

    private void Awake()
    {
        // Make players not collide with each other
        int playerLayer = LayerMask.NameToLayer("Player");
        Physics2D.IgnoreLayerCollision(playerLayer, playerLayer, true);
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (IsServer)
        {
            Debug.Log("GameManager spawned on server. Spawning all connected players...");
            
            // Spawn all currently connected clients
            foreach (var clientId in NetworkManager.Singleton.ConnectedClientsIds)
            {
                SpawnPlayerForClient(clientId);
            }

            // Subscribe for future connections (shouldn't happen in 2-player game, but just in case)
            NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnectedInGame;
        }
    }

    private void OnClientConnectedInGame(ulong clientId)
    {
        // This handles late joiners (if any)
        Debug.Log($"Client {clientId} connected after game started!");
        SpawnPlayerForClient(clientId);
    }

    private void SpawnPlayerForClient(ulong clientId)
    {
        // Check if already spawned
        if (playerObjects.ContainsKey(clientId))
        {
            Debug.Log($"Player for client {clientId} already spawned!");
            return;
        }

        // Determine if this should be hero or villain
        bool isHero = playersSpawned.Value == 0; // First player is hero
        
        Debug.Log($"Spawning player for client {clientId} as {(isHero ? "Hero" : "Villain")}");

        GameObject prefabToSpawn = isHero ? heroPrefab : villainPrefab;
        Transform spawnPoint = isHero ? heroSpawnPoint : villainSpawnPoint;

        // Instantiate player
        GameObject playerObj = Instantiate(prefabToSpawn, spawnPoint.position, Quaternion.identity);
        NetworkObject netObj = playerObj.GetComponent<NetworkObject>();
        
        // Spawn as player object
        netObj.SpawnAsPlayerObject(clientId);

        // Set role
        PlayerController playerController = playerObj.GetComponent<PlayerController>();
        if (playerController != null)
        {
            playerController.isHero.Value = isHero;
        }

        // Track spawned player
        playerObjects[clientId] = playerObj;
        playersSpawned.Value++;

        Debug.Log($"Successfully spawned {(isHero ? "Hero" : "Villain")} for client {clientId}. Total players: {playersSpawned.Value}");
    }

    public void OnPlayerDied(bool heroLost)
    {
        bool heroWon = !heroLost;
        LoadWinnerSceneClientRpc(heroWon);
    }

    [ClientRpc]
    private void LoadWinnerSceneClientRpc(bool heroWon)
    {
        PlayerPrefs.SetInt("HeroWon", heroWon ? 1 : 0);
        PlayerPrefs.Save();

        SceneManager.LoadScene("WinnerScene");
    }

    public override void OnDestroy()
    {
        if (IsServer && NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnectedInGame;
        }

        base.OnDestroy();
    }
}
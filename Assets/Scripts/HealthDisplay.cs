using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;
using TMPro;

public class HealthDisplay : NetworkBehaviour
{
    [Header("UI References")]
    public Slider healthSlider;
    public TextMeshProUGUI healthText;

    private PlayerController playerController;

    private void Start()
    {
        playerController = GetComponent<PlayerController>();

        if (playerController != null)
        {
            // Subscribe to health changes
            playerController.health.OnValueChanged += OnHealthChanged;

            // Initialize
            UpdateHealthUI(playerController.health.Value);
        }
    }

    private void OnHealthChanged(int previousValue, int newValue)
    {
        UpdateHealthUI(newValue);
    }

    private void UpdateHealthUI(int health)
    {
        if (healthSlider != null)
        {
            healthSlider.value = health;
        }

        if (healthText != null)
        {
            healthText.text = $"HP: {health}/100";
        }
    }

    public override void OnDestroy()
    {
        if (playerController != null)
        {
            playerController.health.OnValueChanged -= OnHealthChanged;
        }
        base.OnDestroy();
    }
}
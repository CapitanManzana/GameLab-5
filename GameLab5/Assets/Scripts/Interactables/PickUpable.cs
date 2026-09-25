using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// An interactable item that can be picked up without freezing player movement.
/// Implements IInteractable for seamless integration with PlayerController.
/// </summary>
public class PickUpable : MonoBehaviour, IInteractable
{
    [Header("Settings")]
    [Tooltip("Prompt message displayed when looking at this object.")]
    [SerializeField] private string _promptMessage = "Pick Up";

    [Tooltip("The UI panel that displays the paper/document content on screen upon pickup.")]
    [FormerlySerializedAs("paperUI")]
    [SerializeField] private GameObject _paperUI;

    public string PromptMessage => _promptMessage;

    // Pickups do NOT freeze player movement or camera
    public bool FreezePlayer => false;

    private void Start()
    {
        if (_paperUI != null)
        {
            _paperUI.SetActive(false);
        }
    }

    /// <summary>
    /// Triggered when the player aims at this item and presses the interact button.
    /// </summary>
    public void OnInteract(PlayerController player)
    {
        if (_paperUI != null)
        {
            _paperUI.SetActive(true);
        }

        // Collect the item from the world
        Destroy(gameObject);
    }

    public void OnExitInteract()
    {
        if (_paperUI != null)
        {
            _paperUI.SetActive(false);
        }
    }
}

using UnityEngine;

/* =========================================================================================================
 * PUZZLE PICKABLE OBJECT (ABSTRACT BASE CLASS FOR PUZZLE PICKUPS)
 * =========================================================================================================
 * Abstract base class for physical objects scattered in the game world that belong to a puzzle.
 * Implements IInteractable with non-freezing player movement.
 * 
 * PURPOSE:
 * - Other puzzle-specific pickups (like DressPiecePickup, MissingLetterPiece) inherit from this class.
 * - When the player interacts ('E'), it automatically plays feedback, triggers its DialogTrigger if assigned,
 *   removes the item from the world, and calls OnPickedUp so the derived script can notify its specific puzzle.
 * =========================================================================================================
 */
/// <summary>
/// Abstract base class for puzzle items in the world that can be collected to progress a puzzle.
/// </summary>
[RequireComponent(typeof(Collider))]
public abstract class PuzzlePickableObject : MonoBehaviour, IInteractable
{
    [Header("Pickable Settings")]
    [Tooltip("Prompt displayed in the HUD when looking at this object.")]
    [SerializeField] private string _promptMessage = "Pick Up";

    [Tooltip("Optional sound effect played when the object is picked up.")]
    [SerializeField] private AudioClip _pickupSound;

    [Tooltip("If true, destroys the GameObject upon pickup. If false, simply deactivates it.")]
    [SerializeField] private bool _destroyOnPickup = true;

    [Header("Dialogue Trigger")]
    [Tooltip("Optional DialogTrigger activated when this item is picked up. Auto-detects if attached to the same GameObject.")]
    [SerializeField] protected DialogTrigger _pickupDialogTrigger;

    private bool _isPickedUp = false;

    #region IInteractable Properties
    /// <summary>
    /// Interaction prompt text.
    /// </summary>
    public virtual string PromptMessage => _promptMessage;

    /// <summary>
    /// Picking up an item does not freeze player movement or camera.
    /// </summary>
    public virtual bool FreezePlayer => false;
    #endregion

    protected virtual void Awake()
    {
        if (_pickupDialogTrigger == null)
        {
            TryGetComponent(out _pickupDialogTrigger);
        }
    }

    /// <summary>
    /// Triggered when the player aims at this item and presses the interact key ('E').
    /// </summary>
    public virtual void OnInteract(PlayerController player)
    {
        if (_isPickedUp) return;
        _isPickedUp = true;

        // Play pickup audio if assigned
        if (_pickupSound != null)
        {
            AudioSource.PlayClipAtPoint(_pickupSound, transform.position);
        }

        // Notify derived puzzle logic
        OnPickedUp(player);

        // Trigger dialogue via DialogTrigger
        TriggerPickupThought(player);

        // If a DialogTrigger on this same GameObject is actively playing a conversation,
        // hide visuals and colliders immediately and wait until the dialogue ends before destroying/deactivating.
        if (_pickupDialogTrigger != null && _pickupDialogTrigger.IsCurrentDialogue && _pickupDialogTrigger.gameObject == gameObject)
        {
            HideVisualsAndColliders();
            _pickupDialogTrigger.OnDialogueFinished += HandleDialogueFinished;
        }
        else
        {
            RemoveFromWorld();
        }
    }

    /// <summary>
    /// Triggers the assigned or attached DialogTrigger when this item is collected.
    /// </summary>
    /// <param name="player">The player controller collecting this item.</param>
    protected virtual void TriggerPickupThought(PlayerController player)
    {
        if (_pickupDialogTrigger == null)
        {
            TryGetComponent(out _pickupDialogTrigger);
        }

        if (_pickupDialogTrigger != null && _pickupDialogTrigger.HasDialogueData)
        {
            _pickupDialogTrigger.StartDialogue(player);
        }
    }

    private void HideVisualsAndColliders()
    {
        Collider[] colliders = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null) colliders[i].enabled = false;
        }

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null) renderers[i].enabled = false;
        }
    }

    private void HandleDialogueFinished()
    {
        if (_pickupDialogTrigger != null)
        {
            _pickupDialogTrigger.OnDialogueFinished -= HandleDialogueFinished;
        }

        RemoveFromWorld();
    }

    private void RemoveFromWorld()
    {
        if (this == null || gameObject == null) return;

        if (_destroyOnPickup)
        {
            Destroy(gameObject);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    public virtual void OnExitInteract()
    {
        // Non-freezing instant pickup has no exit state
    }

    /// <summary>
    /// Called when the player picks up this item.
    /// Derived classes must implement this to communicate with their respective puzzle.
    /// </summary>
    /// <param name="player">The PlayerController that collected the item.</param>
    protected abstract void OnPickedUp(PlayerController player);
}

using UnityEngine;

/* =========================================================================================================
 * PUZZLE PICKABLE OBJECT (ABSTRACT BASE CLASS FOR PUZZLE PICKUPS)
 * =========================================================================================================
 * Abstract base class for physical objects scattered in the game world that belong to a puzzle.
 * Implements IInteractable with non-freezing player movement.
 * 
 * PURPOSE:
 * - Other puzzle-specific pickups (like DressPiecePickup, KeyPickup, FusePickup) inherit from this class.
 * - When the player interacts ('E'), it automatically plays feedback, removes the item from the world,
 *   and calls OnPickedUp so the derived script can notify its specific puzzle.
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

    /// <summary>
    /// Triggered when the player aims at this item and presses the interact key ('E').
    /// </summary>
    public virtual void OnInteract(PlayerController player)
    {
        // Play pickup audio if assigned
        if (_pickupSound != null)
        {
            AudioSource.PlayClipAtPoint(_pickupSound, transform.position);
        }

        // Notify derived puzzle logic
        OnPickedUp(player);

        // Remove from the world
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

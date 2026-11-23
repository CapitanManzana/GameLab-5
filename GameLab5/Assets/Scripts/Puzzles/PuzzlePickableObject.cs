using UnityEngine;
using UnityEngine.Localization;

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
public abstract class PuzzlePickableObject : MonoBehaviour, IInteractable, ISaveable
{
    [Header("Save System")]
    [Tooltip("Unique ID for this collectible item to track whether it has been picked up. If left empty, one will be generated automatically.")]
    [SerializeField] private string _uniqueId;

    [Header("Pickable Settings")]
    [Tooltip("Prompt displayed in the HUD when looking at this object.")]
    [SerializeField] private string _promptMessage = "Pick Up";

    [Tooltip("Optional localized string reference for the prompt.")]
    [SerializeField] private LocalizedString _localizedPrompt = new LocalizedString("UI", "prompt.pickup");

    [Tooltip("Optional sound effect played when the object is picked up.")]
    [SerializeField] private AudioClip _pickupSound;

    [Tooltip("If true, destroys the GameObject upon pickup. If false, simply deactivates it.")]
    [SerializeField] private bool _destroyOnPickup = true;

    [Header("Dialogue Trigger")]
    [Tooltip("Optional DialogTrigger activated when this item is picked up. Auto-detects if attached to the same GameObject.")]
    [SerializeField] protected DialogTrigger _pickupDialogTrigger;

    private bool _isPickedUp = false;

    public bool IsPickedUp => _isPickedUp;

    public string UniqueId
    {
        get
        {
            if (string.IsNullOrEmpty(_uniqueId))
            {
                string sceneName = gameObject.scene.IsValid() ? gameObject.scene.name : "Scene";
                _uniqueId = $"{sceneName}_{gameObject.name}_{Mathf.RoundToInt(transform.position.x * 10)}_{Mathf.RoundToInt(transform.position.y * 10)}_{Mathf.RoundToInt(transform.position.z * 10)}";
            }
            return _uniqueId;
        }
    }

#if UNITY_EDITOR
    protected virtual void OnValidate()
    {
        if (string.IsNullOrEmpty(_uniqueId) && !Application.isPlaying && gameObject.scene.IsValid() && !UnityEditor.PrefabUtility.IsPartOfPrefabAsset(this) && !UnityEditor.AssetDatabase.IsAssetImportWorkerProcess())
        {
            _uniqueId = System.Guid.NewGuid().ToString().Substring(0, 8) + "_" + gameObject.name;
            UnityEditor.EditorUtility.SetDirty(this);
        }
    }
#endif

    #region IInteractable Properties
    /// <summary>
    /// Interaction prompt text.
    /// </summary>
    public virtual string PromptMessage => _promptMessage;
    public virtual LocalizedString LocalizedPrompt => (_localizedPrompt != null && !_localizedPrompt.IsEmpty) ? _localizedPrompt : new LocalizedString("UI", "prompt.pickup");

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

        if (GetComponentInParent<InteractableHighlighter>() == null && GetComponentInChildren<InteractableHighlighter>(true) == null)
        {
            gameObject.AddComponent<InteractableHighlighter>();
        }
    }

    protected virtual void Start()
    {
        // Object removal is strictly driven by LoadData(data) during save restoration,
        // or by OnInteract(player) when collected by the player.
    }

    /// <summary>
    /// Triggered when the player aims at this item and presses the interact key ('E').
    /// </summary>
    public virtual void OnInteract(PlayerController player)
    {
        if (_isPickedUp) return;
        _isPickedUp = true;

        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.RegisterCollectedObject(UniqueId);
        }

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
        // hide visuals and colliders immediately and wait until the dialogue ends before deactivating.
        if (_pickupDialogTrigger != null && _pickupDialogTrigger.IsCurrentDialogue && _pickupDialogTrigger.gameObject == gameObject)
        {
            HideVisualsAndColliders();
            _pickupDialogTrigger.OnDialogueFinished -= HandleDialogueFinished;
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

        if (_pickupDialogTrigger != null)
        {
            AssignSequentialPuzzlePickupDialogue(_pickupDialogTrigger);
            if (_pickupDialogTrigger.HasDialogueData)
            {
                _pickupDialogTrigger.StartDialogue(player);
            }
        }
    }

    private void AssignSequentialPuzzlePickupDialogue(DialogTrigger trigger)
    {
        if (trigger == null || string.IsNullOrWhiteSpace(trigger.DialogID)) return;

        string id = trigger.DialogID.Trim();
        int lastDot = id.LastIndexOf('.');
        if (lastDot <= 0 || lastDot >= id.Length - 1) return;

        string suffix = id.Substring(lastDot + 1);
        if (!int.TryParse(suffix, out _)) return;

        string prefix = id.Substring(0, lastDot + 1);

        PuzzlePickableObject[] allPickups = FindObjectsByType<PuzzlePickableObject>(FindObjectsInactive.Include);
        int collectedInGroup = 0;
        int totalInGroup = 0;

        if (allPickups != null)
        {
            for (int i = 0; i < allPickups.Length; i++)
            {
                PuzzlePickableObject p = allPickups[i];
                if (p == null) continue;

                DialogTrigger dt = p._pickupDialogTrigger != null ? p._pickupDialogTrigger : p.GetComponent<DialogTrigger>();
                if (dt != null && !string.IsNullOrWhiteSpace(dt.DialogID) &&
                    dt.DialogID.Trim().StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase))
                {
                    totalInGroup++;
                    if (p._isPickedUp)
                    {
                        collectedInGroup++;
                    }
                }
            }
        }

        if (collectedInGroup <= 0) collectedInGroup = 1;
        if (totalInGroup > 0) collectedInGroup = Mathf.Clamp(collectedInGroup, 1, totalInGroup);

        string orderedId = prefix + collectedInGroup;
        DialogLoader loader = DialogLoader.GetLoader();
        if (loader != null && loader.TryGetDialogData(orderedId, out DialogData orderedData))
        {
            trigger.SetDialogData(orderedData);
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

    private void ShowVisualsAndColliders()
    {
        Collider[] colliders = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null) colliders[i].enabled = true;
        }

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null) renderers[i].enabled = true;
        }
    }

    private void HandleDialogueFinished()
    {
        if (_pickupDialogTrigger != null)
        {
            _pickupDialogTrigger.OnDialogueFinished -= HandleDialogueFinished;
        }

        if (_isPickedUp)
        {
            RemoveFromWorld();
        }
    }

    public void RemoveFromWorld()
    {
        if (this == null || gameObject == null) return;

        // Deactivate instead of destroying so the pickup remains discoverable for save slot reconciliation
        gameObject.SetActive(false);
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

    #region ISaveable Implementation
    public virtual void SaveData(GameSaveData data)
    {
        if (_isPickedUp)
        {
            if (!data.collectedObjectIds.Contains(UniqueId))
            {
                data.collectedObjectIds.Add(UniqueId);
            }
        }
        else
        {
            data.collectedObjectIds.Remove(UniqueId);
        }
    }

    public virtual void LoadData(GameSaveData data)
    {
        if (_pickupDialogTrigger != null)
        {
            _pickupDialogTrigger.OnDialogueFinished -= HandleDialogueFinished;
        }

        if (data != null && data.collectedObjectIds != null && data.collectedObjectIds.Contains(UniqueId))
        {
            _isPickedUp = true;
            RemoveFromWorld();
        }
        else
        {
            _isPickedUp = false;
            ShowVisualsAndColliders();
            if (gameObject != null && !gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }
        }
    }
    #endregion
}

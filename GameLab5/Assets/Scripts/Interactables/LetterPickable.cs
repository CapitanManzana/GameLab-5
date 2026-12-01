using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Serialization;

/// <summary>
/// An interactable item that can be picked up without freezing player movement.
/// Implements IInteractable for seamless integration with PlayerController and DialogTrigger,
/// and ISaveable to track its picked-up state across save files.
/// </summary>
public class LetterPickable : MonoBehaviour, IInteractable, ISaveable
{
    [Header("Save System")]
    [Tooltip("Unique ID for this pickable item to track whether it has been collected. If empty, auto-generates.")]
    [SerializeField] private string _uniqueId;

    [Header("Settings")]
    [Tooltip("Prompt message displayed when looking at this object.")]
    [SerializeField] private string _promptMessage = "Pick Up";

    [Tooltip("Optional localized string reference for the prompt.")]
    [SerializeField] private LocalizedString _localizedPrompt = new LocalizedString("UI", "prompt.pickup");

    [Tooltip("The UI panel that displays the paper/document content on screen upon pickup.")]
    [FormerlySerializedAs("paperUI")]
    [SerializeField] private GameObject _paperUI;

    [Header("Dialogue Trigger")]
    [Tooltip("Optional DialogTrigger activated when this item is picked up. Auto-detects if attached to the same GameObject.")]
    [SerializeField] private DialogTrigger _dialogTrigger;

    private bool _isPickedUp = false;
    private string _initialDialogId;
    private DialogData _initialDialogData;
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
    private void OnValidate()
    {
        if (string.IsNullOrEmpty(_uniqueId) && !Application.isPlaying && gameObject.scene.IsValid() && !UnityEditor.PrefabUtility.IsPartOfPrefabAsset(this) && !UnityEditor.AssetDatabase.IsAssetImportWorkerProcess())
        {
            _uniqueId = System.Guid.NewGuid().ToString().Substring(0, 8) + "_" + gameObject.name;
            UnityEditor.EditorUtility.SetDirty(this);
        }
    }
#endif

    public string PromptMessage => _promptMessage;
    public LocalizedString LocalizedPrompt => (_localizedPrompt != null && !_localizedPrompt.IsEmpty) ? _localizedPrompt : new LocalizedString("UI", "prompt.pickup");

    // Pickups do NOT freeze player movement or camera
    public bool FreezePlayer => false;

    private void Awake()
    {
        if (_dialogTrigger == null)
        {
            TryGetComponent(out _dialogTrigger);
        }

        if (_dialogTrigger != null)
        {
            _initialDialogId = _dialogTrigger.DialogID;
            _initialDialogData = _dialogTrigger.DialogData;
        }
    }

    private void Start()
    {
        if (!_isPickedUp && _paperUI != null)
        {
            _paperUI.SetActive(false);
        }
    }

    /// <summary>
    /// Triggered when the player aims at this item and presses the interact button.
    /// </summary>
    public void OnInteract(PlayerController player)
    {
        if (_isPickedUp) return;
        _isPickedUp = true;

        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.RegisterCollectedObject(UniqueId);
        }

        if (_paperUI != null)
        {
            _paperUI.SetActive(true);
        }

        if (_dialogTrigger == null)
        {
            TryGetComponent(out _dialogTrigger);
        }

        if (_dialogTrigger != null)
        {
            AssignSequentialPickupDialogue(_dialogTrigger);
            if (_dialogTrigger.HasDialogueData)
            {
                _dialogTrigger.StartDialogue(player);
            }
        }

        // If a DialogTrigger on this same GameObject is actively playing a conversation,
        // hide visuals and colliders immediately and deactivate once the dialogue ends.
        if (_dialogTrigger != null && _dialogTrigger.IsCurrentDialogue && _dialogTrigger.gameObject == gameObject)
        {
            HideVisualsAndColliders();
            _dialogTrigger.OnDialogueFinished -= HandleDialogueFinished;
            _dialogTrigger.OnDialogueFinished += HandleDialogueFinished;
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Ensures that sequential puzzle pickups (e.g., 'letter.dorm.1' through 'letter.dorm.4')
    /// always play their narrative dialogue in strict chronological order (1 -> 2 -> 3 -> 4),
    /// regardless of which physical piece the player interacts with first.
    /// </summary>
    private void AssignSequentialPickupDialogue(DialogTrigger trigger)
    {
        if (trigger == null) return;

        string sourceId = !string.IsNullOrWhiteSpace(_initialDialogId) ? _initialDialogId.Trim() : (trigger.DialogID ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(sourceId)) return;

        int lastDot = sourceId.LastIndexOf('.');
        if (lastDot <= 0 || lastDot >= sourceId.Length - 1) return;

        string suffix = sourceId.Substring(lastDot + 1);
        if (!int.TryParse(suffix, out _)) return;

        string prefix = sourceId.Substring(0, lastDot + 1); // e.g., "letter.dorm."

        LetterPickable[] allPickups = FindObjectsByType<LetterPickable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int collectedInGroup = 0;
        int totalInGroup = 0;

        if (allPickups != null)
        {
            for (int i = 0; i < allPickups.Length; i++)
            {
                LetterPickable p = allPickups[i];
                if (p == null) continue;

                DialogTrigger dt = p._dialogTrigger != null ? p._dialogTrigger : p.GetComponent<DialogTrigger>();
                string pieceId = !string.IsNullOrWhiteSpace(p._initialDialogId)
                    ? p._initialDialogId.Trim()
                    : (dt != null && !string.IsNullOrWhiteSpace(dt.DialogID) ? dt.DialogID.Trim() : string.Empty);

                if (!string.IsNullOrEmpty(pieceId) &&
                    pieceId.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase))
                {
                    totalInGroup++;
                    bool isCollected = p._isPickedUp || (SaveManager.Instance != null && SaveManager.Instance.IsObjectCollected(p.UniqueId));
                    if (isCollected)
                    {
                        collectedInGroup++;
                    }
                }
            }
        }

        if (collectedInGroup <= 0) collectedInGroup = 1;
        if (totalInGroup > 0) collectedInGroup = Mathf.Clamp(collectedInGroup, 1, totalInGroup);

        string orderedId = prefix + collectedInGroup;
        trigger.DialogID = orderedId;

        DialogLoader loader = DialogLoader.GetLoader();
        if (loader != null && loader.TryGetDialogData(orderedId, out DialogData orderedData) && orderedData != null)
        {
            trigger.SetDialogData(orderedData);
            return;
        }

        // Fallback when no DialogLoader is in scene: copy the serialized DialogData chain from the matching group piece
        if (allPickups != null)
        {
            for (int i = 0; i < allPickups.Length; i++)
            {
                LetterPickable p = allPickups[i];
                if (p == null) continue;

                string pieceId = !string.IsNullOrWhiteSpace(p._initialDialogId) ? p._initialDialogId.Trim() : string.Empty;
                if (string.Equals(pieceId, orderedId, System.StringComparison.OrdinalIgnoreCase) && p._initialDialogData != null)
                {
                    trigger.SetDialogData(p._initialDialogData);
                    return;
                }
            }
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
        if (_dialogTrigger != null)
        {
            _dialogTrigger.OnDialogueFinished -= HandleDialogueFinished;
        }

        if (_isPickedUp && this != null && gameObject != null)
        {
            gameObject.SetActive(false);
        }
    }

    public void OnExitInteract()
    {
        // Instant pickup: do not deactivate _paperUI here because _paperUI is the permanent piece inside the Book UI.
    }

    #region ISaveable Implementation
    public void SaveData(GameSaveData data)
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

        // Also save whether the corresponding Book UI piece was snapped into its slot
        if (_paperUI != null && _paperUI.TryGetComponent<UIDraggable>(out var draggable))
        {
            string snapId = UniqueId + "_BookSnapped";
            var snapEntry = data.customObjects.Find(o => o.objectId == snapId);
            if (snapEntry == null)
            {
                snapEntry = new CustomObjectSaveData { objectId = snapId };
                data.customObjects.Add(snapEntry);
            }
            snapEntry.isActive = _isPickedUp && draggable.IsSnapped;
        }
    }

    public void LoadData(GameSaveData data)
    {
        if (_dialogTrigger != null)
        {
            _dialogTrigger.OnDialogueFinished -= HandleDialogueFinished;
        }

        bool isCollected = data != null && data.collectedObjectIds != null && data.collectedObjectIds.Contains(UniqueId);
        if (isCollected)
        {
            _isPickedUp = true;

            if (_paperUI != null)
            {
                _paperUI.SetActive(true);
                if (_paperUI.TryGetComponent<UIDraggable>(out var draggable))
                {
                    string snapId = UniqueId + "_BookSnapped";
                    var snapEntry = data.customObjects != null ? data.customObjects.Find(o => o.objectId == snapId) : null;
                    draggable.SetSnappedState(snapEntry != null && snapEntry.isActive);
                }
            }

            if (gameObject != null)
            {
                gameObject.SetActive(false);
            }
        }
        else
        {
            _isPickedUp = false;

            if (_paperUI != null)
            {
                if (_paperUI.TryGetComponent<UIDraggable>(out var draggable))
                {
                    draggable.SetSnappedState(false);
                }
                _paperUI.SetActive(false);
            }

            ShowVisualsAndColliders();

            if (gameObject != null && !gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }
        }
    }
    #endregion
}

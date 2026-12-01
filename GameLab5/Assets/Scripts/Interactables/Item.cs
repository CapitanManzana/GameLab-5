using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Events;

/// <summary>
/// Simple interactable item.
/// Supports UnityEvents on interaction, integrates with the save system (ISaveable),
/// and plays an attached DialogTrigger once, remaining visible in the scene while
/// becoming non-interactable afterward.
/// </summary>
public class Item : MonoBehaviour, IInteractable, ISaveable
{
    [Header("Save System")]
    [Tooltip("Unique ID for this pickable item to track whether it has been collected. If empty, auto-generates.")]
    [SerializeField] private string _uniqueId;

    [Tooltip("Localized string reference for the prompt.")]
    [SerializeField] private LocalizedString _localizedPrompt = new LocalizedString("UI", "prompt.pickup");

    [Header("Dialogue (Optional)")]
    [Tooltip("Optional DialogTrigger attached to this object or referenced. If attached, the GameObject will wait for the dialogue to finish before deactivating.")]
    [SerializeField] private DialogTrigger _dialogTrigger;

    [Header("Events")]
    [SerializeField] private UnityEvent _onInteract;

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
    private void OnValidate()
    {
        if (string.IsNullOrEmpty(_uniqueId) && !Application.isPlaying && gameObject.scene.IsValid() && !UnityEditor.PrefabUtility.IsPartOfPrefabAsset(this))
        {
            _uniqueId = System.Guid.NewGuid().ToString().Substring(0, 8) + "_" + gameObject.name;
            UnityEditor.EditorUtility.SetDirty(this);
        }
    }
#endif

    public string PromptMessage => (_localizedPrompt != null && !_localizedPrompt.IsEmpty) ? _localizedPrompt.GetLocalizedString() : "Pick Up";
    public LocalizedString LocalizedPrompt => (_localizedPrompt != null && !_localizedPrompt.IsEmpty) ? _localizedPrompt : new LocalizedString("UI", "prompt.pickup");
    public bool FreezePlayer => false;
    public bool CanInteract() => !_isPickedUp;

    private void Awake()
    {
        if (_dialogTrigger == null)
        {
            TryGetComponent(out _dialogTrigger);
        }
    }

    public void OnInteract(PlayerController player)
    {
        if (_isPickedUp) return;
        _isPickedUp = true;

        // Register immediately in SaveManager so it counts as collected even while dialogue is still active
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.RegisterCollectedObject(UniqueId);
        }

        _onInteract?.Invoke();

        if (_dialogTrigger == null)
        {
            TryGetComponent(out _dialogTrigger);
        }

        // Upgrade legacy placeholder or pouch trigger to progression-aware pouch dialogue
        if (_dialogTrigger != null)
        {
            ApplyPouchProgressionDialogueIfNeeded(_dialogTrigger);
        }

        // If the DialogTrigger has not been started yet by UnityEvents, start it now
        if (_dialogTrigger != null && !_dialogTrigger.IsCurrentDialogue && _dialogTrigger.HasDialogueData)
        {
            _dialogTrigger.StartDialogue(player);
        }
    }

    private void ApplyPouchProgressionDialogueIfNeeded(DialogTrigger trigger)
    {
        if (trigger == null) return;

        string id = trigger.DialogID != null ? trigger.DialogID.Trim() : string.Empty;
        bool isPouchObject = name.IndexOf("pouch", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                             string.Equals(id, "kofte.bag", System.StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(id, "pouch.dorm", System.StringComparison.OrdinalIgnoreCase);

        if (!isPouchObject) return;

        DialogLoader loader = DialogLoader.GetLoader();
        if (loader == null) return;

        if (loader.TryGetDialogData("kofte.bag", out DialogData bagData) && bagData != null)
        {
            var stitches = FindAnyObjectByType<StitchesPuzzle>(FindObjectsInactive.Include);
            string tailId = "pouch.dorm.none";
            if (stitches != null)
            {
                if (stitches.IsSolved || stitches.Kofte_isFinishingMending)
                {
                    tailId = "pouch.dorm.complete";
                }
                else if (stitches.GatheredPieces > 0)
                {
                    tailId = "pouch.dorm.partial";
                }
            }

            if (loader.TryGetDialogData(tailId, out DialogData tailData) && tailData != null)
            {
                DialogData tail = bagData;
                int guard = 0;
                while (tail.next != null && guard++ < 64)
                {
                    tail = tail.next;
                }
                tail.next = tailData;
                tail.nextLocID = tailData.locID;
            }

            trigger.DialogID = "kofte.bag";
            trigger.SetDialogData(bagData);
        }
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
    }

    public void LoadData(GameSaveData data)
    {
        _isPickedUp = data != null && data.collectedObjectIds != null && data.collectedObjectIds.Contains(UniqueId);
    }
    #endregion
}

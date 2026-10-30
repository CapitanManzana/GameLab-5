using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Events;

/// <summary>
/// Simple interactable item pickup.
/// Supports UnityEvents on interaction, integrates with the save system (ISaveable),
/// and seamlessly handles attached DialogTriggers, ensuring dialogue finishes playing
/// before completely deactivating the GameObject.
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

        // If the DialogTrigger has not been started yet by UnityEvents, start it now
        if (_dialogTrigger != null && !_dialogTrigger.IsCurrentDialogue && _dialogTrigger.HasDialogueData)
        {
            _dialogTrigger.StartDialogue(player);
        }

        // If a DialogTrigger on this same GameObject is actively playing dialogue,
        // hide visuals and colliders immediately so it feels picked up,
        // but wait until the dialogue finishes before deactivating the GameObject.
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

        if (this != null && gameObject != null)
        {
            gameObject.SetActive(false);
        }
    }

    private void OnDisable()
    {
        if (_dialogTrigger != null)
        {
            _dialogTrigger.OnDialogueFinished -= HandleDialogueFinished;
        }
    }

    private void OnDestroy()
    {
        if (_dialogTrigger != null)
        {
            _dialogTrigger.OnDialogueFinished -= HandleDialogueFinished;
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
        if (_dialogTrigger != null)
        {
            _dialogTrigger.OnDialogueFinished -= HandleDialogueFinished;
        }

        bool isCollected = data != null && data.collectedObjectIds != null && data.collectedObjectIds.Contains(UniqueId);
        if (isCollected)
        {
            _isPickedUp = true;
            if (gameObject != null)
            {
                gameObject.SetActive(false);
            }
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

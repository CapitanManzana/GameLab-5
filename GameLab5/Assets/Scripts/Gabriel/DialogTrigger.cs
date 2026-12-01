using System;
using UnityEngine;
using UnityEngine.Localization;

public enum DialogTriggerMode
{
    Character = 0,
    Object = 1
}

[Serializable]
public class DialogData
{
    public string locID;
    public string speaker;
    public string nextLocID;
    [SerializeReference] public DialogData next;

    public DialogData() { }

    public DialogData(string locID, string speaker, DialogData next, string nextLocID = "")
    {
        this.locID = locID;
        this.speaker = speaker;
        this.next = next;
        this.nextLocID = nextLocID;
    }
}

/// <summary>
/// Interactable dialogue source in the game world.
/// Supports two modes:
/// - Character: Standalone NPC or trigger zone with its own HUD prompt, distance check, and trigger-on-enter.
/// - Object: Attached to an interactable item or puzzle that already has its own IInteractable script.
/// </summary>
public class DialogTrigger : MonoBehaviour, IInteractable, ISaveable
{
    private static DialogTrigger _activeTrigger;

    [Header("Save System")]
    [Tooltip("Unique ID for tracking whether this dialogue trigger has been played/read across saves. If empty, auto-generates.")]
    [SerializeField] private string _uniqueId;

    public string UniqueId
    {
        get
        {
            string sceneName = gameObject.scene.IsValid() ? gameObject.scene.name : "Scene";
            if (string.IsNullOrEmpty(_uniqueId) || _uniqueId == "1d8147d8_DialogueTrigger" || !_uniqueId.Contains(sceneName))
            {
                string idPart = (!string.IsNullOrEmpty(_dialogID) && _dialogID != "temp") ? _dialogID : $"{Mathf.RoundToInt(transform.position.x * 10)}_{Mathf.RoundToInt(transform.position.y * 10)}_{Mathf.RoundToInt(transform.position.z * 10)}";
                _uniqueId = $"{sceneName}_{gameObject.name}_{idPart}";
            }
            return _uniqueId;
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        AutoDetectTriggerMode();
        if (string.IsNullOrEmpty(_uniqueId) && !Application.isPlaying && gameObject.scene.IsValid() && !UnityEditor.PrefabUtility.IsPartOfPrefabAsset(this))
        {
            _uniqueId = System.Guid.NewGuid().ToString().Substring(0, 8) + "_" + gameObject.name;
            UnityEditor.EditorUtility.SetDirty(this);
        }
    }
#endif

    [Header("Mode")]
    [Tooltip("Character: Standalone NPC/trigger with its own interaction prompt and distance check. Object: Triggered by another interactable or puzzle script on this object.")]
    [SerializeField] private DialogTriggerMode _triggerMode = DialogTriggerMode.Character;

    [Header("Dialogue Content")]
    [Tooltip("Identifier matching the 'Dialog ID' column in Dialogue.csv (e.g. 'letter.dorm.3').")]
    [SerializeField] private string _dialogID;

    [Tooltip("Optional portrait sprite for the speaker.")]
    [SerializeField] private Sprite _speakerSprite;

    [SerializeReference] private DialogData _dialogData;

    [Header("Interaction Settings")]
    [Tooltip("Prompt message displayed on the HUD when aiming at this interactable.")]
    [SerializeField] private string _promptMessage = "Interact";

    [Tooltip("Optional localized string reference for the prompt.")]
    [SerializeField] private LocalizedString _localizedPrompt = new LocalizedString("UI", "prompt.interact");

    [Tooltip("Maximum conversation distance. If the player walks further away, the dialogue automatically ends.")]
    [SerializeField] private float _conversationDistance = 7f;

    [Tooltip("If true, automatically starts dialogue when the player walks into a Trigger collider.")]
    [SerializeField] private bool _triggerOnEnter = false;

    [Tooltip("If true, dialogue can only be triggered once.")]
    [SerializeField] private bool _playOnce = false;

    public event Action OnDialogueFinished;

    private bool _hasPlayed = false;
    private bool _hasCompletedConversation = false;
    private bool _isCutsceneControlled = false;
    private bool _isCurrentDialogue = false;
    private bool _isSubscribedToInput = false;
    private int _dialogueStartFrame = -1;
    private int _lastAdvanceFrame = -1;
    private DialogData _currentNode;
    private Transform _playerTransform;
    private DialogController _controller;

    private NoteManager _noteManager;
    private bool _isNoteIdSet = false;

    public DialogTriggerMode TriggerMode
    {
        get => _triggerMode;
        set => _triggerMode = value;
    }

    public bool TriggerOnEnter
    {
        get => _triggerOnEnter;
        set => _triggerOnEnter = value;
    }

    public string DialogID
    {
        get => _dialogID;
        set => _dialogID = value;
    }

    public DialogData DialogData => _dialogData;
    public bool IsCurrentDialogue => _isCurrentDialogue;
    public bool HasDialogueData => _dialogData != null && !string.IsNullOrEmpty(_dialogData.locID);
    public bool HasPlayed
    {
        get => _hasPlayed;
        set => _hasPlayed = value;
    }
    public bool IsRead
    {
        get => _hasPlayed;
        set => _hasPlayed = value;
    }

    public void CutsceneDialogueTrigger()
    {
        _isCutsceneControlled = true;

        if (!_isCurrentDialogue)
        {
            if (!_hasPlayed)
            {
                StartDialogue();
            }
            return;
        }

        AdvanceDialogueNode(completeTypingAndAdvance: true);
    }
    public void MarkAsRead()
    {
        _hasPlayed = true;
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.RegisterDialogTriggerRead(UniqueId);
            if (!string.IsNullOrEmpty(_dialogID) && _dialogID != "temp")
            {
                SaveManager.Instance.RegisterDialogTriggerRead(_dialogID);
            }
        }
    }

    public void MarkAsUnread()
    {
        _hasPlayed = false;
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.UnregisterDialogTriggerRead(UniqueId);
            if (!string.IsNullOrEmpty(_dialogID) && _dialogID != "temp")
            {
                SaveManager.Instance.UnregisterDialogTriggerRead(_dialogID);
            }
        }
    }

    public void SetDialogData(DialogData data)
    {
        _dialogData = data;
    }

    #region IInteractable Implementation
    public string PromptMessage => _promptMessage;
    public LocalizedString LocalizedPrompt => (_localizedPrompt != null && !_localizedPrompt.IsEmpty) ? _localizedPrompt : null;

    // Talking doesn't freeze the character by default, but cancels if the player walks away in Character mode
    public bool FreezePlayer => false;

    public bool CanInteract()
    {
        if (_triggerMode == DialogTriggerMode.Object) return false;
        if (_playOnce && _hasPlayed) return false;

        string trimmedId = _dialogID != null ? _dialogID.Trim() : string.Empty;
        if (!string.IsNullOrEmpty(trimmedId) && string.Equals(trimmedId, "temp", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (_dialogData != null && !string.IsNullOrEmpty(_dialogData.locID) &&
            string.Equals(_dialogData.locID.Trim(), "temp", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return HasDialogueData || !string.IsNullOrEmpty(trimmedId);
    }

    public void OnInteract(PlayerController player)
    {
        if (_triggerMode == DialogTriggerMode.Object) return;
        if (_playOnce && _hasPlayed) return;

        if (player != null)
        {
            _playerTransform = player.transform;
        }

        if (!_isCurrentDialogue)
        {
            StartDialogue();
        }
    }

    public void OnExitInteract()
    {
        StopDialogue();
    }
    #endregion

    private void Reset()
    {
        AutoDetectTriggerMode();
    }

    private void Awake()
    {
        EnsureDialogDataLoaded();
    }

    private void OnEnable()
    {
        SubscribeToInput();
    }

    private void Start()
    {
        this._noteManager = GetComponentInParent<NoteManager>(); // TODO FIX
        _controller = GetDialogueSystem();
        SubscribeToInput();
        EnsureDialogDataLoaded();

        if (SaveManager.Instance != null &&
            (SaveManager.Instance.IsDialogTriggerRead(UniqueId) ||
            (!string.IsNullOrEmpty(_dialogID) && _dialogID != "temp" && SaveManager.Instance.IsDialogTriggerRead(_dialogID))))
        {
            _hasPlayed = true;
            _hasCompletedConversation = true;
        }

        if (Application.isPlaying)
        {
            Transform visualiser = transform.Find("Visualiser");
            if (visualiser != null)
            {
                MeshRenderer mr = visualiser.GetComponent<MeshRenderer>();
                if (mr != null) mr.enabled = false;
            }
        }
    }

    private void OnDisable()
    {
        UnsubscribeFromInput();
        if (_activeTrigger == this)
        {
            _activeTrigger = null;
        }
    }

    private void OnDestroy()
    {
        UnsubscribeFromInput();
        if (_activeTrigger == this)
        {
            _activeTrigger = null;
        }
    }

    public void AutoDetectTriggerMode()
    {
        IInteractable[] interactables = GetComponents<IInteractable>();
        for (int i = 0; i < interactables.Length; i++)
        {
            if (interactables[i] != null && !ReferenceEquals(interactables[i], this))
            {
                _triggerMode = DialogTriggerMode.Object;
                return;
            }
        }

        if (GetComponent<MissingLettersPuzzle>() != null)
        {
            _triggerMode = DialogTriggerMode.Object;
        }
    }

    private void EnsureDialogDataLoaded()
    {
        if (string.IsNullOrEmpty(_dialogID)) return;

        DialogLoader loader = DialogLoader.GetLoader();
        if (loader != null && loader.TryGetDialogData(_dialogID.Trim(), out DialogData loadedData) && loadedData != null)
        {
            _dialogData = loadedData;
        }
        else if (_dialogData == null || string.IsNullOrEmpty(_dialogData.locID))
        {
            _dialogData = new DialogData(_dialogID.Trim(), "Sahka", null);
        }

        EnsureDynamicProgressionDialogData();
    }

    public void ReloadDialogData()
    {
        _dialogData = null;
        EnsureDialogDataLoaded();
    }

    [ContextMenu("Update Dialog ID to 'letter.dorm.2'")]
    public void UpdateDialogId()
    {
        this._dialogData.locID = "letter.dorm.2";
        this._dialogID = "letter.dorm.2";
        EnsureDialogDataLoaded();
    }

    public void SetNoteId()
    {
        if (this._isNoteIdSet || this._noteManager == null) return;

        if (GetComponent<LetterPickable>() != null ||
            (!string.IsNullOrEmpty(_dialogID) &&
             _dialogID != "temp" &&
             _dialogID.StartsWith("letter.dorm.", StringComparison.OrdinalIgnoreCase)))
        {
            this._isNoteIdSet = true;
            return;
        }

        this._isNoteIdSet = true;
        string id = this._noteManager.GetNextNoteId();
        if (string.IsNullOrEmpty(id)) return;

        if (this._dialogData == null)
        {
            this._dialogData = new DialogData();
        }

        this._dialogData.locID = id;
        this._dialogID = id;
        EnsureDialogDataLoaded();
    }

    private void SubscribeToInput()
    {
        if (_isSubscribedToInput || InputManager.Instance == null) return;
        InputManager.Instance.OnInteractPerformed += NextDialog;
        _isSubscribedToInput = true;
    }

    private void UnsubscribeFromInput()
    {
        if (!_isSubscribedToInput || InputManager.Instance == null) return;
        InputManager.Instance.OnInteractPerformed -= NextDialog;
        _isSubscribedToInput = false;
    }

    private void Update()
    {
        if (!_isCurrentDialogue) return;

        if (!_isSubscribedToInput)
        {
            SubscribeToInput();
        }

        if (!_isCutsceneControlled)
        {
            bool playerInputUnavailable = !_isSubscribedToInput || InputManager.Instance == null || InputManager.Instance.Actions == null || !InputManager.Instance.Actions.Player.enabled;

#if ENABLE_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null)
            {
                if (playerInputUnavailable && keyboard.eKey.wasPressedThisFrame)
                {
                    NextDialog();
                    return;
                }

                if (Time.timeScale > 0f && Puzzle.ActivePuzzle == null &&
                    (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
                {
                    NextDialog();
                    return;
                }
            }

            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && Time.timeScale > 0f && Puzzle.ActivePuzzle == null && Cursor.lockState == CursorLockMode.Locked)
            {
                NextDialog();
                return;
            }
#else
            if (playerInputUnavailable && Input.GetKeyDown(KeyCode.E))
            {
                NextDialog();
                return;
            }
            if (Time.timeScale > 0f && Puzzle.ActivePuzzle == null && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
            {
                NextDialog();
                return;
            }
#endif
        }

        // Distance cancellation: if the player walks further away than conversation distance, close dialogue (disabled during scripted cutscenes)
        if (_isCurrentDialogue && !_isCutsceneControlled && _playerTransform != null)
        {
            if (Vector3.Distance(_playerTransform.position, transform.position) > _conversationDistance)
            {
                StopDialogue();
            }
        }
    }

    private bool IsPlayer(Collider other)
    {
        if (other == null) return false;
        if (other.CompareTag("Player")) return true;
        if (other.GetComponentInParent<PlayerController>() != null) return true;
        if (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag("Player")) return true;
        return false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other)) return;

        if (_triggerOnEnter)
        {
            if (_playOnce && _hasPlayed) return;

            _playerTransform = other.transform;
            if (!_isCurrentDialogue)
            {
                StartDialogue();
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        // Distance check in Update() handles cancellation smoothly if the player walks away
    }

    public void StartDialogue(PlayerController player)
    {
        if (player != null)
        {
            _playerTransform = player.transform;
        }
        else if (_playerTransform == null && PlayerController.Instance != null)
        {
            _playerTransform = PlayerController.Instance.transform;
        }

        StartDialogue();
    }

    public void StartDialogue()
    {
        if (_playOnce && _hasPlayed) return;

        EnsureDialogDataLoaded();
        EnsureDynamicProgressionDialogData();

        if (_dialogData == null || string.IsNullOrEmpty(_dialogData.locID))
        {
            Debug.LogWarning($"[DialogTrigger] No DialogData assigned on '{name}' (DialogID: '{_dialogID}').", this);
            return;
        }

        if (!string.IsNullOrEmpty(_dialogID) && _dialogID.Trim().StartsWith("cutscene.", StringComparison.OrdinalIgnoreCase))
        {
            _isCutsceneControlled = true;
        }

        if (_playerTransform == null && PlayerController.Instance != null)
        {
            _playerTransform = PlayerController.Instance.transform;
        }

        // If another DialogTrigger was currently active, stop it cleanly first
        if (_activeTrigger != null && _activeTrigger != this)
        {
            _activeTrigger.StopDialogueInternal(closeUI: false);
        }

        DialogController dialogue = GetDialogueSystem();
        if (dialogue == null)
        {
            Debug.LogWarning("[DialogTrigger] No DialogController found in scene or on player!", this);
            return;
        }

        SubscribeToInput();

        _activeTrigger = this;
        _currentNode = _dialogData;
        _hasPlayed = true;
        _isCurrentDialogue = true;
        _dialogueStartFrame = Time.frameCount;

        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.RegisterDialogTriggerRead(UniqueId);
            if (!string.IsNullOrEmpty(_dialogID) && _dialogID != "temp")
            {
                SaveManager.Instance.RegisterDialogTriggerRead(_dialogID);
            }
        }

        DisplayCurrentNode();
    }

    public void StartDialogueById(string dialogId, PlayerController player = null)
    {
        if (string.IsNullOrWhiteSpace(dialogId)) return;

        _dialogID = dialogId.Trim();
        _dialogData = null;
        EnsureDialogDataLoaded();

        if (player != null)
        {
            _playerTransform = player.transform;
        }

        bool prevPlayOnce = _playOnce;
        _playOnce = false;
        StartDialogue();
        _playOnce = prevPlayOnce;
    }

    private void EnsureDynamicProgressionDialogData()
    {
        if (string.IsNullOrWhiteSpace(_dialogID)) return;

        string id = _dialogID.Trim();
        DialogLoader loader = DialogLoader.GetLoader();

        // Juhan follow-up continuation after initial conversation finished
        if (string.Equals(id, "juhan.conversation.1", StringComparison.OrdinalIgnoreCase) && _hasCompletedConversation)
        {
            bool dormReady = IsDormitoryProgressionReady();
            string followUpId = dormReady ? "juhan.conversation.ready" : "juhan.conversation.followup";
            if (loader != null && loader.TryGetDialogData(followUpId, out DialogData followData) && followData != null)
            {
                _dialogData = followData;
                return;
            }
        }

        // Classroom middle desk progression based on solved puzzles
        if (string.Equals(id, "classroom.middledesk", StringComparison.OrdinalIgnoreCase))
        {
            string deskId = ResolveClassroomMiddleDeskDialogId();
            if (loader != null && loader.TryGetDialogData(deskId, out DialogData deskData) && deskData != null)
            {
                _dialogData = deskData;
                return;
            }
        }

        // Classroom doors progression reflection
        if (string.Equals(id, "morerooms.door", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(id, "foodhall.door", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(id, "outdoor.door", StringComparison.OrdinalIgnoreCase))
        {
            var factCheck = FindAnyObjectByType<FactCheckPuzzle>(FindObjectsInactive.Include);
            var samiNote = FindAnyObjectByType<SamiNotePuzzle>(FindObjectsInactive.Include);
            if (factCheck != null && samiNote != null && factCheck.IsSolved && samiNote.IsSolved)
            {
                if (loader != null && loader.TryGetDialogData("classroom.door.all_done", out DialogData doneData) && doneData != null)
                {
                    _dialogData = doneData;
                    return;
                }
            }
        }
    }

    private static bool IsDormitoryProgressionReady()
    {
        var stitches = FindAnyObjectByType<StitchesPuzzle>(FindObjectsInactive.Include);
        var bookLetter = FindAnyObjectByType<BookLetterPuzzle>(FindObjectsInactive.Include);
        bool stitchesDone = stitches != null && (stitches.IsSolved || stitches.Kofte_isFinishingMending);
        bool letterDone = bookLetter != null && bookLetter.IsCompleted;
        return stitchesDone && letterDone;
    }

    private static string ResolveClassroomMiddleDeskDialogId()
    {
        var factCheck = FindAnyObjectByType<FactCheckPuzzle>(FindObjectsInactive.Include);
        var samiNote = FindAnyObjectByType<SamiNotePuzzle>(FindObjectsInactive.Include);
        bool factSolved = factCheck != null && factCheck.IsSolved;
        bool noteSolved = samiNote != null && samiNote.IsSolved;

        if (factSolved && noteSolved) return "classroom.middledesk.2";
        if (factSolved) return "classroom.middledesk.1_fact";
        if (noteSolved) return "classroom.middledesk.1_note";
        return "classroom.middledesk.0";
    }

    private void DisplayCurrentNode()
    {
        if (_currentNode == null) return;
        SetNoteId();

        DialogController dialogue = GetDialogueSystem();
        if (dialogue != null)
        {
            dialogue.SetSpeaker(_currentNode.speaker, _speakerSprite);
            dialogue.ShowDialog(_currentNode.locID);
        }
        else
        {
            Debug.LogWarning("[DialogTrigger] No DialogController found in scene or on player!", this);
        }
    }

    public void StopDialogue()
    {
        StopDialogueInternal(closeUI: true);
    }

    private void StopDialogueInternal(bool closeUI)
    {
        if (!_isCurrentDialogue) return;
        _isCurrentDialogue = false;
        _currentNode = null;

        if (_activeTrigger == this)
        {
            _activeTrigger = null;
        }

        if (closeUI)
        {
            DialogController dialogue = GetDialogueSystem();
            if (dialogue != null)
            {
                dialogue.DialogeLeft();
            }
        }

        OnDialogueFinished?.Invoke();
    }

    private void NextDialog()
    {
        if (_isCutsceneControlled) return;
        AdvanceDialogueNode(completeTypingAndAdvance: false);
    }

    private void AdvanceDialogueNode(bool completeTypingAndAdvance)
    {
        if (!_isCurrentDialogue) return;

        // Prevent the same 'E' press or timeline cue frame from advancing twice
        if (Time.frameCount == _dialogueStartFrame || Time.frameCount == _lastAdvanceFrame) return;
        _lastAdvanceFrame = Time.frameCount;

        DialogController dialogue = GetDialogueSystem();

        // First 'E' press while typing reveals the full current line immediately (cutscene cues complete & advance directly)
        if (dialogue != null && dialogue.IsTyping)
        {
            dialogue.CompleteTyping();
            if (!completeTypingAndAdvance)
            {
                return;
            }
        }

        // Second 'E' press (or cutscene cue) advances to the next node or closes the dialogue
        if (_currentNode != null && _currentNode.next != null)
        {
            _currentNode = _currentNode.next;
            DisplayCurrentNode();
        }
        else
        {
            _hasCompletedConversation = true;
            StopDialogue();
        }
    }

    private DialogController GetDialogueSystem()
    {
        if (_controller != null) return _controller;

        // 1. Try centralized singleton
        if (DialogController.Instance != null)
        {
            _controller = DialogController.Instance;
            return _controller;
        }

        // 2. Try on player
        if (_playerTransform != null)
        {
            DialogController onPlayer = _playerTransform.GetComponent<DialogController>();
            if (onPlayer != null)
            {
                _controller = onPlayer;
                return _controller;
            }
        }

        if (PlayerController.Instance != null)
        {
            DialogController onPlayer = PlayerController.Instance.GetComponent<DialogController>();
            if (onPlayer != null)
            {
                _controller = onPlayer;
                return _controller;
            }
        }

        // 3. Fallback search in scene (including inactive UI GameObjects)
        _controller = FindAnyObjectByType<DialogController>(FindObjectsInactive.Include);
        if (_controller != null) return _controller;

        // 4. Fallback create if missing
        _controller = DialogController.GetOrCreateInstance();
        return _controller;
    }

    #region ISaveable Implementation
    public void SaveData(GameSaveData data)
    {
        if (data == null) return;

        if (_hasPlayed)
        {
            if (data.readDialogTriggerIds == null)
            {
                data.readDialogTriggerIds = new System.Collections.Generic.List<string>();
            }

            if (!data.readDialogTriggerIds.Contains(UniqueId))
            {
                data.readDialogTriggerIds.Add(UniqueId);
            }
            if (!string.IsNullOrEmpty(_dialogID) && _dialogID != "temp" && !data.readDialogTriggerIds.Contains(_dialogID))
            {
                data.readDialogTriggerIds.Add(_dialogID);
            }
        }
    }

    public void LoadData(GameSaveData data)
    {
        if (data == null || data.readDialogTriggerIds == null) return;

        if (data.readDialogTriggerIds.Contains(UniqueId) ||
            (!string.IsNullOrEmpty(_dialogID) && _dialogID != "temp" && data.readDialogTriggerIds.Contains(_dialogID)))
        {
            _hasPlayed = true;
            _hasCompletedConversation = true;
        }
    }
    #endregion
}

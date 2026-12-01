using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;

/* =========================================================================================================
 * SAMI NOTE PUZZLE (FILL-IN-THE-BLANKS WITH SAMI HOVER TRANSCRIPTION)
 * =========================================================================================================
 * Concrete puzzle inheriting from Puzzle (IInteractable, ISaveable).
 *
 * FLOW:
 * 1. On first interaction, triggers the localized introductory dialogue (_introDialogTrigger).
 * 2. When the intro dialogue finishes, activates the puzzle's CinemachineCamera and waits for the camera
 *    blend to finish.
 * 3. Once the camera arrives, hides the 3D physical Note on the desk and activates the aligned 2D Note UI.
 * 4. The note contains a poem/prayer with blank spaces (SamiNoteBlankSlot).
 * 5. Clicking a blank space opens a floating banner (not a dropdown) displaying 3 words written in Sámi.
 *    Hovering the mouse over any of the 3 Sámi words transcribes it into the active GameLoc language;
 *    moving the mouse away returns it to Sámi.
 * 6. Selecting the correct Sámi word writes it into the blank space. Once all blanks are filled, waits
 *    briefly (_completionDelay), plays a DOTween exit animation, restores the 3D note prop, exits the
 *    puzzle camera, and triggers the completion dialogue (_completionDialogTrigger) restoring movement.
 * =========================================================================================================
 */
/// <summary>
/// Controller for the Sámi Note fill-in-the-blanks puzzle, inheriting from <see cref="Puzzle"/>.
/// </summary>
public class SamiNotePuzzle : Puzzle
{
    [Header("Camera & 3D World Objects")]
    [Tooltip("Dedicated CinemachineCamera framing the note on the desk.")]
    [SerializeField] private CinemachineCamera _camera;

    [Tooltip("3D physical objects (e.g., 3D Note on the desk) deactivated when the UI appears after the camera transition, and re-enabled on exit.")]
    [SerializeField] private GameObject[] _worldObjectsToHide;

    [Header("Puzzle UI & Note Containers")]
    [Tooltip("Root GameObject of the Sámi Note Puzzle UI.")]
    [SerializeField] private GameObject _puzzleUI;

    [Tooltip("CanvasGroup on the Puzzle UI used for DOTween entry and exit animations.")]
    [SerializeField] private CanvasGroup _uiCanvasGroup;

    [Tooltip("RectTransform of the main note paper panel.")]
    [SerializeField] private RectTransform _notePaperRect;

    [Header("Floating 3-Options Banner (Non-Dropdown)")]
    [Tooltip("RectTransform of the floating banner that appears above a clicked blank space.")]
    [SerializeField] private RectTransform _optionsBannerRect;

    [Tooltip("CanvasGroup on the floating options banner.")]
    [SerializeField] private CanvasGroup _optionsBannerCanvasGroup;

    [Tooltip("The 3 option buttons inside the floating banner.")]
    [SerializeField] private List<SamiNoteOptionButton> _optionButtons = new List<SamiNoteOptionButton>();

    [Tooltip("Vertical offset in canvas pixels above the clicked blank slot where the floating options banner appears.")]
    [SerializeField] private float _bannerVerticalOffset = 68f;

    [Header("Blank Slots")]
    [Tooltip("All blank slots in the note. If left empty, auto-collects from the Puzzle UI.")]
    [SerializeField] private List<SamiNoteBlankSlot> _blankSlots = new List<SamiNoteBlankSlot>();

    [Header("UI Feedback & Localization")]
    [Tooltip("Text displaying current progress (e.g., 'Blanks Filled: 1 / 6').")]
    [SerializeField] private TMP_Text _progressText;

    [Tooltip("Text displaying contextual instructions.")]
    [SerializeField] private TMP_Text _statusHintText;

    [Tooltip("LocalizedString for progress counter (supports arguments {0} and {1}).")]
    [SerializeField] private LocalizedString _localizedProgressFormat = new LocalizedString("UI", "saminote.ui.progress");

    [Tooltip("LocalizedString for default instruction hint.")]
    [SerializeField] private LocalizedString _localizedHintDefault = new LocalizedString("UI", "saminote.ui.hint");

    [Tooltip("LocalizedString shown when the floating Sámi options bar is open.")]
    [SerializeField] private LocalizedString _localizedHintHoverOptions = new LocalizedString("UI", "saminote.ui.hint_hover");

    [Header("Animation & Timing")]
    [Tooltip("Duration of the DOTween UI fade-in animation after the camera finishes blending.")]
    [SerializeField] private float _enterAnimationDuration = 0.35f;

    [Tooltip("Seconds to wait after filling the final blank before starting the exit animation and dialogue.")]
    [SerializeField] private float _completionDelay = 1.0f;

    [Tooltip("Duration of the DOTween UI exit animation when completing the puzzle.")]
    [SerializeField] private float _exitAnimationDuration = 0.45f;

    [Header("Dialogue Triggers")]
    [Tooltip("DialogTrigger played when the player first interacts with the puzzle.")]
    [SerializeField] private DialogTrigger _introDialogTrigger;

    [Tooltip("If true, the intro dialogue only plays on the first interaction.")]
    [SerializeField] private bool _playIntroOnlyOnce = true;

    [Tooltip("DialogTrigger played after completing the puzzle and exiting the camera view.")]
    [SerializeField] private DialogTrigger _completionDialogTrigger;

    [Header("Audio (Optional)")]
    [SerializeField] private AudioSource _audioSource;
    [SerializeField] private AudioClip _openOptionsSound;
    [SerializeField] private AudioClip _correctWordSound;
    [SerializeField] private AudioClip _wrongWordSound;

    // Runtime state
    private SamiNoteBlankSlot _activeBlankSlot;
    private CinemachineBrain _cinemachineBrain;
    private Coroutine _activeRoutine;

    private bool _isWaitingForIntroDialogue = false;
    private bool _isChangingCamera = false;
    private bool _isPuzzleUIActive = false;
    private bool _isCompleting = false;
    private bool _hasPlayedIntro = false;
    private int _solvedBlanksCount = 0;
    private readonly Dictionary<SamiNoteBlankSlot, List<SamiNoteOptionData>> _shuffledSlotOptions =
        new Dictionary<SamiNoteBlankSlot, List<SamiNoteOptionData>>();

    #region Public Properties
    public bool IsPuzzleUIActive => _isPuzzleUIActive;
    public int SolvedBlanksCount => _solvedBlanksCount;
    public int TotalBlanksCount => _blankSlots != null && _blankSlots.Count > 0 ? _blankSlots.Count : 6;

    public override string PromptMessage => IsSolved ? "Note Completed" : "Examine Torn Prayer Note";

    public override LocalizedString LocalizedPrompt
    {
        get
        {
            if (IsSolved)
            {
                return new LocalizedString("UI", "prompt.saminote_solved");
            }
            return new LocalizedString("UI", "prompt.saminote_interact");
        }
    }
    #endregion

    private void Awake()
    {
        AutoDiscoverReferences();
        EnsureInteractableSetup();

        if (_camera != null)
        {
            _camera.enabled = false;
        }

        if (_puzzleUI != null)
        {
            _puzzleUI.SetActive(false);
        }

        SetWorldObjectsVisible(true);
    }

    /// <summary>
    /// Ensures this puzzle station and its 3D tabletop props are on the Interactable layer,
    /// have a generous interaction BoxCollider above the desk surface, and exclude
    /// physical collision with the Player CharacterController.
    /// </summary>
    private void EnsureInteractableSetup()
    {
        int interactableLayer = LayerMask.NameToLayer("Interactable");
        if (interactableLayer < 0) interactableLayer = 3;

        gameObject.layer = interactableLayer;

        if (_worldObjectsToHide != null)
        {
            for (int i = 0; i < _worldObjectsToHide.Length; i++)
            {
                if (_worldObjectsToHide[i] == null) continue;
                _worldObjectsToHide[i].layer = interactableLayer;
                Collider[] childColliders = _worldObjectsToHide[i].GetComponentsInChildren<Collider>(true);
                for (int j = 0; j < childColliders.Length; j++)
                {
                    if (childColliders[j] != null)
                    {
                        childColliders[j].gameObject.layer = interactableLayer;
                    }
                }
            }
        }

        if (TryGetComponent<BoxCollider>(out BoxCollider box))
        {
            Vector3 size = box.size;
            Vector3 center = box.center;
            bool changed = false;

            if (size.x < 0.80f) { size.x = 0.80f; changed = true; }
            if (size.y < 0.65f) { size.y = 0.65f; changed = true; }
            if (size.z < 0.80f) { size.z = 0.80f; changed = true; }
            if (center.y < 0.25f) { center.y = 0.25f; changed = true; }

            if (changed)
            {
                box.size = size;
                box.center = center;
            }

            int playerLayer = LayerMask.NameToLayer("Player");
            int playerBit = playerLayer >= 0 ? (1 << playerLayer) : (1 << 6);
            box.excludeLayers |= playerBit;
        }

        // Disable unconfigured LocalizeStringEvent components on ProgressText / StatusHintText
        // so they do not overwrite formatted "{0} / {1}" progress strings on OnEnable().
        if (_progressText != null && _progressText.TryGetComponent<LocalizeStringEvent>(out var progLse))
        {
            progLse.enabled = false;
        }
        if (_statusHintText != null && _statusHintText.TryGetComponent<LocalizeStringEvent>(out var hintLse))
        {
            hintLse.enabled = false;
        }
    }

    private void Start()
    {
        SubscribeBlankSlotsAndOptions();
        HideOptionsBannerImmediate();
        UpdateProgressDisplay();
    }

    private void OnDestroy()
    {
        if (_isWaitingForIntroDialogue && _introDialogTrigger != null) { _introDialogTrigger.StopDialogue(); }
        UnsubscribeIntroDialogue();
        UnsubscribeCompletionDialogue();
        UnsubscribeBlankSlotsAndOptions();
    }

    public void AutoDiscoverReferences()
    {
        if (_camera == null)
        {
            _camera = GetComponentInChildren<CinemachineCamera>(true);
        }

        if (_puzzleUI == null)
        {
            Transform uiTrans = transform.Find("SamiNotePuzzleUI") ?? transform.Find("TabletopUI");
            if (uiTrans != null)
            {
                _puzzleUI = uiTrans.gameObject;
            }
        }

        if (_puzzleUI != null)
        {
            if (_uiCanvasGroup == null)
            {
                _uiCanvasGroup = _puzzleUI.GetComponent<CanvasGroup>();
                if (_uiCanvasGroup == null)
                {
                    _uiCanvasGroup = _puzzleUI.AddComponent<CanvasGroup>();
                }
            }

            if (_notePaperRect == null)
            {
                Transform paperTrans = _puzzleUI.transform.Find("NotePaperPanel");
                if (paperTrans != null)
                {
                    _notePaperRect = paperTrans as RectTransform;
                }
            }

            if (_optionsBannerRect == null)
            {
                Transform bannerTrans = (_notePaperRect != null ? _notePaperRect.Find("FloatingOptionsBanner") : null)
                                        ?? _puzzleUI.transform.Find("FloatingOptionsBanner");
                if (bannerTrans != null)
                {
                    _optionsBannerRect = bannerTrans as RectTransform;
                }
            }

            if (_optionsBannerRect != null && _optionsBannerCanvasGroup == null)
            {
                _optionsBannerCanvasGroup = _optionsBannerRect.GetComponent<CanvasGroup>();
                if (_optionsBannerCanvasGroup == null)
                {
                    _optionsBannerCanvasGroup = _optionsBannerRect.gameObject.AddComponent<CanvasGroup>();
                }
            }

            if ((_optionButtons == null || _optionButtons.Count == 0) && _optionsBannerRect != null)
            {
                _optionButtons = new List<SamiNoteOptionButton>(_optionsBannerRect.GetComponentsInChildren<SamiNoteOptionButton>(true));
            }

            if (_blankSlots == null || _blankSlots.Count == 0)
            {
                _blankSlots = new List<SamiNoteBlankSlot>(_puzzleUI.GetComponentsInChildren<SamiNoteBlankSlot>(true));
            }

            if (_progressText == null)
            {
                Transform progTrans = _puzzleUI.transform.Find("HUDHeader/ProgressText") ?? _puzzleUI.transform.Find("ProgressText");
                if (progTrans != null)
                {
                    _progressText = progTrans.GetComponent<TMP_Text>();
                }
            }

            if (_statusHintText == null)
            {
                Transform hintTrans = _puzzleUI.transform.Find("HUDHeader/StatusHintText") ?? _puzzleUI.transform.Find("StatusHintText");
                if (hintTrans != null)
                {
                    _statusHintText = hintTrans.GetComponent<TMP_Text>();
                }
            }
        }

        if (_worldObjectsToHide == null || _worldObjectsToHide.Length == 0)
        {
            Transform propsParent = transform.Find("WorldProps");
            if (propsParent != null && propsParent.childCount > 0)
            {
                List<GameObject> props = new List<GameObject>();
                for (int i = 0; i < propsParent.childCount; i++)
                {
                    props.Add(propsParent.GetChild(i).gameObject);
                }
                _worldObjectsToHide = props.ToArray();
            }
        }

        DialogTrigger[] triggers = GetComponentsInChildren<DialogTrigger>(true);
        if (triggers != null && triggers.Length > 0)
        {
            foreach (var t in triggers)
            {
                if (t == null) continue;
                string n = t.gameObject.name.ToLowerInvariant();
                if (_introDialogTrigger == null && (n.Contains("intro") || n.Contains("start")))
                {
                    _introDialogTrigger = t;
                }
                else if (_completionDialogTrigger == null && (n.Contains("complete") || n.Contains("end") || n.Contains("solved")))
                {
                    _completionDialogTrigger = t;
                }
            }

            if (_introDialogTrigger == null) _introDialogTrigger = triggers[0];
            if (_completionDialogTrigger == null && triggers.Length > 1) _completionDialogTrigger = triggers[1];
        }
    }

    #region Interaction & Lifecycle
    public override void OnInteract(PlayerController player)
    {
        if (IsSolved)
        {
            TriggerCompletionDialogue(player);
            return;
        }

        base.OnInteract(player);
    }

    protected override void Update()
    {
        if (_isWaitingForIntroDialogue || _isCompleting)
        {
            return;
        }

        if (DialogController.Instance != null && DialogController.Instance.IsTalking)
        {
            return;
        }

        // Allow exiting anytime with Escape
        if ((_isPuzzleUIActive || _isChangingCamera) && Time.frameCount != _interactionStartFrame && WasEscapePressedThisFrame())
        {
            ForceExitPuzzleNow();
            return;
        }

        if (_isChangingCamera)
        {
            return;
        }

        base.Update();
    }

    private static bool WasEscapePressedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            return true;
        }
#else
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            return true;
        }
#endif
        return InputManager.Instance != null && InputManager.Instance.ExitInteractTriggered;
    }

    protected override void StartPuzzle()
    {
        StopActiveRoutine();
        _isCompleting = false;
        _isPuzzleUIActive = false;

        if (_puzzleUI != null)
        {
            _puzzleUI.SetActive(false);
        }

        SetWorldObjectsVisible(true);

        bool shouldPlayIntro = _introDialogTrigger != null &&
                               _introDialogTrigger.HasDialogueData &&
                               (!_playIntroOnlyOnce || !_hasPlayedIntro);

        if (shouldPlayIntro)
        {
            _isWaitingForIntroDialogue = true;

            if (InputManager.Instance != null)
            {
                InputManager.Instance.DisableInteractInput();
            }

            if (_isWaitingForIntroDialogue && _introDialogTrigger != null) { _introDialogTrigger.StopDialogue(); }
        UnsubscribeIntroDialogue();
            _introDialogTrigger.OnDialogueFinished += HandleIntroDialogueFinished;
            _introDialogTrigger.StartDialogue(CurrentPlayer);
            if (DialogController.Instance == null || !DialogController.Instance.IsTalking)
            {
                HandleIntroDialogueFinished();
            }
        }
        else
        {
            _activeRoutine = StartCoroutine(EnterPuzzleRoutine());
        }
    }

    private void HandleIntroDialogueFinished()
    {
        if (_isWaitingForIntroDialogue && _introDialogTrigger != null) { _introDialogTrigger.StopDialogue(); }
        UnsubscribeIntroDialogue();
        _isWaitingForIntroDialogue = false;
        _hasPlayedIntro = true;

        if (CurrentPlayer == null && FreezePlayer)
        {
            RestorePlayerMovementAndInput();
            return;
        }

        StopActiveRoutine();
        _activeRoutine = StartCoroutine(EnterPuzzleRoutine());
    }

    private void UnsubscribeIntroDialogue()
    {
        if (_introDialogTrigger != null)
        {
            _introDialogTrigger.OnDialogueFinished -= HandleIntroDialogueFinished;
        }
    }

    private IEnumerator EnterPuzzleRoutine()
    {
        _isChangingCamera = true;

        if (CurrentPlayer != null)
        {
            CurrentPlayer.StopMovement();
            CurrentPlayer.IsExternalCameraRotationActive = false;
        }

        if (FreezePlayer && InputManager.Instance != null)
        {
            InputManager.Instance.DisablePlayerInput();
            InputManager.Instance.DisableInteractInput();
        }

        yield return null;

        if (_puzzleUI != null)
        {
            _puzzleUI.SetActive(false);
        }

        if (_camera != null)
        {
            _camera.enabled = true;
        }

        if (_cinemachineBrain == null)
        {
            _cinemachineBrain = FindAnyObjectByType<CinemachineBrain>();
        }

        if (_cinemachineBrain != null && _camera != null)
        {
            yield return new WaitForEndOfFrame();

            while (_cinemachineBrain.IsBlending)
            {
                yield return null;
            }
        }

        // Camera finished blending: hide 3D note prop and show aligned 2D UI
        SetWorldObjectsVisible(false);
        ShowPuzzleUI();

        if (FreezePlayer && InputManager.Instance != null)
        {
            InputManager.Instance.DisablePlayerInput();
            InputManager.Instance.EnableInteractInput();
        }

        _interactionStartFrame = Time.frameCount;
        _isChangingCamera = false;
        _activeRoutine = null;
    }

    private void ShowPuzzleUI()
    {
        if (_puzzleUI == null) return;

        SubscribeBlankSlotsAndOptions();
        HideOptionsBannerImmediate();

        _puzzleUI.SetActive(true);
        _isPuzzleUIActive = true;
        CursorHelper.UnlockCursor();

        Canvas.ForceUpdateCanvases();
        if (_notePaperRect != null)
        {
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(_notePaperRect);
        }

        UpdateProgressDisplay();
        UpdateHintDisplay(isBannerOpen: false);

        if (_uiCanvasGroup != null)
        {
            _uiCanvasGroup.DOKill();
            _uiCanvasGroup.alpha = 0f;
            _uiCanvasGroup.interactable = true;
            _uiCanvasGroup.blocksRaycasts = true;
            _uiCanvasGroup.DOFade(1f, _enterAnimationDuration).SetEase(Ease.OutQuad).SetUpdate(true);
        }

        if (_notePaperRect != null)
        {
            _notePaperRect.DOKill();
            _notePaperRect.localScale = Vector3.one * 0.94f;
            _notePaperRect.DOScale(Vector3.one, _enterAnimationDuration).SetEase(Ease.OutBack).SetUpdate(true);
        }
    }

    protected override void ExitPuzzle()
    {
        if (_isWaitingForIntroDialogue && _introDialogTrigger != null) { _introDialogTrigger.StopDialogue(); }
        UnsubscribeIntroDialogue();
        StopActiveRoutine();

        _isWaitingForIntroDialogue = false;
        _isChangingCamera = false;
        _isPuzzleUIActive = false;
        _isCompleting = false;

        if (_activeBlankSlot != null)
        {
            _activeBlankSlot.SetActiveSlot(false);
            _activeBlankSlot = null;
        }

        HideOptionsBannerImmediate();

        if (_uiCanvasGroup != null) _uiCanvasGroup.DOKill();
        if (_notePaperRect != null) _notePaperRect.DOKill();

        if (_puzzleUI != null)
        {
            _puzzleUI.SetActive(false);
        }

        SetWorldObjectsVisible(true);

        if (_camera != null)
        {
            _camera.enabled = false;
        }
    }
    #endregion

    #region Blank Slots & Floating Sámi Options Banner
    private void SubscribeBlankSlotsAndOptions()
    {
        UnsubscribeBlankSlotsAndOptions();

        if ((_blankSlots == null || _blankSlots.Count == 0) && _puzzleUI != null)
        {
            _blankSlots = new List<SamiNoteBlankSlot>(_puzzleUI.GetComponentsInChildren<SamiNoteBlankSlot>(true));
        }

        if (_blankSlots != null)
        {
            foreach (var slot in _blankSlots)
            {
                if (slot != null)
                {
                    slot.OnBlankSlotClicked += HandleBlankSlotClicked;
                }
            }
        }

        if ((_optionButtons == null || _optionButtons.Count == 0) && _optionsBannerRect != null)
        {
            _optionButtons = new List<SamiNoteOptionButton>(_optionsBannerRect.GetComponentsInChildren<SamiNoteOptionButton>(true));
        }

        if (_optionButtons != null)
        {
            foreach (var btn in _optionButtons)
            {
                if (btn != null)
                {
                    btn.OnOptionClicked += HandleOptionButtonClicked;
                }
            }
        }
    }

    private void UnsubscribeBlankSlotsAndOptions()
    {
        if (_blankSlots != null)
        {
            foreach (var slot in _blankSlots)
            {
                if (slot != null)
                {
                    slot.OnBlankSlotClicked -= HandleBlankSlotClicked;
                }
            }
        }

        if (_optionButtons != null)
        {
            foreach (var btn in _optionButtons)
            {
                if (btn != null)
                {
                    btn.OnOptionClicked -= HandleOptionButtonClicked;
                }
            }
        }
    }

    private void HandleBlankSlotClicked(SamiNoteBlankSlot clickedSlot)
    {
        if (_isCompleting || !_isPuzzleUIActive || clickedSlot == null || clickedSlot.IsSolved) return;

        // Clicking the same active slot toggles the floating options banner closed
        if (_activeBlankSlot == clickedSlot)
        {
            _activeBlankSlot.SetActiveSlot(false);
            _activeBlankSlot = null;
            CloseOptionsBannerAnimated();
            UpdateHintDisplay(isBannerOpen: false);
            return;
        }

        if (_activeBlankSlot != null)
        {
            _activeBlankSlot.SetActiveSlot(false);
        }

        _activeBlankSlot = clickedSlot;
        _activeBlankSlot.SetActiveSlot(true);

        PlaySound(_openOptionsSound);
        OpenOptionsBannerForSlot(_activeBlankSlot);
        UpdateHintDisplay(isBannerOpen: true);
    }

    private IReadOnlyList<SamiNoteOptionData> GetOrCreateShuffledOptions(SamiNoteBlankSlot slot)
    {
        if (slot == null || slot.Options == null) return null;

        if (_shuffledSlotOptions.TryGetValue(slot, out var cached) && cached != null && cached.Count == slot.Options.Count)
        {
            return cached;
        }

        var shuffled = new List<SamiNoteOptionData>(slot.Options);
        if (shuffled.Count > 1)
        {
            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
            }
        }

        _shuffledSlotOptions[slot] = shuffled;
        return shuffled;
    }

    private void OpenOptionsBannerForSlot(SamiNoteBlankSlot slot)
    {
        if (_optionsBannerRect == null || slot == null) return;

        IReadOnlyList<SamiNoteOptionData> slotOptions = GetOrCreateShuffledOptions(slot);
        for (int i = 0; i < _optionButtons.Count; i++)
        {
            SamiNoteOptionButton btn = _optionButtons[i];
            if (btn == null) continue;

            if (slotOptions != null && i < slotOptions.Count && slotOptions[i] != null)
            {
                btn.gameObject.SetActive(true);
                btn.Bind(slotOptions[i]);
            }
            else
            {
                btn.gameObject.SetActive(false);
            }
        }

        _optionsBannerRect.gameObject.SetActive(true);
        _optionsBannerRect.SetAsLastSibling();

        Canvas.ForceUpdateCanvases();
        if (_notePaperRect != null)
        {
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(_notePaperRect);
        }
        UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(_optionsBannerRect);

        PositionBannerAboveSlot(slot);

        _optionsBannerRect.DOKill();
        _optionsBannerRect.localScale = Vector3.one * 0.85f;
        _optionsBannerRect.localRotation = Quaternion.Euler(0f, 0f, -2.5f);
        _optionsBannerRect.DOScale(Vector3.one, 0.24f).SetEase(Ease.OutBack).SetUpdate(true);
        _optionsBannerRect.DOLocalRotate(new Vector3(0f, 0f, 1.2f), 0.24f).SetEase(Ease.OutQuad).SetUpdate(true);

        if (_optionsBannerCanvasGroup != null)
        {
            _optionsBannerCanvasGroup.DOKill();
            _optionsBannerCanvasGroup.alpha = 0f;
            _optionsBannerCanvasGroup.interactable = true;
            _optionsBannerCanvasGroup.blocksRaycasts = true;
            _optionsBannerCanvasGroup.DOFade(1f, 0.20f).SetEase(Ease.OutQuad).SetUpdate(true);
        }
    }

    private void PositionBannerAboveSlot(SamiNoteBlankSlot slot)
    {
        if (_optionsBannerRect == null || slot == null) return;

        RectTransform bannerParent = _optionsBannerRect.parent as RectTransform;
        if (bannerParent == null) return;

        Vector3 slotWorldCenter = slot.RectTransform.TransformPoint(slot.RectTransform.rect.center);
        Vector3 localPoint = bannerParent.InverseTransformPoint(slotWorldCenter);

        Vector2 targetPos = new Vector2(localPoint.x, localPoint.y + _bannerVerticalOffset);

        // Clamp within note bounds so the 3 options never clip off the edges
        float halfBannerW = _optionsBannerRect.sizeDelta.x * 0.5f;
        float halfParentW = bannerParent.rect.width * 0.5f;
        if (halfParentW > halfBannerW)
        {
            targetPos.x = Mathf.Clamp(targetPos.x, -halfParentW + halfBannerW + 16f, halfParentW - halfBannerW - 16f);
        }

        _optionsBannerRect.anchoredPosition = targetPos;
    }

    private void CloseOptionsBannerAnimated()
    {
        if (_optionsBannerRect == null || !_optionsBannerRect.gameObject.activeSelf) return;

        _optionsBannerRect.DOKill();
        _optionsBannerRect.DOScale(Vector3.one * 0.88f, 0.16f).SetEase(Ease.InQuad).SetUpdate(true);

        if (_optionsBannerCanvasGroup != null)
        {
            _optionsBannerCanvasGroup.DOKill();
            _optionsBannerCanvasGroup.interactable = false;
            _optionsBannerCanvasGroup.blocksRaycasts = false;
            _optionsBannerCanvasGroup
                .DOFade(0f, 0.16f)
                .SetEase(Ease.InQuad)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    if (_optionsBannerRect != null)
                    {
                        _optionsBannerRect.gameObject.SetActive(false);
                    }
                });
        }
        else
        {
            _optionsBannerRect.gameObject.SetActive(false);
        }
    }

    private void HideOptionsBannerImmediate()
    {
        if (_optionsBannerRect != null)
        {
            _optionsBannerRect.DOKill();
            _optionsBannerRect.gameObject.SetActive(false);
        }

        if (_optionsBannerCanvasGroup != null)
        {
            _optionsBannerCanvasGroup.DOKill();
            _optionsBannerCanvasGroup.alpha = 0f;
            _optionsBannerCanvasGroup.interactable = false;
            _optionsBannerCanvasGroup.blocksRaycasts = false;
        }
    }

    private void HandleOptionButtonClicked(SamiNoteOptionButton clickedOption)
    {
        if (_isCompleting || !_isPuzzleUIActive || _activeBlankSlot == null || clickedOption == null) return;

        if (clickedOption.IsCorrect)
        {
            SamiNoteBlankSlot solvedSlot = _activeBlankSlot;
            _activeBlankSlot = null;

            solvedSlot.MarkSolved(clickedOption.OptionData, animate: true);
            PlaySound(_correctWordSound);
            CloseOptionsBannerAnimated();

            RecountSolvedBlanks();
            UpdateProgressDisplay();
            UpdateHintDisplay(isBannerOpen: false);

            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.RegisterPuzzleSolved(PuzzleId, _solvedBlanksCount, TotalBlanksCount);
            }

            if (_solvedBlanksCount >= TotalBlanksCount)
            {
                StopActiveRoutine();
                _activeRoutine = StartCoroutine(CompleteSequenceRoutine());
            }
        }
        else
        {
            clickedOption.PlayWrongFeedback();
            PlaySound(_wrongWordSound);
        }
    }

    private void RecountSolvedBlanks()
    {
        int count = 0;
        if (_blankSlots != null)
        {
            foreach (var slot in _blankSlots)
            {
                if (slot != null && slot.IsSolved) count++;
            }
        }
        _solvedBlanksCount = count;
    }
    #endregion

    #region Completion & Exit Sequence
    private IEnumerator CompleteSequenceRoutine()
    {
        _isCompleting = true;

        if (_uiCanvasGroup != null)
        {
            _uiCanvasGroup.interactable = false;
        }

        if (_completionDelay > 0f)
        {
            yield return new WaitForSeconds(_completionDelay);
        }

        if (_uiCanvasGroup != null && _exitAnimationDuration > 0f)
        {
            _uiCanvasGroup.DOKill();
            _uiCanvasGroup.DOFade(0f, _exitAnimationDuration).SetEase(Ease.InQuad).SetUpdate(true);

            if (_notePaperRect != null)
            {
                _notePaperRect.DOKill();
                _notePaperRect.DOScale(Vector3.one * 0.92f, _exitAnimationDuration).SetEase(Ease.InBack).SetUpdate(true);
            }

            yield return new WaitForSeconds(_exitAnimationDuration);
        }

        _isCompleting = false;
        _activeRoutine = null;

        PlayerController interactingPlayer = CurrentPlayer;
        ForceExitPuzzleNow();

        TriggerCompletionDialogue(interactingPlayer);
        CompletePuzzle();
    }

    private void ForceExitPuzzleNow()
    {
        _isPuzzleUIActive = false;
        _isChangingCamera = false;

        if (_puzzleUI != null)
        {
            _puzzleUI.SetActive(false);
        }

        SetWorldObjectsVisible(true);

        if (_camera != null)
        {
            _camera.enabled = false;
        }

        if (CurrentPlayer != null && CurrentPlayer.IsInteracting)
        {
            ExitInteraction();
        }
        else
        {
            OnExitInteract();
            RestorePlayerMovementAndInput();
        }
    }

    public override void CompletePuzzle()
    {
        base.CompletePuzzle();
        _solvedBlanksCount = TotalBlanksCount;
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.RegisterPuzzleSolved(PuzzleId, _solvedBlanksCount, TotalBlanksCount);
        }
    }

    private void TriggerCompletionDialogue(PlayerController player = null)
    {
        if (_completionDialogTrigger != null && _completionDialogTrigger.HasDialogueData)
        {
            UnsubscribeCompletionDialogue();
            _completionDialogTrigger.OnDialogueFinished += HandleCompletionDialogueFinished;
            _completionDialogTrigger.StartDialogue(player != null ? player : CurrentPlayer);
        }
        else
        {
            RestorePlayerMovementAndInput();
        }
    }

    private void HandleCompletionDialogueFinished()
    {
        UnsubscribeCompletionDialogue();
        RestorePlayerMovementAndInput();
    }

    private void UnsubscribeCompletionDialogue()
    {
        if (_completionDialogTrigger != null)
        {
            _completionDialogTrigger.OnDialogueFinished -= HandleCompletionDialogueFinished;
        }
    }

    private void RestorePlayerMovementAndInput()
    {
        if (PlayerController.Instance != null)
        {
            if (PlayerController.Instance.IsInteracting)
            {
                PlayerController.Instance.ForceExitInteraction();
            }
            PlayerController.Instance.IsExternalCameraRotationActive = false;
        }

        if (InputManager.Instance != null)
        {
            InputManager.Instance.DisableInteractInput();
            InputManager.Instance.EnablePlayerInput();
        }

        CursorHelper.LockCursor(fromUserGesture: true);
    }
    #endregion

    #region Visuals, HUD & Audio Helpers
    private void SetWorldObjectsVisible(bool visible)
    {
        if (_worldObjectsToHide == null) return;
        for (int i = 0; i < _worldObjectsToHide.Length; i++)
        {
            if (_worldObjectsToHide[i] != null && _worldObjectsToHide[i].activeSelf != visible)
            {
                _worldObjectsToHide[i].SetActive(visible);
            }
        }
    }

    private void UpdateProgressDisplay()
    {
        if (_progressText == null) return;

        int total = TotalBlanksCount;
        string fallback = $"Words Restored: {_solvedBlanksCount} / {total}";

        if (_localizedProgressFormat != null && !_localizedProgressFormat.IsEmpty)
        {
            _localizedProgressFormat.Arguments = new object[] { _solvedBlanksCount, total };
            var op = _localizedProgressFormat.GetLocalizedStringAsync();
            if (op.IsDone && !string.IsNullOrEmpty(op.Result))
            {
                _progressText.text = op.Result;
            }
            else
            {
                _progressText.text = fallback;
                op.Completed += handle =>
                {
                    if (_progressText != null && !string.IsNullOrEmpty(handle.Result))
                    {
                        _progressText.text = handle.Result;
                    }
                };
            }
        }
        else
        {
            _progressText.text = fallback;
        }
    }

    private void UpdateHintDisplay(bool isBannerOpen)
    {
        if (_statusHintText == null) return;

        LocalizedString targetLoc = isBannerOpen ? _localizedHintHoverOptions : _localizedHintDefault;
        string fallback = isBannerOpen
            ? "Hover over each Sámi word to transcribe its meaning, then click the word that fits the verse."
            : "Click on a blank line in the note to reveal the Sámi word choices.";

        if (targetLoc != null && !targetLoc.IsEmpty)
        {
            var op = targetLoc.GetLocalizedStringAsync();
            if (op.IsDone && !string.IsNullOrEmpty(op.Result))
            {
                _statusHintText.text = op.Result;
            }
            else
            {
                _statusHintText.text = fallback;
                op.Completed += handle =>
                {
                    if (_statusHintText != null && !string.IsNullOrEmpty(handle.Result))
                    {
                        _statusHintText.text = handle.Result;
                    }
                };
            }
        }
        else
        {
            _statusHintText.text = fallback;
        }
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip != null && _audioSource != null)
        {
            _audioSource.PlayOneShot(clip);
        }
    }

    private void StopActiveRoutine()
    {
        if (_activeRoutine != null)
        {
            StopCoroutine(_activeRoutine);
            _activeRoutine = null;
        }
    }
    #endregion

    #region Save System Hooks
    protected override void OnSavePuzzleData(PuzzleSaveData data)
    {
        data.collectedPieces = _solvedBlanksCount;
        data.totalPieces = TotalBlanksCount;
    }

    protected override void OnLoadPuzzleData(PuzzleSaveData data)
    {
        _solvedBlanksCount = data != null ? data.collectedPieces : 0;
        if (!IsSolved)
        {
            _solvedBlanksCount = 0;
            _shuffledSlotOptions.Clear();
            if (_blankSlots != null)
            {
                foreach (var slot in _blankSlots) if (slot != null) slot.ResetSlot();
            }
        }
        UpdateProgressDisplay();
    }

    protected override void OnPuzzleLoadedAsSolved()
    {
        _solvedBlanksCount = TotalBlanksCount;
        if (_blankSlots != null)
        {
            foreach (var slot in _blankSlots)
            {
                if (slot != null) slot.MarkSolved(null, animate: false);
            }
        }
        UpdateProgressDisplay();
    }
    #endregion
}

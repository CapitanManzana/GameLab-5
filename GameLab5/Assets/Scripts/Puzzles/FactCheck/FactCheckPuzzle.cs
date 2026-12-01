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
 * FACT-CHECK PUZZLE (NEWSPAPER VS. TEACHER'S LETTER CORRELATION MINIGAME)
 * =========================================================================================================
 * Concrete puzzle inheriting from Puzzle (IInteractable, ISaveable).
 *
 * FLOW:
 * 1. On first interaction, triggers the localized introductory dialogue (_introDialogTrigger).
 * 2. When the intro dialogue finishes, activates the puzzle's CinemachineCamera and waits for the camera
 *    blend to finish.
 * 3. Once the camera arrives, hides the 3D physical Newspaper & Letter props on the desk and activates
 *    the aligned 2D Puzzle UI.
 * 4. The UI displays two interactive documents: the Newspaper and the Teacher's Letter.
 *    Clicking either document swaps focus using DOTween (focused document scales up and moves in front).
 * 5. Players correlate false claims in the Teacher's Letter with factual evidence in the Newspaper
 *    (Papers, Please style). Correct matches stay marked as corrected; wrong matches shake and reset.
 * 6. Once the configured number of false claims are debunked, waits briefly (_completionDelay), plays a
 *    DOTween exit animation, restores 3D world props, exits the puzzle camera, and triggers the
 *    completion dialogue (_completionDialogTrigger).
 * =========================================================================================================
 */
/// <summary>
/// Controller for the Newspaper vs. Teacher's Letter correlation puzzle, inheriting from <see cref="Puzzle"/>.
/// </summary>
public class FactCheckPuzzle : Puzzle
{
    [Header("False Claims Configuration")]
    [Tooltip("Number of false claims in the letter that must be debunked to complete the puzzle. Set to 0 to automatically require all phrases marked as IsFalseClaim.")]
    [Min(0)]
    [SerializeField] private int _falseClaimsToFind = 3;

    [Header("Camera & 3D World Objects")]
    [Tooltip("Dedicated CinemachineCamera framing the desk with the newspaper and letter.")]
    [SerializeField] private CinemachineCamera _camera;

    [Tooltip("3D physical objects (e.g., 3D Newspaper and 3D Letter on the desk) that are deactivated when the UI appears after the camera transition, and re-enabled on exit.")]
    [SerializeField] private GameObject[] _worldObjectsToHide;

    [Header("Puzzle UI & Documents")]
    [Tooltip("Root GameObject of the Fact-Check Puzzle UI.")]
    [SerializeField] private GameObject _puzzleUI;

    [Tooltip("CanvasGroup on the Puzzle UI used for DOTween entry and exit animations.")]
    [SerializeField] private CanvasGroup _uiCanvasGroup;

    [Tooltip("RectTransform of the main container holding both documents for scale/fade exit animations.")]
    [SerializeField] private RectTransform _documentsContainer;

    [Tooltip("Document view controller for the Newspaper.")]
    [SerializeField] private FactCheckDocumentView _newspaperDocument;

    [Tooltip("Document view controller for the Teacher's Letter.")]
    [SerializeField] private FactCheckDocumentView _letterDocument;

    [Tooltip("If true, the Newspaper starts focused when entering the puzzle; otherwise the Letter starts focused.")]
    [SerializeField] private bool _startWithNewspaperFocused = true;

    [Header("UI Feedback & Localization")]
    [Tooltip("Text displaying current progress (e.g., 'Lies debunked: 1 / 3').")]
    [SerializeField] private TMP_Text _progressText;

    [Tooltip("Text displaying contextual instructions or selection status.")]
    [SerializeField] private TMP_Text _statusHintText;

    [Tooltip("LocalizedString for progress counter (supports smart/formatted arguments {0} and {1}).")]
    [SerializeField] private LocalizedString _localizedProgressFormat = new LocalizedString("UI", "factcheck.ui.progress");

    [Tooltip("LocalizedString for default instruction hint.")]
    [SerializeField] private LocalizedString _localizedHintDefault = new LocalizedString("UI", "factcheck.ui.hint");

    [Tooltip("LocalizedString shown when a claim is selected and waiting for evidence.")]
    [SerializeField] private LocalizedString _localizedHintSelectEvidence = new LocalizedString("UI", "factcheck.ui.hint_select_evidence");

    [Header("Animation & Timing")]
    [Tooltip("Duration of the DOTween UI fade-in animation after the camera finishes blending.")]
    [SerializeField] private float _enterAnimationDuration = 0.35f;

    [Tooltip("Seconds to wait after debunking the final false claim before starting the exit animation and dialogue.")]
    [SerializeField] private float _completionDelay = 1.0f;

    [Tooltip("Duration of the DOTween UI exit animation when completing the puzzle.")]
    [SerializeField] private float _exitAnimationDuration = 0.45f;

    [Header("Dialogue Triggers")]
    [Tooltip("DialogTrigger played when the player first interacts with the puzzle to explain the rules.")]
    [SerializeField] private DialogTrigger _introDialogTrigger;

    [Tooltip("If true, the intro dialogue only plays on the first interaction; subsequent retries go straight to the camera transition.")]
    [SerializeField] private bool _playIntroOnlyOnce = true;

    [Tooltip("DialogTrigger played after completing the puzzle and exiting the camera view.")]
    [SerializeField] private DialogTrigger _completionDialogTrigger;

    [Header("Audio (Optional)")]
    [SerializeField] private AudioSource _audioSource;
    [SerializeField] private AudioClip _paperFocusSound;
    [SerializeField] private AudioClip _selectPhraseSound;
    [SerializeField] private AudioClip _correctMatchSound;
    [SerializeField] private AudioClip _wrongMatchSound;

    // Runtime state
    private readonly List<FactCheckPhraseButton> _letterPhrases = new List<FactCheckPhraseButton>();
    private readonly List<FactCheckPhraseButton> _newspaperPhrases = new List<FactCheckPhraseButton>();

    private FactCheckPhraseButton _selectedLetterPhrase;
    private FactCheckPhraseButton _selectedNewspaperPhrase;

    private CinemachineBrain _cinemachineBrain;
    private Coroutine _activeRoutine;

    private bool _isWaitingForIntroDialogue = false;
    private bool _isChangingCamera = false;
    private bool _isPuzzleUIActive = false;
    private bool _isCompleting = false;
    private bool _hasPlayedIntro = false;
    private bool _hasShuffledNewspaperPhrases = false;
    private int _correctedCount = 0;

    private LocalizeStringEvent _hintLocalizeEvent;

    #region Public Properties
    public bool IsPuzzleUIActive => _isPuzzleUIActive;
    public int CorrectedCount => _correctedCount;

    /// <summary>
    /// Total number of false claims required to complete the puzzle.
    /// </summary>
    public int RequiredFalseClaimsCount
    {
        get
        {
            int availableFalseClaims = CountAvailableFalseClaims();
            if (_falseClaimsToFind <= 0)
            {
                return Mathf.Max(1, availableFalseClaims);
            }
            return availableFalseClaims > 0 ? Mathf.Min(_falseClaimsToFind, availableFalseClaims) : _falseClaimsToFind;
        }
    }

    public override string PromptMessage => IsSolved ? "Documents Checked" : "Examine Newspaper & Letter";

    public override LocalizedString LocalizedPrompt
    {
        get
        {
            if (IsSolved)
            {
                return new LocalizedString("UI", "prompt.factcheck_solved");
            }
            return new LocalizedString("UI", "prompt.factcheck_interact");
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
    /// have a generous interaction BoxCollider above the desk/podium surface, and exclude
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

            if (size.x < 0.85f) { size.x = 0.85f; changed = true; }
            if (size.y < 0.65f) { size.y = 0.65f; changed = true; }
            if (size.z < 0.85f) { size.z = 0.85f; changed = true; }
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
        CollectAndSubscribePhrases();
        SubscribeDocuments();
        UpdateProgressDisplay();
    }

    private void OnDestroy()
    {
        if (_isWaitingForIntroDialogue && _introDialogTrigger != null) { _introDialogTrigger.StopDialogue(); }
        UnsubscribeIntroDialogue();
        UnsubscribeCompletionDialogue();
        UnsubscribePhrases();
        UnsubscribeDocuments();
    }

    /// <summary>
    /// Automatically finds child references if not manually assigned in the Inspector.
    /// </summary>
    public void AutoDiscoverReferences()
    {
        if (_camera == null)
        {
            _camera = GetComponentInChildren<CinemachineCamera>(true);
        }

        if (_puzzleUI == null)
        {
            Transform uiTrans = transform.Find("FactCheckPuzzleUI") ?? transform.Find("TabletopUI");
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

            if (_documentsContainer == null)
            {
                Transform containerTrans = _puzzleUI.transform.Find("DocumentsContainer");
                if (containerTrans != null)
                {
                    _documentsContainer = containerTrans as RectTransform;
                }
            }

            if (_newspaperDocument == null)
            {
                Transform newsTrans = _documentsContainer != null
                    ? _documentsContainer.Find("NewspaperDocument")
                    : _puzzleUI.transform.Find("NewspaperDocument");
                if (newsTrans != null)
                {
                    _newspaperDocument = newsTrans.GetComponent<FactCheckDocumentView>();
                }
            }

            if (_letterDocument == null)
            {
                Transform letterTrans = _documentsContainer != null
                    ? _documentsContainer.Find("LetterDocument")
                    : _puzzleUI.transform.Find("LetterDocument");
                if (letterTrans != null)
                {
                    _letterDocument = letterTrans.GetComponent<FactCheckDocumentView>();
                }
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
        // Do not allow exiting while intro dialogue is playing or completion sequence is running
        if (_isWaitingForIntroDialogue || _isCompleting)
        {
            return;
        }

        if (DialogController.Instance != null && DialogController.Instance.IsTalking)
        {
            return;
        }

        // Allow exiting the puzzle anytime with Escape (even during camera transition or if CurrentPlayer is null)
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

        // Ensure 3D props remain visible during the intro dialogue and camera movement
        SetWorldObjectsVisible(true);

        bool shouldPlayIntro = _introDialogTrigger != null &&
                               _introDialogTrigger.HasDialogueData &&
                               (!_playIntroOnlyOnce || !_hasPlayedIntro);

        if (shouldPlayIntro)
        {
            _isWaitingForIntroDialogue = true;

            // Temporarily disable Interact map so pressing 'E' to advance dialogue does not trigger ExitInteract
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

        // If player somehow left interaction, abort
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

        // Wait one frame after dialogue closes so the final 'E' press is not consumed as an exit input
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
            // Wait until end of frame so CinemachineBrain registers the camera activation blend
            yield return new WaitForEndOfFrame();

            while (_cinemachineBrain.IsBlending)
            {
                yield return null;
            }
        }

        // Camera transition finished: hide 3D objects and show the aligned UI in their place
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

        CollectAndSubscribePhrases();
        ShuffleNewspaperPhrasesIfNeeded();
        SubscribeDocuments();

        _puzzleUI.SetActive(true);
        _isPuzzleUIActive = true;
        CursorHelper.UnlockCursor();

        Canvas.ForceUpdateCanvases();
        RebuildDocumentLayouts();

        // Set initial document focus (Newspaper in front & large by default, or Letter if configured)
        FactCheckDocumentView initialFocus = _startWithNewspaperFocused ? _newspaperDocument : _letterDocument;
        SetFocusedDocument(initialFocus, instant: true);

        UpdateProgressDisplay();
        UpdateHintDisplay(hasSelectedClaim: _selectedLetterPhrase != null);

        if (_uiCanvasGroup != null)
        {
            _uiCanvasGroup.DOKill();
            _uiCanvasGroup.alpha = 0f;
            _uiCanvasGroup.interactable = true;
            _uiCanvasGroup.blocksRaycasts = true;
            _uiCanvasGroup.DOFade(1f, _enterAnimationDuration).SetEase(Ease.OutQuad).SetUpdate(true);
        }

        if (_documentsContainer != null)
        {
            _documentsContainer.DOKill();
            _documentsContainer.localScale = Vector3.one * 0.94f;
            _documentsContainer.DOScale(Vector3.one, _enterAnimationDuration).SetEase(Ease.OutBack).SetUpdate(true);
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

        ClearSelections();

        if (_uiCanvasGroup != null) _uiCanvasGroup.DOKill();
        if (_documentsContainer != null) _documentsContainer.DOKill();

        if (_puzzleUI != null)
        {
            _puzzleUI.SetActive(false);
        }

        // Reactivate the real 3D objects on the desk before blending back to player camera
        SetWorldObjectsVisible(true);

        if (_camera != null)
        {
            _camera.enabled = false;
        }
    }
    #endregion

    #region Document Focus (DOTween)
    private void SubscribeDocuments()
    {
        if (_newspaperDocument != null)
        {
            _newspaperDocument.OnFocusRequested -= HandleDocumentFocusRequested;
            _newspaperDocument.OnFocusRequested += HandleDocumentFocusRequested;
        }

        if (_letterDocument != null)
        {
            _letterDocument.OnFocusRequested -= HandleDocumentFocusRequested;
            _letterDocument.OnFocusRequested += HandleDocumentFocusRequested;
        }
    }

    private void UnsubscribeDocuments()
    {
        if (_newspaperDocument != null)
        {
            _newspaperDocument.OnFocusRequested -= HandleDocumentFocusRequested;
        }

        if (_letterDocument != null)
        {
            _letterDocument.OnFocusRequested -= HandleDocumentFocusRequested;
        }
    }

    private void HandleDocumentFocusRequested(FactCheckDocumentView requestedDoc)
    {
        if (_isCompleting || !_isPuzzleUIActive || requestedDoc == null) return;
        SetFocusedDocument(requestedDoc, instant: false);
    }

    /// <summary>
    /// Focuses the specified document (scaling it up and bringing it in front) and unfocuses the other using DOTween.
    /// </summary>
    public void SetFocusedDocument(FactCheckDocumentView targetDoc, bool instant = false)
    {
        if (_newspaperDocument == null || _letterDocument == null) return;

        bool focusNewspaper = (targetDoc == _newspaperDocument);
        bool changed = (_newspaperDocument.IsFocused != focusNewspaper) || (_letterDocument.IsFocused == focusNewspaper);

        if (focusNewspaper)
        {
            _letterDocument.SetFocusState(false, instant);
            _newspaperDocument.SetFocusState(true, instant);
        }
        else
        {
            _newspaperDocument.SetFocusState(false, instant);
            _letterDocument.SetFocusState(true, instant);
        }

        if (changed && !instant)
        {
            PlaySound(_paperFocusSound);
        }
    }
    #endregion

    #region Correlation Mechanic (Papers, Please Style)
    public void CollectAndSubscribePhrases()
    {
        UnsubscribePhrases();
        _letterPhrases.Clear();
        _newspaperPhrases.Clear();

        if (_puzzleUI == null) return;

        FactCheckPhraseButton[] allPhrases = _puzzleUI.GetComponentsInChildren<FactCheckPhraseButton>(true);
        if (allPhrases == null) return;

        foreach (var phrase in allPhrases)
        {
            if (phrase == null) continue;
            phrase.OnPhraseClicked += HandlePhraseClicked;

            if (phrase.Role == FactCheckPhraseRole.LetterClaim)
            {
                _letterPhrases.Add(phrase);
            }
            else
            {
                _newspaperPhrases.Add(phrase);
            }
        }
    }

    private void UnsubscribePhrases()
    {
        foreach (var p in _letterPhrases)
        {
            if (p != null) p.OnPhraseClicked -= HandlePhraseClicked;
        }
        foreach (var p in _newspaperPhrases)
        {
            if (p != null) p.OnPhraseClicked -= HandlePhraseClicked;
        }
    }

    private int CountAvailableFalseClaims()
    {
        if (_letterPhrases.Count == 0 && _puzzleUI != null)
        {
            FactCheckPhraseButton[] all = _puzzleUI.GetComponentsInChildren<FactCheckPhraseButton>(true);
            int count = 0;
            if (all != null)
            {
                foreach (var p in all)
                {
                    if (p != null && p.Role == FactCheckPhraseRole.LetterClaim && p.IsFalseClaim)
                    {
                        count++;
                    }
                }
            }
            return count;
        }

        int total = 0;
        foreach (var p in _letterPhrases)
        {
            if (p != null && p.IsFalseClaim) total++;
        }
        return total;
    }

    private void HandlePhraseClicked(FactCheckPhraseButton clickedPhrase)
    {
        if (_isCompleting || !_isPuzzleUIActive || clickedPhrase == null || clickedPhrase.IsCorrected) return;

        // If the player clicked a phrase on an unfocused document, bring that document into focus first!
        if (clickedPhrase.Role == FactCheckPhraseRole.LetterClaim && _letterDocument != null && !_letterDocument.IsFocused)
        {
            SetFocusedDocument(_letterDocument, instant: false);
        }
        else if (clickedPhrase.Role == FactCheckPhraseRole.NewspaperEvidence && _newspaperDocument != null && !_newspaperDocument.IsFocused)
        {
            SetFocusedDocument(_newspaperDocument, instant: false);
        }

        if (clickedPhrase.Role == FactCheckPhraseRole.LetterClaim)
        {
            HandleLetterPhraseClicked(clickedPhrase);
        }
        else
        {
            HandleNewspaperPhraseClicked(clickedPhrase);
        }
    }

    private void HandleLetterPhraseClicked(FactCheckPhraseButton letterPhrase)
    {
        // Toggle off if clicking the already selected letter phrase
        if (_selectedLetterPhrase == letterPhrase)
        {
            _selectedLetterPhrase.SetSelected(false);
            _selectedLetterPhrase = null;
            UpdateHintDisplay(hasSelectedClaim: false);
            return;
        }

        // Switch selection to the newly clicked letter phrase
        if (_selectedLetterPhrase != null)
        {
            _selectedLetterPhrase.SetSelected(false);
        }

        _selectedLetterPhrase = letterPhrase;
        _selectedLetterPhrase.SetSelected(true);
        PlaySound(_selectPhraseSound);

        // If a newspaper evidence phrase was already selected first, evaluate correlation immediately
        if (_selectedNewspaperPhrase != null)
        {
            EvaluateCorrelation(_selectedLetterPhrase, _selectedNewspaperPhrase);
        }
        else
        {
            UpdateHintDisplay(hasSelectedClaim: true);
        }
    }

    private void HandleNewspaperPhraseClicked(FactCheckPhraseButton newspaperPhrase)
    {
        // Primary flow: player already selected a phrase in the Letter and now clicks the Newspaper to debunk it
        if (_selectedLetterPhrase != null)
        {
            EvaluateCorrelation(_selectedLetterPhrase, newspaperPhrase);
            return;
        }

        // Secondary flow: allow selecting Newspaper evidence first, or toggling it off
        if (_selectedNewspaperPhrase == newspaperPhrase)
        {
            _selectedNewspaperPhrase.SetSelected(false);
            _selectedNewspaperPhrase = null;
            UpdateHintDisplay(hasSelectedClaim: false);
            return;
        }

        if (_selectedNewspaperPhrase != null)
        {
            _selectedNewspaperPhrase.SetSelected(false);
        }

        _selectedNewspaperPhrase = newspaperPhrase;
        _selectedNewspaperPhrase.SetSelected(true);
        PlaySound(_selectPhraseSound);
        UpdateHintDisplay(hasSelectedClaim: true);
    }

    private void EvaluateCorrelation(FactCheckPhraseButton letterClaim, FactCheckPhraseButton newspaperEvidence)
    {
        _selectedLetterPhrase = null;
        _selectedNewspaperPhrase = null;

        bool isMatch = letterClaim != null &&
                       newspaperEvidence != null &&
                       letterClaim.IsFalseClaim &&
                       !string.IsNullOrEmpty(letterClaim.PairId) &&
                       string.Equals(letterClaim.PairId, newspaperEvidence.PairId, StringComparison.OrdinalIgnoreCase);

        if (isMatch)
        {
            letterClaim.MarkCorrected(animate: true);
            newspaperEvidence.MarkCorrected(animate: true);
            PlaySound(_correctMatchSound);

            _correctedCount++;
            UpdateProgressDisplay();
            UpdateHintDisplay(hasSelectedClaim: false);

            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.RegisterPuzzleSolved(PuzzleId, _correctedCount, RequiredFalseClaimsCount);
            }

            if (_correctedCount >= RequiredFalseClaimsCount)
            {
                StopActiveRoutine();
                _activeRoutine = StartCoroutine(CompleteSequenceRoutine());
            }
        }
        else
        {
            if (letterClaim != null) letterClaim.PlayErrorFeedback();
            if (newspaperEvidence != null) newspaperEvidence.PlayErrorFeedback();
            PlaySound(_wrongMatchSound);
            UpdateHintDisplay(hasSelectedClaim: false);
        }
    }

    private void ShuffleNewspaperPhrasesIfNeeded()
    {
        if (IsSolved || _hasShuffledNewspaperPhrases || _newspaperPhrases == null || _newspaperPhrases.Count <= 1)
        {
            return;
        }

        _hasShuffledNewspaperPhrases = true;

        int n = _newspaperPhrases.Count;
        var list = new List<FactCheckPhraseButton>(_newspaperPhrases);
        var originalOrder = new List<FactCheckPhraseButton>(list);

        bool validShuffle = false;
        for (int attempt = 0; attempt < 20; attempt++)
        {
            for (int i = n - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }

            bool identicalToStart = true;
            bool alignsWithLetter = false;
            for (int i = 0; i < n; i++)
            {
                if (list[i] != originalOrder[i]) identicalToStart = false;
                if (_letterPhrases != null && i < _letterPhrases.Count &&
                    !string.IsNullOrEmpty(list[i].PairId) &&
                    string.Equals(list[i].PairId, _letterPhrases[i].PairId, StringComparison.OrdinalIgnoreCase))
                {
                    alignsWithLetter = true;
                }
            }

            if (!identicalToStart && !alignsWithLetter)
            {
                validShuffle = true;
                break;
            }
        }

        if (!validShuffle && n > 1)
        {
            // Deterministic fallback rotation guarantees order is always mixed
            FactCheckPhraseButton first = originalOrder[0];
            list.Clear();
            for (int i = 1; i < n; i++) list.Add(originalOrder[i]);
            list.Add(first);
        }

        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null)
            {
                list[i].transform.SetSiblingIndex(i);
            }
        }

        _newspaperPhrases.Clear();
        _newspaperPhrases.AddRange(list);
    }

    private void RebuildDocumentLayouts()
    {
        if (_letterPhrases != null && _letterPhrases.Count > 0 && _letterPhrases[0] != null)
        {
            if (_letterPhrases[0].transform.parent is RectTransform letterParent)
            {
                UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(letterParent);
            }
        }
        if (_newspaperPhrases != null && _newspaperPhrases.Count > 0 && _newspaperPhrases[0] != null)
        {
            if (_newspaperPhrases[0].transform.parent is RectTransform newsParent)
            {
                UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(newsParent);
            }
        }
    }

    private void ClearSelections()
    {
        if (_selectedLetterPhrase != null)
        {
            _selectedLetterPhrase.SetSelected(false);
            _selectedLetterPhrase = null;
        }

        if (_selectedNewspaperPhrase != null)
        {
            _selectedNewspaperPhrase.SetSelected(false);
            _selectedNewspaperPhrase = null;
        }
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

        // 1. Wait briefly so the player sees the final corrected phrase feedback
        if (_completionDelay > 0f)
        {
            yield return new WaitForSeconds(_completionDelay);
        }

        // 2. Play DOTween exit animation on the UI before returning to the 3D world
        if (_uiCanvasGroup != null && _exitAnimationDuration > 0f)
        {
            _uiCanvasGroup.DOKill();
            _uiCanvasGroup.DOFade(0f, _exitAnimationDuration).SetEase(Ease.InQuad).SetUpdate(true);

            if (_documentsContainer != null)
            {
                _documentsContainer.DOKill();
                _documentsContainer.DOScale(Vector3.one * 0.92f, _exitAnimationDuration).SetEase(Ease.InBack).SetUpdate(true);
            }

            yield return new WaitForSeconds(_exitAnimationDuration);
        }

        // 3. Exit UI, restore 3D props, disable puzzle camera, and start completion dialogue BEFORE firing OnPuzzleCompleted
        // so ClassroomCompletionManager immediately sees DialogController.Instance.IsTalking == true.
        _isCompleting = false;
        _activeRoutine = null;

        PlayerController interactingPlayer = CurrentPlayer;
        ForceExitPuzzleNow();

        // 4. Trigger localized completion dialogue first, then mark puzzle solved and fire completion event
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
        _correctedCount = RequiredFalseClaimsCount;
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.RegisterPuzzleSolved(PuzzleId, _correctedCount, RequiredFalseClaimsCount);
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

        int required = RequiredFalseClaimsCount;
        string fallback = $"Contradictions Found: {_correctedCount} / {required}";

        if (_localizedProgressFormat != null && !_localizedProgressFormat.IsEmpty)
        {
            _localizedProgressFormat.Arguments = new object[] { _correctedCount, required };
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

    private void UpdateHintDisplay(bool hasSelectedClaim)
    {
        if (_statusHintText == null) return;

        LocalizedString targetLoc = hasSelectedClaim ? _localizedHintSelectEvidence : _localizedHintDefault;
        string fallback = hasSelectedClaim
            ? "Now click the contradicting fact in the other document to debunk the lie."
            : "Click a paper to focus it. Select a false statement in the Teacher's Letter, then click the true fact in the Newspaper.";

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
        if (clip == null) return;
        if (_audioSource != null)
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
        data.collectedPieces = _correctedCount;
        data.totalPieces = RequiredFalseClaimsCount;
    }

    protected override void OnLoadPuzzleData(PuzzleSaveData data)
    {
        _correctedCount = data != null ? data.collectedPieces : 0;
        if (!IsSolved)
        {
            _correctedCount = 0;
            _hasShuffledNewspaperPhrases = false;
            foreach (var p in _letterPhrases) if (p != null) p.ResetPhrase();
            foreach (var p in _newspaperPhrases) if (p != null) p.ResetPhrase();
        }
        UpdateProgressDisplay();
    }

    protected override void OnPuzzleLoadedAsSolved()
    {
        _correctedCount = RequiredFalseClaimsCount;
        foreach (var p in _letterPhrases)
        {
            if (p != null && p.IsFalseClaim) p.MarkCorrected(animate: false);
        }
        foreach (var p in _newspaperPhrases)
        {
            if (p != null && !string.IsNullOrEmpty(p.PairId) && !p.PairId.StartsWith("true", StringComparison.OrdinalIgnoreCase))
            {
                p.MarkCorrected(animate: false);
            }
        }
        UpdateProgressDisplay();
    }
    #endregion
}

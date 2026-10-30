using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

/* =========================================================================================================
 * STITCHES PUZZLE (DRESS MENDING PUZZLE CONTROLLER)
 * =========================================================================================================
 * Concrete puzzle controlling the traditional Sámi dress repair mechanic.
 * Inherits from Puzzle and manages the dormitory bed workstation.
 * 
 * TIMELINE & RULES:
 * 1. The player finds dress pieces scattered in the dormitory.
 * 2. When pieces are collected, they register here via AddGatheredPiece.
 * 3. Once all pieces are gathered, interacting with the bed opens the tabletop repair UI (_tabletopUI).
 * 4. When adjacent pieces are dragged into position, SeamLine components appear.
 * 5. Clicking each seam sews it. When all seams are completed, the puzzle finishes,
 *    automatically closes the sewing screen, and triggers the completion DialogTrigger.
 * =========================================================================================================
 */
/// <summary>
/// Puzzle controller for the traditional Sámi dress repair mechanic, inheriting from <see cref="Puzzle"/>.
/// </summary>
public class StitchesPuzzle : Puzzle
{
    [Header("Dress Pieces Requirements")]
    [Tooltip("Total number of dress pieces required to start mending.")]
    [SerializeField] private int _totalPiecesNeeded = 3;

    [Tooltip("3D visual props on the bed that activate as pieces are collected.")]
    [SerializeField] private GameObject[] _bedVisualPieces;

    [Header("Tabletop Minigame Interface")]
    [Tooltip("The Canvas or UI panel representing the close-up tabletop repair view.")]
    [SerializeField] private GameObject _tabletopUI;

    [Header("Seams Configuration")]
    [Tooltip("All seams that must be sewn to finish the dress. If left empty, auto-detects from Tabletop UI.")]
    [SerializeField] private SeamLine[] _seams;

    [Header("Completion & Dialogue Triggers")]
    [Tooltip("Delay in seconds after sewing the final seam before closing the UI and showing the dialogue.")]
    [SerializeField] private float _completionExitDelay = 0.8f;

    [Tooltip("DialogTrigger activated if the player interacts with the bed before finding all pieces.")]
    [SerializeField] private DialogTrigger _incompleteDialogTrigger;

    [Tooltip("DialogTrigger activated when the dress is completely mended.")]
    [SerializeField] private DialogTrigger _completionDialogTrigger;

    [SerializeField] private CinemachineCamera _camera;

    private bool _isChangingCamera = false;
    private CinemachineBrain _cinemachineBrain;
    private Coroutine _cameraTransitionRoutine;

    // Runtime state
    private int _gatheredPieces = 0;
    private int _sewnSeams = 0;

    #region Public Properties
    public int GatheredPieces => _gatheredPieces;
    public int TotalPiecesNeeded => _totalPiecesNeeded;
    public bool HasAllPieces => _gatheredPieces >= _totalPiecesNeeded;
    public int TotalSeamsCount => (_seams != null && _seams.Length > 0) ? _seams.Length : _totalPiecesNeeded;

    /// <summary>
    /// Freezes player exploration only when starting the sewing minigame (all pieces collected).
    /// If pieces are still missing, the player remains completely free to move.
    /// </summary>
    public override bool FreezePlayer => HasAllPieces && base.FreezePlayer;

    public override string PromptMessage
    {
        get
        {
            if (IsSolved) return "Traditional Dress (Mended)";
            if (!HasAllPieces) return $"Torn Dress ({_gatheredPieces}/{_totalPiecesNeeded} pieces found)";
            return "Mend Traditional Dress";
        }
    }

    public override UnityEngine.Localization.LocalizedString LocalizedPrompt
    {
        get
        {
            if (IsSolved)
            {
                return new UnityEngine.Localization.LocalizedString("UI", "prompt.dress_mended");
            }
            if (!HasAllPieces)
            {
                var loc = new UnityEngine.Localization.LocalizedString("UI", "prompt.torn_dress");
                loc.Arguments = new object[] { _gatheredPieces, _totalPiecesNeeded };
                return loc;
            }
            return new UnityEngine.Localization.LocalizedString("UI", "prompt.mend_dress");
        }
    }
    #endregion

    private void Awake()
    {
        if (_incompleteDialogTrigger == null)
        {
            TryGetComponent(out _incompleteDialogTrigger);
        }
    }

    private void Start()
    {
        if (_tabletopUI != null)
        {
            _tabletopUI.SetActive(false);
        }

        // Auto-detect seams if not assigned in Inspector
        if ((_seams == null || _seams.Length == 0) && _tabletopUI != null)
        {
            _seams = _tabletopUI.GetComponentsInChildren<SeamLine>(true);
        }

        UpdateBedVisuals();

        _cinemachineBrain = FindAnyObjectByType<CinemachineBrain>();
        if (_camera != null)
        {
            _camera.enabled = false;
        }
    }

    protected override void Update()
    {
        base.Update();

        if (_tabletopUI != null && _tabletopUI.activeInHierarchy)
        {
            EnsureSeamsOnTop();
        }
    }

    /// <summary>
    /// Overrides interaction: if pieces are missing, triggers incomplete dialogue without freezing player or opening UI.
    /// If already solved, triggers completion dialogue without freezing player.
    /// Once all pieces are collected and unsolved, enters full puzzle interaction mode.
    /// </summary>
    public override void OnInteract(PlayerController player)
    {
        if (IsSolved)
        {
            TriggerCompletionDialogue(player);
            return;
        }

        if (!HasAllPieces)
        {
            TriggerIncompleteDialogue(player);
            return;
        }

        base.OnInteract(player);
    }

    /// <summary>
    /// Called by dress piece pickups when collected in the dormitory.
    /// </summary>
    public void AddGatheredPiece()
    {
        _gatheredPieces = Mathf.Min(_gatheredPieces + 1, _totalPiecesNeeded);
        Debug.Log($"[StitchesPuzzle] Piece gathered! Current progress: {_gatheredPieces}/{_totalPiecesNeeded}");
        UpdateBedVisuals();
    }

    /// <summary>
    /// Called by each SeamLine when it is clicked and sewn.
    /// </summary>
    public void OnPieceSewn()
    {
        _sewnSeams++;

        // When all seams are completed, trigger completion flow
        if (_sewnSeams >= TotalSeamsCount)
        {
            StartCoroutine(FinishMendingRoutine());
        }
    }

    private IEnumerator FinishMendingRoutine()
    {
        // Brief pause so the player sees the final stitch connect
        yield return new WaitForSeconds(_completionExitDelay);

        // Mark puzzle complete
        CompletePuzzle();

        // Exit sewing screen and restore first-person exploration control
        PlayerController interactingPlayer = CurrentPlayer;
        ExitInteraction();

        // Display completion narrative dialogue
        TriggerCompletionDialogue(interactingPlayer);
    }

    protected override void StartPuzzle()
    {
        // Hide UI right as the camera transition begins
        if (_tabletopUI != null)
        {
            _tabletopUI.SetActive(false);
        }

        if (_cameraTransitionRoutine != null)
        {
            StopCoroutine(_cameraTransitionRoutine);
        }

        _cameraTransitionRoutine = StartCoroutine(EnterPuzzleRoutine());
    }

    protected override void ExitPuzzle()
    {
        if (_cameraTransitionRoutine != null)
        {
            StopCoroutine(_cameraTransitionRoutine);
            _cameraTransitionRoutine = null;
        }

        _isChangingCamera = false;

        // Hide UI right when exiting back to the player camera
        if (_tabletopUI != null)
        {
            _tabletopUI.SetActive(false);
        }

        if (_camera != null)
        {
            _camera.enabled = false;
        }
    }

    private IEnumerator EnterPuzzleRoutine()
    {
        _isChangingCamera = true;

        if (_tabletopUI != null)
        {
            _tabletopUI.SetActive(false);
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
            // Wait until end of frame so CinemachineBrain processes the blend start in LateUpdate
            yield return new WaitForEndOfFrame();

            // Wait while Cinemachine blends between cameras
            while (_cinemachineBrain.IsBlending)
            {
                yield return null;
            }
        }

        // Activate tabletop UI once camera blend completes
        if (_tabletopUI != null)
        {
            _tabletopUI.SetActive(true);
            EnsureSeamsOnTop();
        }

        _isChangingCamera = false;
        _cameraTransitionRoutine = null;
    }

    /// <summary>
    /// Ensures all seam lines remain at the top of the hierarchy, rendered on top of the dress pieces.
    /// </summary>
    public void EnsureSeamsOnTop()
    {
        if ((_seams == null || _seams.Length == 0) && _tabletopUI != null)
        {
            _seams = _tabletopUI.GetComponentsInChildren<SeamLine>(true);
        }

        if (_seams == null || _seams.Length == 0) return;

        // Group seams by their parent transform and ensure they remain at the end of their parent's children
        for (int i = 0; i < _seams.Length; i++)
        {
            if (_seams[i] == null) continue;

            Transform seamTransform = _seams[i].transform;
            Transform parent = seamTransform.parent;
            if (parent == null) continue;

            int childCount = parent.childCount;
            int siblingIndex = seamTransform.GetSiblingIndex();
            bool hasNonSeamAhead = false;

            for (int c = siblingIndex + 1; c < childCount; c++)
            {
                Transform child = parent.GetChild(c);
                if (child.GetComponent<SeamLine>() == null)
                {
                    hasNonSeamAhead = true;
                    break;
                }
            }

            if (hasNonSeamAhead)
            {
                seamTransform.SetAsLastSibling();
            }
        }
    }

    private void UpdateBedVisuals()
    {
        if (_bedVisualPieces == null) return;

        for (int i = 0; i < _bedVisualPieces.Length; i++)
        {
            if (_bedVisualPieces[i] != null)
            {
                // Safety guard: if an item assigned to _bedVisualPieces is actually a world pickup (has PuzzlePickableObject),
                // do NOT deactivate it because it's a world collectible item, not a decorative bed prop.
                if (_bedVisualPieces[i].GetComponent<PuzzlePickableObject>() != null)
                {
                    Debug.LogWarning($"[StitchesPuzzle] GameObject '{_bedVisualPieces[i].name}' in _bedVisualPieces has a {nameof(PuzzlePickableObject)} component! World pickups must not be assigned to _bedVisualPieces (which is only for decorative props on the bed). Skipping to prevent deactivating the collectible item.", this);
                    continue;
                }

                _bedVisualPieces[i].SetActive(i < _gatheredPieces);
            }
        }
    }

    private void TriggerIncompleteDialogue(PlayerController player = null)
    {
        if (_incompleteDialogTrigger != null && _incompleteDialogTrigger.HasDialogueData)
        {
            _incompleteDialogTrigger.StartDialogue(player);
        }
    }

    private void TriggerCompletionDialogue(PlayerController player = null)
    {
        if (_completionDialogTrigger != null && _completionDialogTrigger.HasDialogueData)
        {
            _completionDialogTrigger.StartDialogue(player != null ? player : CurrentPlayer);
        }
    }

    /// <summary>
    /// Resets the tabletop minigame UI elements (draggable pieces and seams) back to their initial unsolved state.
    /// </summary>
    public void ResetMinigameUI()
    {
        _sewnSeams = 0;

        if (_tabletopUI != null)
        {
            UIDraggable[] draggables = _tabletopUI.GetComponentsInChildren<UIDraggable>(true);
            if (draggables != null)
            {
                for (int i = 0; i < draggables.Length; i++)
                {
                    if (draggables[i] != null)
                    {
                        draggables[i].ResetPosition();
                    }
                }
            }

            if (_seams == null || _seams.Length == 0)
            {
                _seams = _tabletopUI.GetComponentsInChildren<SeamLine>(true);
            }
        }

        if (_seams != null)
        {
            for (int i = 0; i < _seams.Length; i++)
            {
                if (_seams[i] != null)
                {
                    _seams[i].ResetSeam();
                }
            }
        }
    }

    #region Save Hooks
    public override void LoadData(GameSaveData data)
    {
        base.LoadData(data);

        DressPiecePickup[] allPieces = FindObjectsByType<DressPiecePickup>(FindObjectsInactive.Include);

        if (IsSolved)
        {
            _gatheredPieces = _totalPiecesNeeded;
            if (allPieces != null)
            {
                foreach (var piece in allPieces)
                {
                    if (piece != null)
                    {
                        piece.RemoveFromWorld();
                    }
                }
            }
            UpdateBedVisuals();
            return;
        }

        if (allPieces != null && allPieces.Length > 0)
        {
            int matchedCount = 0;
            foreach (var piece in allPieces)
            {
                if (piece == null) continue;
                bool isCollected = piece.IsPickedUp || (data != null && data.collectedObjectIds != null && data.collectedObjectIds.Contains(piece.UniqueId));
                if (isCollected)
                {
                    matchedCount++;
                }
            }

            if (_gatheredPieces != matchedCount)
            {
                Debug.Log($"[StitchesPuzzle] Synchronized gathered pieces from {_gatheredPieces} to {matchedCount} based on collected dress piece IDs.");
                _gatheredPieces = matchedCount;
            }
        }

        ResetMinigameUI();
        UpdateBedVisuals();
    }

    protected override void OnSavePuzzleData(PuzzleSaveData data)
    {
        data.collectedPieces = _gatheredPieces;
        data.totalPieces = _totalPiecesNeeded;
    }

    protected override void OnLoadPuzzleData(PuzzleSaveData data)
    {
        _gatheredPieces = data != null ? data.collectedPieces : 0;
        UpdateBedVisuals();
    }

    protected override void OnPuzzleLoadedAsSolved()
    {
        _gatheredPieces = _totalPiecesNeeded;
        UpdateBedVisuals();
    }
    #endregion
}

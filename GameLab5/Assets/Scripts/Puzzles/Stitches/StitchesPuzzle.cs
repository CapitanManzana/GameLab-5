using System.Collections;
using System.Collections.Generic;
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
 * 2. When pieces are collected, their 2D/3D sprite appears on top of the bed in the 3D world and stays there.
 * 3. While the puzzle is unsolved (!IsSolved), collected individual pieces remain visible on the bed and
 *    _completedKofteVisual stays hidden (SetActive(false)).
 * 4. Once all pieces are gathered, interacting with the bed opens the tabletop repair UI (_tabletopUI)
 *    and hides all bed visuals during the sewing minigame (_isSewingActive).
 * 5. When adjacent pieces are dragged into position, SeamLine components appear.
 * 6. Clicking each seam sews it. When all seams are completed, the puzzle finishes,
 *    automatically closes the sewing screen, and triggers the completion DialogTrigger.
 * 7. When completed or loaded as solved (IsSolved), all individual pieces on the bed are hidden and
 *    _completedKofteVisual (Full_Dress.PNG) is activated on the bed.
 * =========================================================================================================
 */
/// <summary>
/// Puzzle controller for the traditional Sámi dress repair mechanic, inheriting from <see cref="Puzzle"/>.
/// </summary>
public class StitchesPuzzle : Puzzle
{
    [Header("Dress Pieces Requirements")]
    [Tooltip("Total number of dress pieces required to start mending.")]
    [SerializeField] private int _totalPiecesNeeded = 6;

    [Tooltip("3D visual props or sprites on the bed that activate as pieces are collected.")]
    [SerializeField] private GameObject[] _bedVisualPieces;

    [Header("Bed 3D Sprites Configuration")]
    [Tooltip("Optional parent transform for bed sprites. If null, uses this GameObject transform.")]
    [SerializeField] private Transform _bedSpritesParent;

    [Tooltip("Visual GameObject on the bed representing the completed/mended Kofte dress (Full_Dress.PNG). Active only when the puzzle is solved.")]
    [SerializeField] private GameObject _completedKofteVisual;

    [Tooltip("Direct reference to the Collar bed sprite GameObject.")]
    [SerializeField] private GameObject _bedVisualCollar;

    [Tooltip("Direct reference to the Dress/Bottom bed sprite GameObject.")]
    [SerializeField] private GameObject _bedVisualDress;

    [Tooltip("Direct reference to the Sleeve bed sprite GameObject.")]
    [SerializeField] private GameObject _bedVisualSleeve;

    [Header("Fallback Sprites")]
    [Tooltip("Completed Kofte sprite (Full_Dress.PNG) used if _completedKofteVisual is generated dynamically.")]
    [SerializeField] private Sprite _spriteCompletedKofte;

    [Tooltip("Collar sprite (samiDressTop) used if 3D sprites are generated dynamically.")]
    [SerializeField] private Sprite _spriteCollar;

    [Tooltip("Dress bottom sprite (samiDressBottom) used if 3D sprites are generated dynamically.")]
    [SerializeField] private Sprite _spriteDress;

    [Tooltip("Sleeve sprite (samiDressSleeve) used if 3D sprites are generated dynamically.")]
    [SerializeField] private Sprite _spriteSleeve;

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
    private bool _isSewingActive = false;
    private CinemachineBrain _cinemachineBrain;
    private Coroutine _cameraTransitionRoutine;

    // Runtime state
    private int _gatheredPieces = 0;
    private int _sewnSeams = 0;
    public bool Kofte_isFinishingMending = false;
    private UIDraggable[] _draggables;

    #region Public Properties
    public bool IsSewing => _isSewingActive;
    public int GatheredPieces => _gatheredPieces;
    public int TotalPiecesNeeded => _totalPiecesNeeded;
    public bool HasAllPieces => _gatheredPieces >= _totalPiecesNeeded;
    public int TotalSeamsCount => (_seams != null && _seams.Length > 0) ? _seams.Length : 4;

    public GameObject CompletedKofteVisual => _completedKofteVisual;
    public GameObject BedVisualCollar => _bedVisualCollar;
    public GameObject BedVisualDress => _bedVisualDress;
    public GameObject BedVisualSleeve => _bedVisualSleeve;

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

        EnsureBedVisualsConfigured();
    }

#if UNITY_EDITOR
    protected override void OnValidate()
    {
        base.OnValidate();
        if (_spriteCompletedKofte == null && !Application.isPlaying && !UnityEditor.AssetDatabase.IsAssetImportWorkerProcess())
        {
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this == null || _spriteCompletedKofte != null || Application.isPlaying || UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode || UnityEditor.EditorApplication.isUpdating || UnityEditor.AssetDatabase.IsAssetImportWorkerProcess())
                {
                    return;
                }
                _spriteCompletedKofte = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Kofte/Full_Dress.PNG");
                if (_spriteCompletedKofte != null)
                {
                    UnityEditor.EditorUtility.SetDirty(this);
                }
            };
        }
    }
#endif

    private void Start()
    {
        if (_tabletopUI != null)
        {
            _tabletopUI.SetActive(false);
        }

        // Auto-detect seams if not assigned in Inspector
        ConfigureTabletopSlotsAndPieces();
        EnsureBedVisualsConfigured();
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
    /// Called when a specific dress piece pickup is collected in the room.
    /// Immediately reveals its corresponding sprite on top of the bed.
    /// </summary>
    /// <param name="piece">The DressPiecePickup that was picked up.</param>
    public void OnDressPieceCollected(DressPiecePickup piece)
    {
        AddGatheredPiece();
    }

    /// <summary>
    /// Increments gathered count and updates bed sprites.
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
        CheckMendingCompletion();
    }

    private void OnDraggablePieceSnapped()
    {
        EnsureSeamsOnTop();
        CheckMendingCompletion();
    }

    private bool AreAllPiecesSnapped()
    {
        if ((_draggables == null || _draggables.Length == 0) && _tabletopUI != null)
        {
            _draggables = _tabletopUI.GetComponentsInChildren<UIDraggable>(true);
        }

        if (_draggables == null || _draggables.Length == 0) return true;

        for (int i = 0; i < _draggables.Length; i++)
        {
            if (_draggables[i] != null && !_draggables[i].IsSnapped)
            {
                return false;
            }
        }

        return true;
    }

    private void CheckMendingCompletion()
    {
        if (Kofte_isFinishingMending || IsSolved) return;

        // Require all seams to be sewn AND all draggable pieces (including the belt) to be placed
        if (_sewnSeams >= TotalSeamsCount && AreAllPiecesSnapped())
        {
            Kofte_isFinishingMending = true;
            StartCoroutine(FinishMendingRoutine());
        }
    }

    private IEnumerator FinishMendingRoutine()
    {
        // Brief pause so the player sees the final stitch connect
        yield return new WaitForSeconds(_completionExitDelay);

        _isSewingActive = false;

        // Mark puzzle complete (hides individual pieces and activates _completedKofteVisual)
        CompletePuzzle();

        // Exit sewing screen and restore first-person exploration control
        PlayerController interactingPlayer = CurrentPlayer;
        ExitInteraction();

        // Display completion narrative dialogue
        TriggerCompletionDialogue(interactingPlayer);
    }

    public override void CompletePuzzle()
    {
        base.CompletePuzzle();
        _isSewingActive = false;
        _gatheredPieces = _totalPiecesNeeded;
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.RegisterPuzzleSolved(PuzzleId, _gatheredPieces, _totalPiecesNeeded);
        }
        UpdateBedVisuals();
    }

    protected override void StartPuzzle()
    {
        // Hide bed visual sprites while sewing in the tabletop minigame
        _isSewingActive = true;
        SetBedVisualsVisible(false);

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
        _isSewingActive = false;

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

        // Bed visual sprites must stay visible on the bed when not in the minigame
        UpdateBedVisuals();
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
            ConfigureTabletopSlotsAndPieces();
            _tabletopUI.SetActive(true);
            EnsureSeamsOnTop();
        }

        _isChangingCamera = false;
        _cameraTransitionRoutine = null;
    }

    /// <summary>
    /// Synchronizes all Tabletop UI slots with their draggables, and ensures all SeamLines are activated and linked.
    /// </summary>
    public void ConfigureTabletopSlotsAndPieces()
    {
        if (_tabletopUI == null) return;

        // 1. Auto-link DropSlots and their accepted Draggables
        UIDropSlot[] slots = _tabletopUI.GetComponentsInChildren<UIDropSlot>(true);
        if (slots != null)
        {
            foreach (var slot in slots)
            {
                if (slot != null && slot.AcceptedDraggable != null)
                {
                    slot.AcceptedDraggable.TargetSlot = slot.GetComponent<RectTransform>();
                }
            }
        }

        // 1b. Track all UIDraggables (including Belt) so completion requires all pieces placed
        _draggables = _tabletopUI.GetComponentsInChildren<UIDraggable>(true);
        if (_draggables != null)
        {
            for (int i = 0; i < _draggables.Length; i++)
            {
                if (_draggables[i] != null)
                {
                    _draggables[i].OnSnapped.RemoveListener(OnDraggablePieceSnapped);
                    _draggables[i].OnSnapped.AddListener(OnDraggablePieceSnapped);
                }
            }
        }

        // 2. Auto-detect and configure all SeamLines (including inactive ones)
        SeamLine[] seams = _tabletopUI.GetComponentsInChildren<SeamLine>(true);
        if (seams != null && seams.Length > 0)
        {
            _seams = seams;
            foreach (var seam in _seams)
            {
                if (seam != null)
                {
                    seam.gameObject.SetActive(true);
                    seam.SetPuzzle(this);
                    seam.CheckAdjacentCondition();
                }
            }
        }
    }

    /// <summary>
    /// Ensures the belt stays above all other dress pieces, and all seam lines remain at the very top.
    /// </summary>
    public void EnsureSeamsOnTop()
    {
        if ((_draggables == null || _draggables.Length == 0) && _tabletopUI != null)
        {
            _draggables = _tabletopUI.GetComponentsInChildren<UIDraggable>(true);
        }

        // Keep Belt always above all other UIDraggable dress pieces regardless of placement order
        if (_draggables != null)
        {
            for (int i = 0; i < _draggables.Length; i++)
            {
                UIDraggable d = _draggables[i];
                if (d == null || d.transform.parent == null) continue;

                string dName = d.gameObject.name;
                if (dName.IndexOf("Belt", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    dName.IndexOf("Cinturon", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Transform beltT = d.transform;
                    Transform parent = beltT.parent;
                    int beltIndex = beltT.GetSiblingIndex();
                    bool hasDraggableAfterBelt = false;

                    for (int c = beltIndex + 1; c < parent.childCount; c++)
                    {
                        Transform sibling = parent.GetChild(c);
                        if (sibling.GetComponent<UIDraggable>() != null)
                        {
                            hasDraggableAfterBelt = true;
                            break;
                        }
                    }

                    if (hasDraggableAfterBelt)
                    {
                        beltT.SetAsLastSibling();
                    }
                }
            }
        }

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

    private bool IsCompletedKofteObject(GameObject obj)
    {
        if (obj == null) return false;
        if (_completedKofteVisual != null && obj == _completedKofteVisual) return true;
        string n = obj.name;
        return string.Equals(n, "CompletedKofteVisual", System.StringComparison.OrdinalIgnoreCase) ||
               string.Equals(n, "Full_Dress", System.StringComparison.OrdinalIgnoreCase) ||
               string.Equals(n, "Full_Dress_0", System.StringComparison.OrdinalIgnoreCase);
    }

    private void HideAllIndividualBedPieces()
    {
        if (_bedVisualCollar != null && _bedVisualCollar.activeSelf) _bedVisualCollar.SetActive(false);
        if (_bedVisualDress != null && _bedVisualDress.activeSelf) _bedVisualDress.SetActive(false);
        if (_bedVisualSleeve != null && _bedVisualSleeve.activeSelf) _bedVisualSleeve.SetActive(false);

        if (_bedVisualPieces != null)
        {
            for (int i = 0; i < _bedVisualPieces.Length; i++)
            {
                GameObject visual = _bedVisualPieces[i];
                if (visual != null && !IsCompletedKofteObject(visual) && visual.activeSelf)
                {
                    if (visual.GetComponent<PuzzlePickableObject>() != null) continue;
                    visual.SetActive(false);
                }
            }
        }

        if (_bedSpritesParent != null)
        {
            for (int i = 0; i < _bedSpritesParent.childCount; i++)
            {
                Transform child = _bedSpritesParent.GetChild(i);
                if (child != null && !IsCompletedKofteObject(child.gameObject) && child.gameObject.activeSelf)
                {
                    if (child.GetComponent<PuzzlePickableObject>() != null) continue;
                    child.gameObject.SetActive(false);
                }
            }
        }

        DressPiecePickup[] allPickups = FindObjectsByType<DressPiecePickup>(FindObjectsInactive.Include);
        if (allPickups != null)
        {
            foreach (var p in allPickups)
            {
                if (p != null && p.BedVisualObject != null && !IsCompletedKofteObject(p.BedVisualObject) && p.BedVisualObject.activeSelf)
                {
                    if (p.BedVisualObject.GetComponent<PuzzlePickableObject>() != null) continue;
                    p.BedVisualObject.SetActive(false);
                }
            }
        }
    }

    /// <summary>
    /// Explicitly sets the visibility of all 3D dress sprites on top of the bed (both individual pieces and completed Kofte).
    /// Used to hide them while the player is sewing in the tabletop minigame.
    /// </summary>
    public void SetBedVisualsVisible(bool visible)
    {
        if (!visible)
        {
            HideAllIndividualBedPieces();

            if (_completedKofteVisual != null && _completedKofteVisual.activeSelf)
            {
                _completedKofteVisual.SetActive(false);
            }
        }
        else
        {
            _isSewingActive = false;
            UpdateBedVisuals();
        }
    }

    /// <summary>
    /// Synchronizes the active state of all 3D sprites on top of the bed based on
    /// collected pieces and puzzle completion status:
    /// - During sewing (_isSewingActive): hides ALL bed visuals (individual pieces and _completedKofteVisual).
    /// - When solved (IsSolved): hides all individual pieces and activates _completedKofteVisual.
    /// - While unsolved (!IsSolved): keeps _completedKofteVisual deactivated and activates only collected individual pieces.
    /// </summary>
    public void UpdateBedVisuals()
    {
        EnsureBedVisualsConfigured();

        // 1. While sewing in the minigame, hide all bed visuals (pieces + completed Kofte)
        if (_isSewingActive)
        {
            SetBedVisualsVisible(false);
            return;
        }

        bool puzzleSolved = IsSolved;

        // 2. When the puzzle is solved, hide all individual pieces and show the completed Kofte visual
        if (puzzleSolved)
        {
            HideAllIndividualBedPieces();

            if (_completedKofteVisual != null)
            {
                if (!_completedKofteVisual.activeSelf)
                {
                    _completedKofteVisual.SetActive(true);
                }
            }
            return;
        }

        // 3. While the puzzle is NOT solved, ensure _completedKofteVisual remains hidden
        if (_completedKofteVisual != null && _completedKofteVisual.activeSelf)
        {
            _completedKofteVisual.SetActive(false);
        }

        // 4. Check all DressPiecePickups in the scene (including inactive ones) and activate collected pieces
        DressPiecePickup[] allPieces = FindObjectsByType<DressPiecePickup>(FindObjectsInactive.Include);
        HashSet<GameObject> controlledVisuals = new HashSet<GameObject>();

        if (allPieces != null && allPieces.Length > 0)
        {
            int collectedCount = 0;
            foreach (var piece in allPieces)
            {
                if (piece == null) continue;

                bool isCollected = piece.IsPickedUp;
                if (!isCollected && SaveManager.Instance != null && SaveManager.Instance.IsObjectCollected(piece.UniqueId))
                {
                    isCollected = true;
                }

                if (!piece.gameObject.activeInHierarchy && !isCollected)
                {
                    continue;
                }

                if (isCollected)
                {
                    collectedCount++;
                }

                GameObject visual = GetVisualForPiece(piece);
                if (visual != null && !IsCompletedKofteObject(visual))
                {
                    if (visual.activeSelf != isCollected)
                    {
                        visual.SetActive(isCollected);
                    }
                    controlledVisuals.Add(visual);
                }
            }

            _gatheredPieces = Mathf.Clamp(collectedCount, 0, _totalPiecesNeeded);
        }

        // 5. Update any visuals in _bedVisualPieces that weren't controlled by a direct pickup mapping
        if (_bedVisualPieces != null)
        {
            for (int i = 0; i < _bedVisualPieces.Length; i++)
            {
                GameObject visual = _bedVisualPieces[i];
                if (visual == null || IsCompletedKofteObject(visual)) continue;

                if (visual.GetComponent<PuzzlePickableObject>() != null) continue;

                if (!controlledVisuals.Contains(visual))
                {
                    bool active = i < _gatheredPieces;
                    if (visual.activeSelf != active)
                    {
                        visual.SetActive(active);
                    }
                }
            }
        }
    }

    /// <summary>
    /// Resolves the corresponding 3D bed sprite GameObject for a given piece pickup.
    /// </summary>
    public GameObject GetVisualForPiece(DressPiecePickup piece)
    {
        if (piece == null) return null;

        if (piece.BedVisualObject != null)
        {
            return piece.BedVisualObject;
        }

        string name = (piece.PieceName + " " + piece.gameObject.name).ToLowerInvariant();

        if (name.Contains("collar") || name.Contains("cuello") || name.Contains("neck") || name.Contains("krage") || name.Contains("piece 1") || name.Contains("piece1") || name.Contains("top"))
        {
            if (_bedVisualCollar != null) return _bedVisualCollar;
            if (_bedVisualPieces != null && _bedVisualPieces.Length > 0 && _bedVisualPieces[0] != null) return _bedVisualPieces[0];
        }
        else if (name.Contains("body") || name.Contains("cuerpo") || name.Contains("torso"))
        {
            if (_bedVisualPieces != null && _bedVisualPieces.Length > 1 && _bedVisualPieces[1] != null) return _bedVisualPieces[1];
        }
        else if (name.Contains("dress") || name.Contains("vestido") || name.Contains("kjole") || name.Contains("piece 2") || name.Contains("piece2") || name.Contains("bottom"))
        {
            if (_bedVisualDress != null) return _bedVisualDress;
            if (_bedVisualPieces != null && _bedVisualPieces.Length > 2 && _bedVisualPieces[2] != null) return _bedVisualPieces[2];
        }
        else if (name.Contains("left arm") || name.Contains("manga izq") || name.Contains("sleeve") || name.Contains("manga"))
        {
            if (_bedVisualSleeve != null) return _bedVisualSleeve;
            if (_bedVisualPieces != null && _bedVisualPieces.Length > 3 && _bedVisualPieces[3] != null) return _bedVisualPieces[3];
        }
        else if (name.Contains("right arm") || name.Contains("manga der") || name.Contains("rignt arm"))
        {
            if (_bedVisualPieces != null && _bedVisualPieces.Length > 4 && _bedVisualPieces[4] != null) return _bedVisualPieces[4];
        }
        else if (name.Contains("belt") || name.Contains("cinturon") || name.Contains("belte"))
        {
            if (_bedVisualPieces != null && _bedVisualPieces.Length > 5 && _bedVisualPieces[5] != null) return _bedVisualPieces[5];
        }

        return null;
    }

    /// <summary>
    /// Auto-detects or creates the 3D sprite visual objects on the bed if not assigned in Inspector.
    /// Ensures _completedKofteVisual is resolved and excluded from the individual _bedVisualPieces list.
    /// </summary>
    public void EnsureBedVisualsConfigured()
    {
        if (_bedSpritesParent == null)
        {
            GameObject pv = GameObject.Find("Parts Visuals");
            if (pv != null)
            {
                _bedSpritesParent = pv.transform;
            }
        }

        Transform parent = _bedSpritesParent != null ? _bedSpritesParent : transform;

        // 0. Resolve or create _completedKofteVisual first so it is never mistaken for an individual piece
        if (_completedKofteVisual == null)
        {
            Transform foundCompleted = parent.Find("CompletedKofteVisual") ?? parent.Find("Full_Dress") ?? parent.Find("Full_Dress_0");
            if (foundCompleted != null)
            {
                _completedKofteVisual = foundCompleted.gameObject;
            }
        }

        // 1. If _bedVisualPieces is empty or incomplete, populate from _bedSpritesParent or DressPiecePickups (excluding _completedKofteVisual)
        if (_bedVisualPieces == null || _bedVisualPieces.Length < _totalPiecesNeeded)
        {
            List<GameObject> visualsList = new List<GameObject>();

            if (_bedSpritesParent != null && _bedSpritesParent.childCount > 0)
            {
                for (int i = 0; i < _bedSpritesParent.childCount; i++)
                {
                    GameObject childObj = _bedSpritesParent.GetChild(i).gameObject;
                    if (childObj != null && !IsCompletedKofteObject(childObj))
                    {
                        visualsList.Add(childObj);
                    }
                }
            }

            if (visualsList.Count < _totalPiecesNeeded)
            {
                DressPiecePickup[] allPickups = FindObjectsByType<DressPiecePickup>(FindObjectsInactive.Include);
                if (allPickups != null)
                {
                    foreach (var p in allPickups)
                    {
                        if (p != null && p.BedVisualObject != null &&
                            !IsCompletedKofteObject(p.BedVisualObject) &&
                            !visualsList.Contains(p.BedVisualObject))
                        {
                            visualsList.Add(p.BedVisualObject);
                        }
                    }
                }
            }

            if (visualsList.Count > 0)
            {
                _bedVisualPieces = visualsList.ToArray();
            }
        }

        // 2. Search for legacy named objects
        if (_bedVisualCollar == null)
        {
            Transform t = parent.Find("BedSprite_Collar");
            if (t != null) _bedVisualCollar = t.gameObject;
        }
        if (_bedVisualDress == null)
        {
            Transform t = parent.Find("BedSprite_Dress");
            if (t != null) _bedVisualDress = t.gameObject;
        }
        if (_bedVisualSleeve == null)
        {
            Transform t = parent.Find("BedSprite_Sleeve");
            if (t != null) _bedVisualSleeve = t.gameObject;
        }

        // 3. Fallback: only if completely empty and no visuals exist
        if (_bedVisualCollar == null && _bedVisualDress == null && _bedVisualSleeve == null &&
            (_bedVisualPieces == null || _bedVisualPieces.Length == 0))
        {
            CreateRuntimeBedSprites(parent);
        }

        // 4. Fallback creation for _completedKofteVisual if still not present in the hierarchy
        if (_completedKofteVisual == null && _spriteCompletedKofte != null)
        {
            Vector3 refPos = new Vector3(0f, 0.501f, 0f);
            Quaternion refRot = Quaternion.Euler(90f, 211f, 0f);
            Vector3 refScale = new Vector3(0.04f, 0.04f, 0.04f);

            if (_bedVisualPieces != null && _bedVisualPieces.Length > 0 && _bedVisualPieces[0] != null)
            {
                Transform refT = _bedVisualPieces[0].transform;
                refPos = refT.localPosition;
                refRot = refT.localRotation;
                refScale = refT.localScale;
            }

            _completedKofteVisual = CreateSpriteObject("CompletedKofteVisual", parent, _spriteCompletedKofte, refPos, refRot, refScale, 2);
        }
    }

    private void CreateRuntimeBedSprites(Transform parent)
    {
        // Try to load default placeholder sprites if not assigned
        if (_spriteCollar == null) _spriteCollar = Resources.Load<Sprite>("samiDressTop") ?? Resources.Load<Sprite>("Placeholders/samiDressTop");
        if (_spriteDress == null) _spriteDress = Resources.Load<Sprite>("samiDressBottom") ?? Resources.Load<Sprite>("Placeholders/samiDressBottom");
        if (_spriteSleeve == null) _spriteSleeve = Resources.Load<Sprite>("samiDressSleeve") ?? Resources.Load<Sprite>("Placeholders/samiDressSleeve");

        _bedVisualCollar = CreateSpriteObject("BedSprite_Collar", parent, _spriteCollar,
            new Vector3(0f, 0.656f, 0.20f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.16f, 0.16f, 0.16f), 1);

        _bedVisualDress = CreateSpriteObject("BedSprite_Dress", parent, _spriteDress,
            new Vector3(0f, 0.655f, -0.35f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.16f, 0.16f, 0.16f), 0);

        _bedVisualSleeve = CreateSpriteObject("BedSprite_Sleeve", parent, _spriteSleeve,
            new Vector3(0.18f, 0.657f, 0.22f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.16f, 0.16f, 0.16f), 2);

        _bedVisualPieces = new GameObject[] { _bedVisualCollar, _bedVisualDress, _bedVisualSleeve };
    }

    private GameObject CreateSpriteObject(string name, Transform parent, Sprite sprite, Vector3 localPos, Quaternion localRot, Vector3 localScale, int sortingOrder)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        go.transform.localScale = localScale;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        if (sprite != null)
        {
            sr.sprite = sprite;
        }
        sr.sortingOrder = sortingOrder;
        go.SetActive(false);
        return go;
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
        Kofte_isFinishingMending = false;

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

        ConfigureTabletopSlotsAndPieces();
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
                    piece.RemoveFromWorld();
                }
            }

            _gatheredPieces = matchedCount;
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

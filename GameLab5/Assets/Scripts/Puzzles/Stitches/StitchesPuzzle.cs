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
 *    automatically closes the sewing screen, and displays completion dialogue.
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

    [Header("Completion & Dialogue")]
    [Tooltip("Delay in seconds after sewing the final seam before closing the UI and showing the text.")]
    [SerializeField] private float _completionExitDelay = 0.8f;

    [Tooltip("Dialogue lines spoken when the dress is completely mended.")]
    [TextArea(2, 4)]
    [SerializeField] private string[] _completionDialogue = new string[]
    {
        "The dress is finally mended.",
        "Every thread holds a story, connecting me back to my family and traditions."
    };

    [Tooltip("Dialogue lines spoken if the player interacts with the bed before finding all pieces.")]
    [TextArea(2, 4)]
    [SerializeField] private string[] _incompleteDialogue = new string[]
    {
        "The dress is torn and incomplete.",
        "I need to search the room and find all the missing pieces before I can sew it."
    };

    [Tooltip("Speaker name displayed for narrative thoughts (e.g. 'Sahhka').")]
    [SerializeField] private string _thoughtSpeaker = "Sahhka";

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
    #endregion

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
    /// Overrides interaction: if pieces are missing, triggers thought dialogue without freezing player or opening UI.
    /// Once all pieces are collected, enters full puzzle interaction mode.
    /// </summary>
    public override void OnInteract(PlayerController player)
    {
        if (IsSolved) return;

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
        _gatheredPieces++;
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
        ExitInteraction();

        // Display completion narrative dialogue
        TriggerCompletionDialogue();
    }

    protected override void StartPuzzle()
    {
        // Quitar la UI justo al empezar el cambio de cámara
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

        // Quitar la UI justo al empezar a salir / volver a la cámara del jugador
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

        // Aseguramos que la UI esté quitada justo al empezar la transición de cámara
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
            // Esperar al final del frame para que CinemachineBrain en LateUpdate procese el inicio de la mezcla
            yield return new WaitForEndOfFrame();

            // Esperar mientras Cinemachine esté realizando la mezcla entre cámaras
            while (_cinemachineBrain.IsBlending)
            {
                yield return null;
            }
        }

        // Activar la UI una vez ha terminado el cambio de cámara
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
        if (_incompleteDialogue == null || _incompleteDialogue.Length == 0) return;

        DialogueTemplate dialogue = player != null ? player.GetComponent<DialogueTemplate>() : null;
        if (dialogue == null && CurrentPlayer != null) dialogue = CurrentPlayer.GetComponent<DialogueTemplate>();
        if (dialogue == null) dialogue = DialogueTemplate.Instance != null ? DialogueTemplate.Instance : FindAnyObjectByType<DialogueTemplate>();

        if (dialogue != null)
        {
            dialogue.SetThought(_thoughtSpeaker);
            dialogue.DialogeStart(_incompleteDialogue);
        }
    }

    private void TriggerCompletionDialogue()
    {
        if (_completionDialogue == null || _completionDialogue.Length == 0) return;

        DialogueTemplate dialogue = CurrentPlayer != null ? CurrentPlayer.GetComponent<DialogueTemplate>() : null;
        if (dialogue == null) dialogue = DialogueTemplate.Instance != null ? DialogueTemplate.Instance : FindAnyObjectByType<DialogueTemplate>();

        if (dialogue != null)
        {
            dialogue.SetThought(_thoughtSpeaker);
            dialogue.DialogeStart(_completionDialogue);
        }
    }
}

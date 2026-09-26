using UnityEngine;

/// <summary>
/// =========================================================================================================
/// STITCHES PUZZLE (DRESS MENDING PUZZLE CONTROLLER)
/// =========================================================================================================
/// Concrete puzzle controlling the traditional Sámi dress repair mechanic.
/// Inherits from <see cref="Puzzle"/> and manages the dormitory bed workstation.
/// 
/// TIMELINE & RULES:
/// 1. The player finds dress pieces scattered in the dormitory.
/// 2. When pieces are collected, they register here via <see cref="AddGatheredPiece"/>.
/// 3. Once all pieces are gathered, interacting with the bed opens the tabletop repair UI (<see cref="_tabletopUI"/>).
/// 4. As pieces are dragged into place and sewn, <see cref="OnPieceSewn"/> is called until the dress is complete.
/// =========================================================================================================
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

    [Header("Narrative Feedback")]
    [Tooltip("Dialogue lines spoken if the player interacts with the bed before finding all pieces.")]
    [TextArea(2, 4)]
    [SerializeField] private string[] _incompleteDialogue = new string[]
    {
        "The dress is torn and incomplete.",
        "I need to search the room and find all the missing pieces before I can sew it."
    };

    // Runtime state
    private int _gatheredPieces = 0;
    private int _sewnPieces = 0;

    #region Public Properties
    public int GatheredPieces => _gatheredPieces;
    public int TotalPiecesNeeded => _totalPiecesNeeded;
    public bool HasAllPieces => _gatheredPieces >= _totalPiecesNeeded;

    public override string PromptMessage
    {
        get
        {
            if (IsSolved) return "Traditional Dress (Mended)";
            if (!HasAllPieces) return $"Torn Dress ({_gatheredPieces}/{_totalPiecesNeeded} pieces found)";
            return "Mend Traditional Dress [E]";
        }
    }
    #endregion

    private void Start()
    {
        if (_tabletopUI != null)
        {
            _tabletopUI.SetActive(false);
        }

        UpdateBedVisuals();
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
    /// Called by the tabletop UI when a piece is placed and sewn.
    /// </summary>
    public void OnPieceSewn()
    {
        _sewnPieces++;

        if (_sewnPieces >= _totalPiecesNeeded)
        {
            CompletePuzzle();
        }
    }

    protected override void StartPuzzle()
    {
        // If not all pieces have been found, inform the player and do not open the UI
        if (!HasAllPieces)
        {
            TriggerIncompleteDialogue();
            ExitInteraction();
            return;
        }

        // Open the tabletop minigame UI
        if (_tabletopUI != null)
        {
            _tabletopUI.SetActive(true);
        }
    }

    protected override void ExitPuzzle()
    {
        // Hide the tabletop minigame UI
        if (_tabletopUI != null)
        {
            _tabletopUI.SetActive(false);
        }
    }

    private void UpdateBedVisuals()
    {
        if (_bedVisualPieces == null) return;

        for (int i = 0; i < _bedVisualPieces.Length; i++)
        {
            if (_bedVisualPieces[i] != null)
            {
                _bedVisualPieces[i].SetActive(i < _gatheredPieces);
            }
        }
    }

    private void TriggerIncompleteDialogue()
    {
        if (_incompleteDialogue == null || _incompleteDialogue.Length == 0) return;

        if (CurrentPlayer != null)
        {
            DialogueTemplate dialogue = CurrentPlayer.GetComponent<DialogueTemplate>();
            if (dialogue != null)
            {
                dialogue.DialogeStart(_incompleteDialogue);
            }
        }
    }
}

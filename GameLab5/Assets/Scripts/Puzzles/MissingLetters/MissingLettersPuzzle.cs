using UnityEngine;

/// <summary>
/// Represents the main puzzle logic for the "Missing Letters" puzzle, where players must find and collect missing letters.
/// Tracks collected letters and triggers a completion DialogTrigger once all pieces are gathered.
/// Implements ISaveable to preserve collected count across save games.
/// </summary>
public class MissingLettersPuzzle : MonoBehaviour, ISaveable
{
    [Header("Save System")]
    [Tooltip("Unique ID for this puzzle.")]
    [SerializeField] private string _puzzleId = "MissingLettersPuzzle";

    [Header("Puzzle Settings")]
    [Tooltip("Total number of letter pieces that need to be collected to complete the puzzle.")]
    [SerializeField] private int _totalPieces = 5;

    [Header("Dialogue Trigger")]
    [Tooltip("DialogTrigger activated when all letter pieces have been collected (e.g. 'letter.dorm.4').")]
    [SerializeField] private DialogTrigger _completionDialogTrigger;

    private int _collectedPieces = 0;

    public string PuzzleId => string.IsNullOrEmpty(_puzzleId) ? gameObject.name : _puzzleId;

    private void Awake()
    {
        if (_completionDialogTrigger == null)
        {
            TryGetComponent(out _completionDialogTrigger);
        }
    }

    #region Public Methods

    public void PieceTaken()
    {
        _collectedPieces++;

        if (_collectedPieces >= _totalPieces)
        {
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.RegisterPuzzleSolved(PuzzleId, _collectedPieces, _totalPieces);
            }

            if (_completionDialogTrigger != null && _completionDialogTrigger.HasDialogueData)
            {
                _completionDialogTrigger.StartDialogue();
            }
        }
    }

    #endregion

    #region ISaveable Implementation

    public void SaveData(GameSaveData data)
    {
        string id = PuzzleId;
        var pData = data.puzzles.Find(p => p.puzzleId == id);
        if (pData == null)
        {
            pData = new PuzzleSaveData { puzzleId = id };
            data.puzzles.Add(pData);
        }

        pData.isSolved = (_collectedPieces >= _totalPieces) || pData.isSolved;
        pData.collectedPieces = _collectedPieces;
        pData.totalPieces = _totalPieces;
    }

    public void LoadData(GameSaveData data)
    {
        string id = PuzzleId;
        var pData = data != null && data.puzzles != null ? data.puzzles.Find(p => p.puzzleId == id) : null;
        _collectedPieces = pData != null ? pData.collectedPieces : 0;

        MissingLetterPiece[] allPieces = FindObjectsByType<MissingLetterPiece>(FindObjectsInactive.Include);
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

            _collectedPieces = matchedCount;
        }
    }

    #endregion
}

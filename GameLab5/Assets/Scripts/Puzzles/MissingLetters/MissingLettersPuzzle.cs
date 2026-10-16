using UnityEngine;

/// <summary>
/// Represents the main puzzle logic for the "Missing Letters" puzzle, where players must find and collect missing letters.
/// Tracks collected letters and triggers a completion DialogTrigger once all pieces are gathered.
/// </summary>
public class MissingLettersPuzzle : MonoBehaviour
{
    [Tooltip("Total number of letter pieces that need to be collected to complete the puzzle.")]
    [SerializeField] private int _totalPieces = 5;

    [Header("Dialogue Trigger")]
    [Tooltip("DialogTrigger activated when all letter pieces have been collected (e.g. 'letter.dorm.4').")]
    [SerializeField] private DialogTrigger _completionDialogTrigger;

    private int _collectedPieces = 0;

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

        if (_collectedPieces >= _totalPieces && _completionDialogTrigger != null && _completionDialogTrigger.HasDialogueData)
        {
            _completionDialogTrigger.StartDialogue();
        }
    }

    #endregion
}

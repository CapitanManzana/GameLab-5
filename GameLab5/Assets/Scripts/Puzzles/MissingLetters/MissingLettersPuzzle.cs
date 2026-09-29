using UnityEngine;

/// <summary>
/// It represents the main puzzle logic for the "Missing Letters" puzzle, where players must find and collect missing letters to complete a word or phrase. 
/// This class manages the state of the puzzle, tracks collected letters, and handles interactions with the player.
/// 
/// This is not a normal puzzle because you dont need to interact with a surface, 
/// it is more like a collection puzzle where you need to find the missing letters and stick them in the book.
/// </summary>
public class MissingLettersPuzzle : MonoBehaviour
{
    [Tooltip("Total number of letter pieces that need to be collected to complete the puzzle.")]
    [SerializeField] private int _totalPieces = 5; // Total number of letter pieces to collect

    private int _collectedPieces = 0;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    #region Public Methods

    public void PieceTaken()
    {
        _collectedPieces++;
    }

    #endregion
}

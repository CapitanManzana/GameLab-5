using UnityEngine;

/// <summary>
/// It is part of the <see cref="MissingLettersPuzzle"/>, representing a collectible letter piece that the player can pick up.
/// </summary>
public class MissingLetterPiece : PuzzlePickableObject
{
    [SerializeField] private MissingLettersPuzzle _target;

    [Header("Note UI")]
    [Tooltip("The UI element that displays a note when the player picks up this letter piece.")]
    [SerializeField] private GameObject _noteUI;

    protected override void OnPickedUp(PlayerController player)
    {
        _target.PieceTaken();
        _noteUI.SetActive(true);
        Destroy(gameObject);
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}

using UnityEngine;

/* =========================================================================================================
 * DRESS PIECE PICKUP (STITCHES PUZZLE PICKABLE ITEM)
 * =========================================================================================================
 * Concrete pickable object representing a torn piece of the traditional Sámi dress scattered in the room.
 * Inherits from PuzzlePickableObject and communicates directly with StitchesPuzzle.
 * 
 * PURPOSE:
 * - Attached to 3D fabric meshes or placeholder cubes in the dormitory.
 * - When collected, it notifies the bed's StitchesPuzzle and triggers Sahhka's personal memory dialogue.
 * =========================================================================================================
 */
/// <summary>
/// Interactable dress piece pickup that notifies <see cref="StitchesPuzzle"/> upon collection.
/// </summary>
public class DressPiecePickup : PuzzlePickableObject
{
    [Header("Stitches Target")]
    [Tooltip("The StitchesPuzzle on the bed/workstation that tracks collected pieces.")]
    [SerializeField] private StitchesPuzzle _targetPuzzle;

    [Tooltip("Name of this dress section (e.g. 'Collar', 'Cuff', 'Hem').")]
    [SerializeField] private string _pieceName = "Dress Piece";

    [Header("Storytelling Dialogue")]
    [Tooltip("Dialogue lines spoken when the player discovers and picks up this piece.")]
    [TextArea(2, 4)]
    [SerializeField] private string[] _pickupDialogue = new string[]
    {
        "I remember when mom gave me this fabric...",
        "I should take better care of it."
    };

    public override string PromptMessage => $"Pick up {_pieceName}";

    private void Awake()
    {
        // Auto-find if not assigned in Inspector
        if (_targetPuzzle == null)
        {
            _targetPuzzle = FindAnyObjectByType<StitchesPuzzle>();
        }
    }

    /// <summary>
    /// Communicates with StitchesPuzzle to register that this piece has been gathered.
    /// </summary>
    protected override void OnPickedUp(PlayerController player)
    {
        if (_targetPuzzle != null)
        {
            _targetPuzzle.AddGatheredPiece();
        }

        // Trigger memory dialogue on the player
        if (_pickupDialogue != null && _pickupDialogue.Length > 0)
        {
            DialogueTemplate dialogue = player != null ? player.GetComponent<DialogueTemplate>() : null;
            if (dialogue == null) dialogue = DialogueTemplate.Instance;

            if (dialogue != null)
            {
                dialogue.DialogeStart(_pickupDialogue);
            }
        }
    }
}

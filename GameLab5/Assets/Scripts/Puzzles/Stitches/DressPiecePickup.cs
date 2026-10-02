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

    public override string PromptMessage => $"Pick up {_pieceName}";

    private void Awake()
    {
        // Auto-find if not assigned in Inspector
        if (_targetPuzzle == null)
        {
            _targetPuzzle = FindAnyObjectByType<StitchesPuzzle>();
        }

        // Default thought dialogue for dress pieces if not assigned in Inspector
        if (_pickupDialogue == null || _pickupDialogue.Length == 0)
        {
            _pickupDialogue = new string[]
            {
                "I remember when mom gave me this fabric...",
                "I should take better care of it."
            };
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
    }
}

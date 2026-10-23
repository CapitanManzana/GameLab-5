using UnityEngine;
using UnityEngine.Localization;

/* =========================================================================================================
 * DRESS PIECE PICKUP (STITCHES PUZZLE PICKABLE ITEM)
 * =========================================================================================================
 * Concrete pickable object representing a torn piece of the traditional Sámi dress scattered in the room.
 * Inherits from PuzzlePickableObject and communicates directly with StitchesPuzzle.
 * 
 * PURPOSE:
 * - Attached to 3D fabric meshes or placeholder cubes in the dormitory.
 * - When collected, it notifies the bed's StitchesPuzzle and triggers its DialogTrigger if assigned.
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

    public override LocalizedString LocalizedPrompt
    {
        get
        {
            if (!string.IsNullOrEmpty(_pieceName))
            {
                string lower = _pieceName.ToLowerInvariant();
                if (lower.Contains("collar") || lower.Contains("cuello") || lower.Contains("krage"))
                    return new LocalizedString("UI", "prompt.pickup_collar");
                if (lower.Contains("sleeve") || lower.Contains("manga") || lower.Contains("erme"))
                    return new LocalizedString("UI", "prompt.pickup_sleeve");
                if (lower.Contains("dress") || lower.Contains("vestido") || lower.Contains("kjole"))
                    return new LocalizedString("UI", "prompt.pickup_dress");
            }
            return base.LocalizedPrompt;
        }
    }

    protected override void Awake()
    {
        base.Awake();

        // Auto-find if not assigned in Inspector
        if (_targetPuzzle == null)
        {
            _targetPuzzle = FindAnyObjectByType<StitchesPuzzle>(FindObjectsInactive.Include);
        }
    }

    /// <summary>
    /// Communicates with StitchesPuzzle to register that this piece has been gathered.
    /// </summary>
    protected override void OnPickedUp(PlayerController player)
    {
        if (_targetPuzzle == null)
        {
            _targetPuzzle = FindAnyObjectByType<StitchesPuzzle>(FindObjectsInactive.Include);
        }

        if (_targetPuzzle != null)
        {
            _targetPuzzle.AddGatheredPiece();
        }
        else
        {
            Debug.LogError($"[DressPiecePickup] Cannot find StitchesPuzzle in scene to register '{_pieceName}'!", this);
        }
    }
}

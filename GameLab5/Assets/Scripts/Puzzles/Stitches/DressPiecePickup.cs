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
 * - Manages its corresponding 3D world sprite on top of the bed so it appears upon collection and stays there.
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

    [Header("Bed Visual (3D World Sprite)")]
    [Tooltip("The GameObject on top of the bed with a SpriteRenderer corresponding to this piece.")]
    [SerializeField] private GameObject _bedVisualObject;

    public GameObject BedVisualObject => _bedVisualObject;
    public string PieceName => _pieceName;

    public void SetBedVisualObject(GameObject visual)
    {
        _bedVisualObject = visual;
    }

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
            _targetPuzzle.OnDressPieceCollected(this);

            // Ensure dress piece pickup dialogue plays in strict sequential order (kofte.dorm.1 -> 2 -> 3)
            // regardless of which physical piece the player collects first.
            if (_pickupDialogTrigger == null)
            {
                TryGetComponent(out _pickupDialogTrigger);
            }

            if (_pickupDialogTrigger != null)
            {
                int step = Mathf.Clamp(_targetPuzzle.GatheredPieces, 1, _targetPuzzle.TotalPiecesNeeded);
                string orderedId = $"kofte.dorm.{step}";
                DialogLoader loader = DialogLoader.GetLoader();
                if (loader != null &&
                    (loader.TryGetDialogData(orderedId, out DialogData orderedData) ||
                     loader.TryGetDialogData("kofte.dorm.3", out orderedData)) &&
                    orderedData != null)
                {
                    _pickupDialogTrigger.DialogID = orderedId;
                    _pickupDialogTrigger.SetDialogData(orderedData);
                }
            }
        }
        else
        {
            Debug.LogError($"[DressPiecePickup] Cannot find StitchesPuzzle in scene to register '{_pieceName}'!", this);
        }
    }

    protected override void TriggerPickupThought(PlayerController player)
    {
        if (_pickupDialogTrigger == null)
        {
            TryGetComponent(out _pickupDialogTrigger);
        }

        if (_pickupDialogTrigger != null)
        {
            if (!_pickupDialogTrigger.HasDialogueData && _targetPuzzle != null)
            {
                int step = Mathf.Clamp(_targetPuzzle.GatheredPieces, 1, _targetPuzzle.TotalPiecesNeeded);
                DialogLoader loader = DialogLoader.GetLoader();
                if (loader != null && loader.TryGetDialogData($"kofte.dorm.{step}", out DialogData fallbackData) && fallbackData != null)
                {
                    _pickupDialogTrigger.SetDialogData(fallbackData);
                }
            }

            if (_pickupDialogTrigger.HasDialogueData)
            {
                _pickupDialogTrigger.StartDialogue(player);
            }
        }
    }

    public override void LoadData(GameSaveData data)
    {
        base.LoadData(data);

        if (_targetPuzzle == null)
        {
            _targetPuzzle = FindAnyObjectByType<StitchesPuzzle>(FindObjectsInactive.Include);
        }

        if (_targetPuzzle != null)
        {
            _targetPuzzle.UpdateBedVisuals();
        }
    }
}

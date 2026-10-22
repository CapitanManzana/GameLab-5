using UnityEngine;

/// <summary>
/// Part of the <see cref="MissingLettersPuzzle"/>, representing a collectible letter piece that the player can pick up.
/// </summary>
public class MissingLetterPiece : PuzzlePickableObject
{
    [SerializeField] private MissingLettersPuzzle _target;

    [Header("Note UI")]
    [Tooltip("The UI element that displays a note when the player picks up this letter piece.")]
    [SerializeField] private GameObject _noteUI;

    protected override void Awake()
    {
        base.Awake();

        if (_target == null)
        {
            _target = FindAnyObjectByType<MissingLettersPuzzle>();
        }
    }

    protected override void Start()
    {
        base.Start();

        if (!IsPickedUp && _noteUI != null)
        {
            _noteUI.SetActive(false);
        }
    }

    protected override void OnPickedUp(PlayerController player)
    {
        if (_target != null)
        {
            _target.PieceTaken();
        }

        if (_noteUI != null)
        {
            _noteUI.SetActive(true);
        }
    }

    public override void LoadData(GameSaveData data)
    {
        base.LoadData(data);

        if (_noteUI != null)
        {
            _noteUI.SetActive(IsPickedUp);
        }
    }
}

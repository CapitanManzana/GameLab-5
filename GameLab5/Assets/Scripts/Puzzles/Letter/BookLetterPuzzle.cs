using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using DG.Tweening;

/* =========================================================================================================
 * BOOK LETTER PUZZLE
 * =========================================================================================================
 * Manages the letter assembly minigame inside the player's journal / book UI.
 * Monitors the 4 letter pieces (TopLeft, TopRight, BottomLeft, BottomRight) as they are placed
 * onto their matching slots. Once all pieces are snapped into place, smoothly reveals the complete
 * handwritten letter and fires the OnLetterAssembled completion event.
 * Implements ISaveable to preserve progress and completion status.
 * =========================================================================================================
 */
public class BookLetterPuzzle : MonoBehaviour, ISaveable
{
    [Header("Save Settings")]
    [Tooltip("Unique ID for saving this puzzle's state.")]
    [SerializeField] private string _puzzleId = "LetterPuzzle_Diary";

    [Header("Puzzle Pieces")]
    [Tooltip("The 4 draggable letter pieces.")]
    [SerializeField] private List<UIDraggable> _pieces = new List<UIDraggable>();

    [Tooltip("The 4 target drop slots on the right diary page.")]
    [SerializeField] private List<UIDropSlot> _slots = new List<UIDropSlot>();

    [Header("Completion Display")]
    [Tooltip("The full, clean letter overlay revealed when the puzzle is solved.")]
    [SerializeField] private CanvasGroup _fullLetterDisplay;

    [Tooltip("Duration of the fade-in effect when the letter is completed.")]
    [SerializeField] private float _revealDuration = 0.6f;

    [Tooltip("Sound played upon completing the letter.")]
    [SerializeField] private AudioClip _completeSound;

    [Header("Events")]
    [Tooltip("Fired when all 4 pieces have been placed and the letter is fully assembled.")]
    public UnityEvent OnLetterAssembled;

    [Header("Runtime State")]
    public bool Letter_isCompleted = false;

    public bool IsCompleted => Letter_isCompleted;
    public string PuzzleId => _puzzleId;

    [SerializeField] InteractableDoor door;

    private void Awake()
    {
        AutoFindReferences();
        ConfigureAlphaHitTesting();
    }

    private void ConfigureAlphaHitTesting()
    {
        if (_pieces == null) return;
        foreach (var piece in _pieces)
        {
            if (piece != null)
            {
                var img = piece.GetComponentInChildren<UnityEngine.UI.Image>();
                if (img != null)
                {
                    img.alphaHitTestMinimumThreshold = 0.1f;
                }
            }
        }
    }

    private void OnEnable()
    {
        SubscribePieces();
        CheckCompletionInstant();
    }

    private void OnDisable()
    {
        UnsubscribePieces();
    }

    private void Start()
    {
        if (Letter_isCompleted)
        {
            ShowFullLetterInstant();
        }
        else if (_fullLetterDisplay != null)
        {
            _fullLetterDisplay.alpha = 0f;
            _fullLetterDisplay.gameObject.SetActive(false);
        }
    }

    public void AutoFindReferences()
    {
        if (_pieces == null || _pieces.Count == 0)
        {
            _pieces = new List<UIDraggable>();
            for (int i = 1; i <= 4; i++)
            {
                Transform pieceTrans = transform.Find($"Piece{i}");
                if (pieceTrans != null && pieceTrans.TryGetComponent<UIDraggable>(out var draggable))
                {
                    _pieces.Add(draggable);
                }
            }
        }

        if (_slots == null || _slots.Count == 0)
        {
            _slots = new List<UIDropSlot>();
            for (int i = 1; i <= 4; i++)
            {
                Transform slotTrans = transform.Find($"Piece{i}Slot");
                if (slotTrans != null && slotTrans.TryGetComponent<UIDropSlot>(out var dropSlot))
                {
                    _slots.Add(dropSlot);
                }
            }
        }

        if (_fullLetterDisplay == null)
        {
            Transform fullTrans = transform.Find("FullLetterDisplay");
            if (fullTrans != null)
            {
                _fullLetterDisplay = fullTrans.GetComponent<CanvasGroup>();
            }
        }
    }

    private void SubscribePieces()
    {
        if (_pieces == null) return;
        foreach (var piece in _pieces)
        {
            if (piece != null)
            {
                piece.OnSnapped.RemoveListener(HandlePieceSnapped);
                piece.OnSnapped.AddListener(HandlePieceSnapped);
            }
        }
    }

    private void UnsubscribePieces()
    {
        if (_pieces == null) return;
        foreach (var piece in _pieces)
        {
            if (piece != null)
            {
                piece.OnSnapped.RemoveListener(HandlePieceSnapped);
            }
        }
    }

    private void HandlePieceSnapped()
    {
        if (Letter_isCompleted) return;

        if (AreAllPiecesSnapped())
        {
            CompletePuzzle();
        }
    }

    public bool AreAllPiecesSnapped()
    {
        if (_pieces == null || _pieces.Count < 4) return false;
        foreach (var p in _pieces)
        {
            if (p == null || !p.IsSnapped) return false;
        }
        return true;
    }

    private void CheckCompletionInstant()
    {
        if (AreAllPiecesSnapped() && !Letter_isCompleted)
        {
            CompletePuzzle(true);
        }
        else if (Letter_isCompleted)
        {
            ShowFullLetterInstant();
        }
    }

    public void CompletePuzzle(bool instant = false)
    {
        if (Letter_isCompleted) return;
        Letter_isCompleted = true;
        if (door != null) door.UpdateInteract();

        if (_fullLetterDisplay != null)
        {
            _fullLetterDisplay.gameObject.SetActive(true);
            _fullLetterDisplay.transform.SetAsLastSibling();
            _fullLetterDisplay.DOKill();

            if (instant)
            {
                _fullLetterDisplay.alpha = 1f;
                HidePiecesAndSlots();
            }
            else
            {
                _fullLetterDisplay.alpha = 0f;
                _fullLetterDisplay.DOFade(1f, _revealDuration)
                    .SetUpdate(true)
                    .OnComplete(() =>
                    {
                        HidePiecesAndSlots();
                    });
            }
        }
        else
        {
            HidePiecesAndSlots();
        }

        if (!instant)
        {
            if (_completeSound != null)
            {
                AudioSource.PlayClipAtPoint(_completeSound, Camera.main != null ? Camera.main.transform.position : Vector3.zero);
            }

            DialogTrigger completionTrigger = GetComponent<DialogTrigger>();
            if (completionTrigger == null)
            {
                completionTrigger = gameObject.AddComponent<DialogTrigger>();
                completionTrigger.TriggerMode = DialogTriggerMode.Object;
            }
            completionTrigger.StartDialogueById("letter.puzzle.complete", PlayerController.Instance);
        }

        OnLetterAssembled?.Invoke();
    }

    private void ShowFullLetterInstant()
    {
        if (_fullLetterDisplay != null)
        {
            _fullLetterDisplay.gameObject.SetActive(true);
            _fullLetterDisplay.alpha = 1f;
            _fullLetterDisplay.transform.SetAsLastSibling();
        }
        HidePiecesAndSlots();
    }

    private void HidePiecesAndSlots()
    {
        if (_pieces != null)
        {
            foreach (var piece in _pieces)
            {
                if (piece != null)
                {
                    piece.gameObject.SetActive(false);
                }
            }
        }

        if (_slots != null)
        {
            foreach (var slot in _slots)
            {
                if (slot != null)
                {
                    slot.gameObject.SetActive(false);
                }
            }
        }
    }

    #region ISaveable Implementation

    public void SaveData(GameSaveData data)
    {
        if (data == null || data.puzzles == null) return;

        var pData = data.puzzles.Find(p => p.puzzleId == _puzzleId);
        if (pData == null)
        {
            pData = new PuzzleSaveData { puzzleId = _puzzleId };
            data.puzzles.Add(pData);
        }

        pData.isSolved = Letter_isCompleted || pData.isSolved;
        pData.totalPieces = _pieces != null ? _pieces.Count : 4;

        int snappedCount = 0;
        if (_pieces != null)
        {
            foreach (var p in _pieces)
            {
                if (p != null && p.IsSnapped) snappedCount++;
            }
        }
        pData.collectedPieces = pData.isSolved ? pData.totalPieces : Mathf.Max(snappedCount, pData.collectedPieces);
    }

    public void LoadData(GameSaveData data)
    {
        if (data == null || data.puzzles == null) return;

        AutoFindReferences();

        var pData = data.puzzles.Find(p => p.puzzleId == _puzzleId);
        if (pData != null && pData.isSolved)
        {
            Letter_isCompleted = true;
            if (door != null) door.UpdateInteract();
            ShowFullLetterInstant();
        }
        else
        {
            Letter_isCompleted = false;
            if (_fullLetterDisplay != null)
            {
                _fullLetterDisplay.DOKill();
                _fullLetterDisplay.alpha = 0f;
                _fullLetterDisplay.gameObject.SetActive(false);
            }
            if (_slots != null)
            {
                foreach (var slot in _slots)
                {
                    if (slot != null)
                    {
                        slot.ClearSlot();
                        slot.gameObject.SetActive(true);
                    }
                }
            }
            if (_pieces != null && data.collectedObjectIds != null)
            {
                for (int i = 0; i < _pieces.Count; i++)
                {
                    if (_pieces[i] == null) continue;
                    string noteSuffix = $"_Note{i + 1}";
                    bool collected = data.collectedObjectIds.Exists(id =>
                        !string.IsNullOrEmpty(id) &&
                        (id.EndsWith(noteSuffix, System.StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(id, $"Note{i + 1}", System.StringComparison.OrdinalIgnoreCase)));
                    if (collected)
                    {
                        _pieces[i].gameObject.SetActive(true);
                    }
                }
            }
        }
    }

    #endregion
}

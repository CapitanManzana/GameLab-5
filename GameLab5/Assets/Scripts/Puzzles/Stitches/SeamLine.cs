using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/* =========================================================================================================
 * SEAM LINE (GUIDED STITCHING CLICK TARGET)
 * =========================================================================================================
 * Interactive seam/stitch point for the Stitches dress repair minigame.
 * Automatically appears when both adjacent dress pieces are placed, and sews when clicked.
 * 
 * HOW IT WORKS:
 * 1. Remains invisible until both adjacent pieces (_pieceA and _pieceB) are placed.
 * 2. When both pieces snap into position, the dotted line/point automatically becomes visible and moves to the front.
 * 3. The player clicks the line/point to sew it.
 * 4. It turns into a sewn seam, plays audio, and notifies StitchesPuzzle.
 * =========================================================================================================
 */
/// <summary>
/// Clickable seam line or stitch point that appears when adjacent pieces are placed and sews when clicked.
/// </summary>
public class SeamLine : MonoBehaviour, IPointerClickHandler, IPointerDownHandler
{
    [Header("Puzzle Reference")]
    [Tooltip("The StitchesPuzzle controller managing this minigame.")]
    [SerializeField] private StitchesPuzzle _stitchesPuzzle;

    [Header("Adjacent Pieces Required")]
    [Tooltip("First piece required for this seam to appear.")]
    [SerializeField] private UIDraggable _pieceA;

    [Tooltip("Second piece required. (Leave empty if this piece connects directly to the dress body).")]
    [SerializeField] private UIDraggable _pieceB;

    [Header("Alternative: Drop Slots (Optional)")]
    [Tooltip("Optional alternative: drop slot A instead of draggable piece.")]
    [SerializeField] private UIDropSlot _slotA;

    [Tooltip("Optional alternative: drop slot B instead of draggable piece.")]
    [SerializeField] private UIDropSlot _slotB;

    [Header("Visuals")]
    [Tooltip("Graphic component (Image) representing the dotted line or stitch point. Defaults to GetComponent<Graphic>().")]
    [SerializeField] private Graphic _seamGraphic;

    [Tooltip("Color of the dotted line/point when it appears ready to be sewn.")]
    [SerializeField] private Color _unsewnColor = new Color(1.0f, 0.85f, 0.2f, 1f);

    [Tooltip("Color of the seam after being sewn.")]
    [SerializeField] private Color _sewnColor = new Color(0.2f, 0.8f, 0.4f, 1f);

    [Tooltip("Optional sprite to switch to when sewn (e.g. solid thread sprite).")]
    [SerializeField] private Sprite _sewnSprite;

    [Header("Audio")]
    [Tooltip("Sound played when stitching the seam.")]
    [SerializeField] private AudioClip _stitchSound;

    // Runtime state
    private bool _isSewn = false;
    private bool _isVisible = false;
    private CanvasGroup _canvasGroup;
    private Button _button;
    private Sprite _initialSprite;

    public bool IsSewn => _isSewn;

    public void SetPuzzle(StitchesPuzzle puzzle) => _stitchesPuzzle = puzzle;

    public void OnPointerDown(PointerEventData eventData)
    {
        // Required for Unity EventSystem click detection
    }

    private void Awake()
    {
        if (_seamGraphic == null)
        {
            _seamGraphic = GetComponent<Graphic>();
        }

        if (_seamGraphic is Image img)
        {
            _initialSprite = img.sprite;
        }

        _canvasGroup = GetComponent<CanvasGroup>();
        if (_canvasGroup == null)
        {
            _canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        _button = GetComponent<Button>();
        if (_button != null)
        {
            _button.onClick.AddListener(SewSeam);
        }

        if (_stitchesPuzzle == null)
        {
            _stitchesPuzzle = UnityEngine.Object.FindAnyObjectByType<StitchesPuzzle>(FindObjectsInactive.Include);
        }

        // Start hidden until pieces are placed
        SetVisible(false);
    }

    private void OnEnable()
    {
        // Listen to pieces snapping
        if (_pieceA != null) _pieceA.OnSnapped.AddListener(CheckAdjacentCondition);
        if (_pieceB != null) _pieceB.OnSnapped.AddListener(CheckAdjacentCondition);

        // Listen to slots if used
        if (_slotA != null) _slotA.OnItemDropped.AddListener(OnSlotItemDropped);
        if (_slotB != null) _slotB.OnItemDropped.AddListener(OnSlotItemDropped);

        // Check if conditions are already satisfied
        CheckAdjacentCondition();
    }

    private void OnDisable()
    {
        if (_pieceA != null) _pieceA.OnSnapped.RemoveListener(CheckAdjacentCondition);
        if (_pieceB != null) _pieceB.OnSnapped.RemoveListener(CheckAdjacentCondition);

        if (_slotA != null) _slotA.OnItemDropped.RemoveListener(OnSlotItemDropped);
        if (_slotB != null) _slotB.OnItemDropped.RemoveListener(OnSlotItemDropped);
    }

    private void OnSlotItemDropped(UIDraggable d)
    {
        CheckAdjacentCondition();
    }

    /// <summary>
    /// Checks whether both adjacent pieces are placed and reveals the seam if ready.
    /// </summary>
    public void CheckAdjacentCondition()
    {
        if (_isSewn) return;

        bool readyA = CheckPieceReady(_pieceA, _slotA);
        bool readyB = CheckPieceReady(_pieceB, _slotB);

        if (readyA && readyB)
        {
            SetVisible(true);
            if (_seamGraphic != null)
            {
                _seamGraphic.color = _unsewnColor;
            }
        }
        else
        {
            SetVisible(false);
        }
    }

    private bool CheckPieceReady(UIDraggable piece, UIDropSlot slot)
    {
        // If neither piece nor slot is specified, this side is considered ready (e.g. base dress)
        if (piece == null && slot == null) return true;

        if (piece != null && piece.IsSnapped) return true;
        if (slot != null && slot.IsOccupied) return true;

        return false;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (_isSewn || !_isVisible) return;

        SewSeam();
    }

    /// <summary>
    /// Sews the seam, updates visuals, and notifies the StitchesPuzzle.
    /// </summary>
    public void SewSeam()
    {
        if (_isSewn) return;

        _isSewn = true;

        // Visual feedback
        if (_seamGraphic != null)
        {
            _seamGraphic.color = _sewnColor;

            if (_sewnSprite != null && _seamGraphic is Image image)
            {
                image.sprite = _sewnSprite;
            }
        }

        // Hide "Click to sew" text if any child TMP_Text exists
        TMP_Text tmpText = GetComponentInChildren<TMP_Text>(true);
        if (tmpText != null)
        {
            tmpText.enabled = false;
        }

        // Disable button click once sewn
        if (_button != null)
        {
            _button.interactable = false;
        }

        // Keep seam visually visible, but disable raycasts since it is already sewn
        if (_canvasGroup != null)
        {
            _canvasGroup.blocksRaycasts = false;
        }
        if (_seamGraphic != null)
        {
            _seamGraphic.raycastTarget = false;
        }

        // Audio feedback
        if (_stitchSound != null)
        {
            AudioSource.PlayClipAtPoint(_stitchSound, Camera.main != null ? Camera.main.transform.position : Vector3.zero);
        }

        // Notify puzzle
        if (_stitchesPuzzle != null)
        {
            _stitchesPuzzle.OnPieceSewn();
        }
    }

    /// <summary>
    /// Resets the seam back to its initial unsewn state so the puzzle can be replayed or reloaded cleanly.
    /// </summary>
    public void ResetSeam()
    {
        _isSewn = false;

        if (_seamGraphic != null)
        {
            _seamGraphic.color = _unsewnColor;
            if (_initialSprite != null && _seamGraphic is Image image)
            {
                image.sprite = _initialSprite;
            }
        }

        TMP_Text tmpText = GetComponentInChildren<TMP_Text>(true);
        if (tmpText != null)
        {
            tmpText.enabled = true;
        }

        SetVisible(false);
        CheckAdjacentCondition();
    }

    public void SetVisible(bool visible)
    {
        _isVisible = visible;

        if (visible && !gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        if (_canvasGroup != null)
        {
            _canvasGroup.alpha = visible ? 1f : 0f;
            _canvasGroup.blocksRaycasts = visible;
            _canvasGroup.interactable = visible;
        }

        Graphic[] graphics = GetComponentsInChildren<Graphic>(true);
        for (int i = 0; i < graphics.Length; i++)
        {
            if (graphics[i] != null)
            {
                graphics[i].enabled = visible;
                graphics[i].raycastTarget = visible;
            }
        }

        if (_button != null)
        {
            _button.interactable = visible;
        }

        if (visible)
        {
            transform.SetAsLastSibling();

            if (_stitchesPuzzle != null)
            {
                _stitchesPuzzle.EnsureSeamsOnTop();
            }
        }
    }
}

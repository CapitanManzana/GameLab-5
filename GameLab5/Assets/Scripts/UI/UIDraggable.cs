using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using DG.Tweening;

/* =========================================================================================================
 * UI DRAGGABLE (GENERAL DRAG-AND-DROP COMPONENT)
 * =========================================================================================================
 * General-purpose component that allows any UI element on a Canvas to be dragged with the mouse.
 * Can snap into a designated target slot or return to its original position if dropped elsewhere.
 * 
 * PURPOSE:
 * - Reusable across any UI puzzle, minigame, or inventory screen.
 * - Handles mouse dragging with Canvas scaling compensation.
 * - Computes resolution-independent snap distance in Canvas units.
 * - Fires an event when successfully placed onto its target.
 * =========================================================================================================
 */
/// <summary>
/// General-purpose component enabling Canvas UI elements to be dragged and snapped to targets.
/// </summary>
[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(CanvasGroup))]
public class UIDraggable : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Snapping Settings")]
    [Tooltip("Target RectTransform where this piece should snap.")]
    [SerializeField] private RectTransform _targetSlot;

    [Tooltip("Maximum distance in canvas units to trigger snapping.")]
    [SerializeField] private float _snapDistance = 140f;

    [Tooltip("If true, locks the piece in place once snapped.")]
    [SerializeField] private bool _lockOnSnap = true;

    [Header("Audio & Events")]
    [Tooltip("Sound played when the piece snaps into the target.")]
    [SerializeField] private AudioClip _snapSound;

    [Tooltip("Event fired when the piece successfully snaps into its target.")]
    public UnityEvent OnSnapped;

    // Runtime state
    private RectTransform _rectTransform;
    private CanvasGroup _canvasGroup;
    private Canvas _canvas;
    private Vector2 _startAnchoredPosition;
    private bool _isSnapped = false;
    private bool _initialized = false;

    public bool IsSnapped => _isSnapped;
    public RectTransform TargetSlot { get => _targetSlot; set => _targetSlot = value; }

    private void Awake()
    {
        EnsureInitialized();
    }

    private void EnsureInitialized()
    {
        if (_initialized) return;
        _rectTransform = GetComponent<RectTransform>();
        _canvasGroup = GetComponent<CanvasGroup>();
        _canvas = GetComponentInParent<Canvas>(true);
        if (_rectTransform != null)
        {
            _startAnchoredPosition = _rectTransform.anchoredPosition;
        }
        _initialized = true;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (_isSnapped && _lockOnSnap) return;

        EnsureInitialized();

        _rectTransform.DOKill();

        // Bring to front
        _rectTransform.SetAsLastSibling();

        // Reduce transparency and let raycasts pass through during drag
        if (_canvasGroup != null)
        {
            _canvasGroup.alpha = 0.8f;
            _canvasGroup.blocksRaycasts = false;
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (_isSnapped && _lockOnSnap) return;

        if (_canvas == null) _canvas = GetComponentInParent<Canvas>(true);
        float scaleFactor = (_canvas != null && _canvas.scaleFactor > 0f) ? _canvas.scaleFactor : 1f;
        _rectTransform.anchoredPosition += eventData.delta / scaleFactor;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (_isSnapped && _lockOnSnap)
        {
            if (_canvasGroup != null) _canvasGroup.alpha = 1f;
            return;
        }

        if (_canvasGroup != null)
        {
            _canvasGroup.alpha = 1f;
        }

        // Check if close enough to target slot (in canvas units)
        if (_targetSlot != null && IsNearTargetSlot())
        {
            SnapToTarget();
        }
        else
        {
            if (_canvasGroup != null)
            {
                _canvasGroup.blocksRaycasts = true;
                _canvasGroup.interactable = true;
            }

            // Smoothly glide back to starting position
            _rectTransform.DOKill();
            _rectTransform.DOAnchorPos(_startAnchoredPosition, 0.25f).SetEase(Ease.OutQuad);
        }
    }

    /// <summary>
    /// Calculates the distance in canvas units between this rect and the target slot.
    /// </summary>
    public float GetDistanceToTarget()
    {
        if (_targetSlot == null || _rectTransform == null) return float.MaxValue;
        if (_canvas == null) _canvas = GetComponentInParent<Canvas>(true);

        // If siblings, anchoredPosition distance is exact Canvas units
        if (_rectTransform.parent == _targetSlot.parent)
        {
            return Vector2.Distance(_rectTransform.anchoredPosition, _targetSlot.anchoredPosition);
        }

        // Otherwise convert through canvas space
        if (_canvas != null)
        {
            Vector3 localA = _canvas.transform.InverseTransformPoint(_rectTransform.position);
            Vector3 localB = _canvas.transform.InverseTransformPoint(_targetSlot.position);
            return Vector2.Distance(localA, localB);
        }

        float scaleFactor = (_canvas != null && _canvas.scaleFactor > 0f) ? _canvas.scaleFactor : 1f;
        return Vector2.Distance(_rectTransform.position, _targetSlot.position) / scaleFactor;
    }

    /// <summary>
    /// Checks whether the draggable is close enough to its designated target slot.
    /// </summary>
    public bool IsNearTargetSlot()
    {
        if (_targetSlot == null) return false;

        float dist = GetDistanceToTarget();
        float threshold = Mathf.Max(_snapDistance, 140f);
        return dist <= threshold;
    }

    /// <summary>
    /// Snaps this element to the target slot and fires the OnSnapped event.
    /// </summary>
    public void SnapToTarget()
    {
        EnsureInitialized();

        _isSnapped = true;

        if (_targetSlot != null && _rectTransform != null)
        {
            _rectTransform.DOKill();

            if (_rectTransform.parent == _targetSlot.parent)
            {
                _rectTransform.anchoredPosition = _targetSlot.anchoredPosition;
            }
            else
            {
                _rectTransform.position = _targetSlot.position;
            }

            _rectTransform.localRotation = _targetSlot.localRotation;
            _rectTransform.localScale = _targetSlot.localScale;

            // Subtle tactile feedback punch
            _rectTransform.DOPunchScale(new Vector3(0.06f, 0.06f, 0f), 0.2f, 8, 1f);

            // Synchronize with target slot's UIDropSlot if present
            UIDropSlot dropSlot = _targetSlot.GetComponent<UIDropSlot>();
            if (dropSlot != null && (!dropSlot.IsOccupied || dropSlot.CurrentOccupant != this))
            {
                dropSlot.NotifyOccupied(this);
            }
        }

        if (_canvasGroup != null)
        {
            _canvasGroup.alpha = 1f;
            if (_lockOnSnap)
            {
                _canvasGroup.blocksRaycasts = false;
                _canvasGroup.interactable = false;
            }
            else
            {
                _canvasGroup.blocksRaycasts = true;
                _canvasGroup.interactable = true;
            }
        }

        if (_snapSound != null)
        {
            AudioSource.PlayClipAtPoint(_snapSound, Camera.main != null ? Camera.main.transform.position : Vector3.zero);
        }

        OnSnapped?.Invoke();
    }

    /// <summary>
    /// Restores or resets the snapped state without playing audio effects (used by the save system).
    /// </summary>
    public void SetSnappedState(bool snapped)
    {
        EnsureInitialized();
        if (snapped && _targetSlot != null && _rectTransform != null)
        {
            _isSnapped = true;

            if (_rectTransform.parent == _targetSlot.parent)
            {
                _rectTransform.anchoredPosition = _targetSlot.anchoredPosition;
            }
            else
            {
                _rectTransform.position = _targetSlot.position;
            }

            _rectTransform.localRotation = _targetSlot.localRotation;
            _rectTransform.localScale = _targetSlot.localScale;

            UIDropSlot dropSlot = _targetSlot.GetComponent<UIDropSlot>();
            if (dropSlot != null && !dropSlot.IsOccupied)
            {
                dropSlot.NotifyOccupied(this);
            }

            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 1f;
                if (_lockOnSnap)
                {
                    _canvasGroup.blocksRaycasts = false;
                    _canvasGroup.interactable = false;
                }
            }
        }
        else
        {
            ResetPosition();
        }
    }

    /// <summary>
    /// Resets the draggable back to its initial position.
    /// </summary>
    public void ResetPosition()
    {
        EnsureInitialized();
        _isSnapped = false;

        if (_targetSlot != null)
        {
            UIDropSlot dropSlot = _targetSlot.GetComponent<UIDropSlot>();
            if (dropSlot != null && dropSlot.CurrentOccupant == this)
            {
                dropSlot.ClearSlot();
            }
        }

        if (_canvasGroup != null)
        {
            _canvasGroup.alpha = 1f;
            _canvasGroup.blocksRaycasts = true;
            _canvasGroup.interactable = true;
        }
        if (_rectTransform != null)
        {
            _rectTransform.DOKill();
            _rectTransform.anchoredPosition = _startAnchoredPosition;
        }
    }
}

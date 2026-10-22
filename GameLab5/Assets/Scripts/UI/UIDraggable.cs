using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;

/* =========================================================================================================
 * UI DRAGGABLE (GENERAL DRAG-AND-DROP COMPONENT)
 * =========================================================================================================
 * General-purpose component that allows any UI element on a Canvas to be dragged with the mouse.
 * Can snap into a designated target slot or return to its original position if dropped elsewhere.
 * 
 * PURPOSE:
 * - Reusable across any UI puzzle, minigame, or inventory screen.
 * - Handles mouse dragging with Canvas scaling compensation.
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

    [Tooltip("Maximum distance in pixels to trigger snapping.")]
    [SerializeField] private float _snapDistance = 70f;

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

        // Bring to front
        _rectTransform.SetAsLastSibling();

        // Reduce transparency and let raycasts pass through during drag
        _canvasGroup.alpha = 0.8f;
        _canvasGroup.blocksRaycasts = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (_isSnapped && _lockOnSnap) return;

        float scaleFactor = _canvas != null ? _canvas.scaleFactor : 1f;
        _rectTransform.anchoredPosition += eventData.delta / scaleFactor;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (_isSnapped && _lockOnSnap) return;

        _canvasGroup.alpha = 1f;

        // Check if close enough to target slot
        if (_targetSlot != null && Vector2.Distance(_rectTransform.position, _targetSlot.position) <= _snapDistance)
        {
            SnapToTarget();
        }
        else
        {
            _canvasGroup.blocksRaycasts = true;
            _canvasGroup.interactable = true;
            // Return to starting position
            _rectTransform.anchoredPosition = _startAnchoredPosition;
        }
    }

    /// <summary>
    /// Snaps this element to the target slot and fires the OnSnapped event.
    /// </summary>
    public void SnapToTarget()
    {
        EnsureInitialized();
        if (_targetSlot != null && _rectTransform != null)
        {
            _rectTransform.position = _targetSlot.position;
        }
        _isSnapped = true;

        if (_lockOnSnap && _canvasGroup != null)
        {
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;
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
            _rectTransform.position = _targetSlot.position;
            _isSnapped = true;
            if (_lockOnSnap && _canvasGroup != null)
            {
                _canvasGroup.blocksRaycasts = false;
                _canvasGroup.interactable = false;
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
        if (_canvasGroup != null)
        {
            _canvasGroup.alpha = 1f;
            _canvasGroup.blocksRaycasts = true;
            _canvasGroup.interactable = true;
        }
        if (_rectTransform != null)
        {
            _rectTransform.anchoredPosition = _startAnchoredPosition;
        }
    }
}

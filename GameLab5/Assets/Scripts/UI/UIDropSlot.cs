using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;

/* =========================================================================================================
 * UI DROP SLOT (GENERAL DROP TARGET COMPONENT)
 * =========================================================================================================
 * General-purpose component representing a target slot where a UIDraggable can be dropped.
 * Implements IDropHandler from Unity's EventSystems.
 * 
 * PURPOSE:
 * - Attached to target slots or outlines in UI minigames.
 * - Automatically snaps any dragged UIDraggable dropped over it.
 * - Fires an event when an item is placed.
 * =========================================================================================================
 */
/// <summary>
/// Target drop slot on a Canvas that receives and snaps <see cref="UIDraggable"/> elements.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class UIDropSlot : MonoBehaviour, IDropHandler
{
    [Header("Slot Settings")]
    [Tooltip("If true, only allows one item to be placed in this slot.")]
    [SerializeField] private bool _singleItemOnly = true;

    [Tooltip("Optional specific draggable allowed in this slot. If unassigned, automatically finds the draggable whose TargetSlot is this slot.")]
    [SerializeField] private UIDraggable _acceptedDraggable;

    [Header("Events")]
    [Tooltip("Fired when a draggable item is dropped onto this slot.")]
    public UnityEvent<UIDraggable> OnItemDropped;

    // Runtime state
    private bool _isOccupied = false;
    private UIDraggable _currentOccupant;

    public bool IsOccupied => _isOccupied;
    public UIDraggable AcceptedDraggable { get => _acceptedDraggable; set => _acceptedDraggable = value; }
    public UIDraggable CurrentOccupant => _currentOccupant;

    private void Awake()
    {
        EnsureAcceptedDraggable();
        if (_acceptedDraggable != null)
        {
            _acceptedDraggable.TargetSlot = GetComponent<RectTransform>();
        }
    }

    private void Start()
    {
        if (_acceptedDraggable != null)
        {
            _acceptedDraggable.TargetSlot = GetComponent<RectTransform>();
        }
    }

    /// <summary>
    /// Automatically pairs with the UIDraggable configured to target this slot if not explicitly set.
    /// </summary>
    public void EnsureAcceptedDraggable()
    {
        if (_acceptedDraggable != null) return;

        RectTransform myRect = GetComponent<RectTransform>();
        Canvas parentCanvas = GetComponentInParent<Canvas>(true);
        if (parentCanvas != null && myRect != null)
        {
            var draggables = parentCanvas.GetComponentsInChildren<UIDraggable>(true);
            foreach (var d in draggables)
            {
                if (d != null && d.TargetSlot == myRect)
                {
                    _acceptedDraggable = d;
                    break;
                }
            }
        }
    }

    /// <summary>
    /// Validates whether a draggable is allowed to be placed in this slot.
    /// </summary>
    public bool IsAcceptedDraggable(UIDraggable draggable)
    {
        if (draggable == null) return false;
        if (_singleItemOnly && _isOccupied && _currentOccupant != draggable) return false;

        EnsureAcceptedDraggable();

        // 1. If an explicit accepted draggable is assigned, enforce it
        if (_acceptedDraggable != null)
        {
            return draggable == _acceptedDraggable;
        }

        // 2. If the draggable has a designated target slot, enforce that it matches this slot
        if (draggable.TargetSlot != null)
        {
            return draggable.TargetSlot == GetComponent<RectTransform>();
        }

        return true;
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (_singleItemOnly && _isOccupied) return;

        if (eventData.pointerDrag != null)
        {
            UIDraggable draggable = eventData.pointerDrag.GetComponent<UIDraggable>();
            if (draggable != null)
            {
                if (!IsAcceptedDraggable(draggable))
                {
                    // Rejected! This is not the piece meant for this slot.
                    return;
                }

                NotifyOccupied(draggable);
                draggable.SnapToTarget();
            }
        }
    }

    /// <summary>
    /// Marks this slot as occupied by the given draggable and fires the drop event.
    /// </summary>
    public void NotifyOccupied(UIDraggable draggable)
    {
        if (draggable == null) return;

        _currentOccupant = draggable;
        _isOccupied = true;
        draggable.TargetSlot = GetComponent<RectTransform>();
        OnItemDropped?.Invoke(draggable);
    }

    /// <summary>
    /// Clears the slot occupancy state.
    /// </summary>
    public void ClearSlot()
    {
        _isOccupied = false;
        _currentOccupant = null;
    }
}

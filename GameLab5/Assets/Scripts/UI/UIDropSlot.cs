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

    [Header("Events")]
    [Tooltip("Fired when a draggable item is dropped onto this slot.")]
    public UnityEvent<UIDraggable> OnItemDropped;

    // Runtime state
    private bool _isOccupied = false;
    private UIDraggable _currentOccupant;

    public bool IsOccupied => _isOccupied;

    public void OnDrop(PointerEventData eventData)
    {
        if (_singleItemOnly && _isOccupied) return;

        if (eventData.pointerDrag != null)
        {
            UIDraggable draggable = eventData.pointerDrag.GetComponent<UIDraggable>();
            if (draggable != null)
            {
                _currentOccupant = draggable;
                _isOccupied = true;

                draggable.TargetSlot = GetComponent<RectTransform>();
                draggable.SnapToTarget();

                OnItemDropped?.Invoke(draggable);
            }
        }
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

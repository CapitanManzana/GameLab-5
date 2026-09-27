using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

/// <summary>
/// Reusable component that allows any interactable object with a Collider
/// to be smoothly inspected and rotated with the mouse pointer.
/// Rotates only when the mouse is over the object (or actively dragging after starting on it).
/// </summary>
public class InteractableRotator : MonoBehaviour
{
    [Header("Rotation Feel")]
    [Tooltip("Sensitivity multiplier for mouse movement.")]
    [SerializeField] private float _rotationSpeed = 0.22f;

    [Tooltip("Smoothing interpolation speed (higher = snappier, lower = smoother).")]
    [SerializeField] private float _smoothSpeed = 14.0f;

    [Tooltip("Inverts horizontal rotation direction.")]
    [SerializeField] private bool _invertX = false;

    [Tooltip("Inverts vertical rotation direction.")]
    [SerializeField] private bool _invertY = false;

    [Header("Interaction Rules")]
    [Tooltip("If true, requires holding the mouse button to rotate. If false, rotates directly while hovering and moving.")]
    [SerializeField] private bool _requireClickToDrag = true;

    [Tooltip("If true, dragging continues even if the mouse temporarily slips off the object boundaries until the button is released.")]
    [SerializeField] private bool _keepDragWhileHolding = true;

    [Tooltip("Layers to consider for mouse hover detection.")]
    [SerializeField] private LayerMask _hoverLayers = ~0;

    [Header("Events")]
    public UnityEvent OnHoverEnter;
    public UnityEvent OnHoverExit;
    public UnityEvent OnDragStart;
    public UnityEvent OnDragEnd;

    // Runtime state
    private bool _isEnabled = false;
    private bool _isHovered = false;
    private bool _isDragging = false;
    private Quaternion _targetRotation;
    private Camera _cachedCamera;
    private Collider[] _colliders;

    #region Public Properties
    public bool IsEnabled => _isEnabled;
    public bool IsHovered => _isHovered;
    public bool IsDragging => _isDragging;
    public float RotationSpeed { get => _rotationSpeed; set => _rotationSpeed = value; }
    public float SmoothSpeed { get => _smoothSpeed; set => _smoothSpeed = value; }
    #endregion

    public Note Note
    {
        get => default;
        set
        {
        }
    }

    private void Awake()
    {
        _colliders = GetComponentsInChildren<Collider>(true);
        _targetRotation = transform.rotation;
    }

    private void Update()
    {
        if (!_isEnabled) return;

        Camera cam = GetActiveCamera();
        UpdateHoverState(cam);
        HandleInput(cam);
        ApplySmoothRotation();
    }

    /// <summary>
    /// Enables inspection rotation and syncs the current rotation as the starting point.
    /// </summary>
    /// <param name="cameraOverride">Optional camera reference to use for raycasting and relative axis calculation.</param>
    public void EnableRotation(Camera cameraOverride = null)
    {
        _cachedCamera = cameraOverride != null ? cameraOverride : Camera.main;
        _targetRotation = transform.rotation;
        _isHovered = false;
        _isDragging = false;
        _isEnabled = true;
    }

    /// <summary>
    /// Disables inspection rotation and halts ongoing drags.
    /// </summary>
    public void DisableRotation()
    {
        if (_isDragging)
        {
            _isDragging = false;
            OnDragEnd?.Invoke();
        }

        if (_isHovered)
        {
            _isHovered = false;
            OnHoverExit?.Invoke();
        }

        _isEnabled = false;
    }

    /// <summary>
    /// Resets target rotation to a specific world rotation or the current rotation.
    /// </summary>
    public void ResetTargetRotation(Quaternion? rotation = null)
    {
        _targetRotation = rotation ?? transform.rotation;
    }

    /// <summary>
    /// Forces refreshing cached colliders in case child colliders were enabled/disabled dynamically.
    /// </summary>
    public void RefreshColliders()
    {
        _colliders = GetComponentsInChildren<Collider>(true);
    }

    private Camera GetActiveCamera()
    {
        if (_cachedCamera == null)
        {
            _cachedCamera = Camera.main;
        }
        return _cachedCamera;
    }

    private void UpdateHoverState(Camera cam)
    {
        bool hoveredNow = CheckPointerOver(cam);

        if (hoveredNow != _isHovered)
        {
            _isHovered = hoveredNow;
            if (_isHovered)
            {
                OnHoverEnter?.Invoke();
            }
            else
            {
                OnHoverExit?.Invoke();
            }
        }
    }

    private bool CheckPointerOver(Camera cam)
    {
        if (cam == null) return false;

        Vector2 mousePos = GetPointerScreenPosition();
        Ray ray = cam.ScreenPointToRay(mousePos);

        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, _hoverLayers))
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform))
            {
                return true;
            }

            if (_colliders != null)
            {
                for (int i = 0; i < _colliders.Length; i++)
                {
                    if (_colliders[i] != null && hit.collider == _colliders[i])
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private void HandleInput(Camera cam)
    {
        bool isButtonPressed = IsMouseButtonDown();
        bool canRotate = false;

        if (_requireClickToDrag)
        {
            if (_isHovered && isButtonPressed && !_isDragging)
            {
                _isDragging = true;
                OnDragStart?.Invoke();
            }
            else if (!isButtonPressed && _isDragging)
            {
                _isDragging = false;
                OnDragEnd?.Invoke();
            }

            if (_isDragging)
            {
                // Can rotate if either keep-drag-while-holding is active or still hovered
                canRotate = _keepDragWhileHolding || _isHovered;
            }
        }
        else
        {
            // Pure hover mode: rotates whenever the cursor is over the object
            canRotate = _isHovered;
        }

        if (canRotate)
        {
            Vector2 delta = GetPointerDelta();
            if (delta.sqrMagnitude > 0.001f)
            {
                ProcessRotationDelta(delta, cam);
            }
        }
    }

    private void ProcessRotationDelta(Vector2 delta, Camera cam)
    {
        float dirX = _invertX ? 1f : -1f;
        float dirY = _invertY ? -1f : 1f;

        Vector3 camUp = cam != null ? cam.transform.up : Vector3.up;
        Vector3 camRight = cam != null ? cam.transform.right : Vector3.right;

        Quaternion deltaYaw = Quaternion.AngleAxis(delta.x * _rotationSpeed * dirX, camUp);
        Quaternion deltaPitch = Quaternion.AngleAxis(delta.y * _rotationSpeed * dirY, camRight);

        // Apply rotation relative to camera viewing space
        _targetRotation = deltaYaw * deltaPitch * _targetRotation;
    }

    private void ApplySmoothRotation()
    {
        transform.rotation = Quaternion.Slerp(transform.rotation, _targetRotation, Time.deltaTime * _smoothSpeed);
    }

    private Vector2 GetPointerScreenPosition()
    {
        if (Mouse.current != null)
        {
            return Mouse.current.position.ReadValue();
        }
        return Input.mousePosition;
    }

    private Vector2 GetPointerDelta()
    {
        if (Mouse.current != null)
        {
            return Mouse.current.delta.ReadValue();
        }
        return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
    }

    private bool IsMouseButtonDown()
    {
        if (Mouse.current != null)
        {
            return Mouse.current.leftButton.isPressed;
        }
        return Input.GetMouseButton(0);
    }
}

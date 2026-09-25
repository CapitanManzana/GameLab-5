using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using TMPro;

/// <summary>
/// First-person exploration controller tailored for narrative adventure games (e.g. What Remains of Edith Finch).
/// Emphasizes smooth, immersive movement, deliberate pacing, camera inspection, and contextual interactions.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Reference to the character controller component.")]
    [SerializeField] private CharacterController _characterController;

    [Tooltip("Camera transform or parent pivot used for pitch rotation, head bob, and inspection raycasts.")]
    [SerializeField] private Transform _cameraHolder;

    [Header("Movement Speeds")]
    [Tooltip("Default narrative walking speed.")]
    [SerializeField] private float _walkSpeed = 2.8f;

    [Tooltip("Gentle brisk walking/jogging speed (not an arcade sprint).")]
    [SerializeField] private float _sprintSpeed = 4.5f;

    [Tooltip("Movement speed while crouching.")]
    [SerializeField] private float _crouchSpeed = 1.6f;

    [Tooltip("How fast the character accelerates towards target movement speed.")]
    [SerializeField] private float _acceleration = 8.0f;

    [Header("Physics & Jumping")]
    [Tooltip("Custom gravity value for grounded narrative feel.")]
    [SerializeField] private float _gravity = -16.0f;

    [Tooltip("Modest hop height suitable for exploration games.")]
    [SerializeField] private float _jumpHeight = 0.8f;

    [Header("Camera Look")]
    [Tooltip("Mouse sensitivity multiplier.")]
    [SerializeField] private float _mouseSensitivity = 0.15f;

    [Tooltip("Maximum upwards vertical look angle (degrees).")]
    [SerializeField] private float _maxLookAngle = 80.0f;

    [Tooltip("Maximum downwards vertical look angle (degrees).")]
    [SerializeField] private float _minLookAngle = -80.0f;

    [Tooltip("Smooth camera look interpolation for a cinematic feel.")]
    [SerializeField] private bool _enableCameraSmoothing = true;

    [Tooltip("Camera interpolation speed when smoothing is enabled.")]
    [SerializeField] private float _cameraSmoothingSpeed = 25.0f;

    [Header("Crouch Configuration")]
    [Tooltip("Standing height for the CharacterController.")]
    [SerializeField] private float _standingHeight = 1.8f;

    [Tooltip("Crouching height for the CharacterController.")]
    [SerializeField] private float _crouchingHeight = 1.1f;

    [Tooltip("Speed of the smooth transition between standing and crouching.")]
    [SerializeField] private float _crouchTransitionSpeed = 7.0f;

    [Tooltip("Standing local camera position.")]
    [SerializeField] private Vector3 _standingCameraPosition = new Vector3(0f, 1.6f, 0f);

    [Tooltip("Crouching local camera position.")]
    [SerializeField] private Vector3 _crouchingCameraPosition = new Vector3(0f, 0.95f, 0f);

    [Header("Head Bobbing (Atmospheric Immersion)")]
    [Tooltip("Enables subtle head bobbing when walking.")]
    [SerializeField] private bool _enableHeadBob = true;

    [Tooltip("Frequency of the footstep head bob.")]
    [SerializeField] private float _bobFrequency = 1.6f;

    [Tooltip("Horizontal amplitude of the head bob.")]
    [SerializeField] private float _bobHorizontalAmplitude = 0.02f;

    [Tooltip("Vertical amplitude of the head bob.")]
    [SerializeField] private float _bobVerticalAmplitude = 0.035f;

    [Header("Interaction & Inspection")]
    [Tooltip("Maximum distance to inspect or interact with objects.")]
    [SerializeField] private float _interactionDistance = 2.4f;

    [Tooltip("The image used to mark the interaction")]
    [SerializeField] private Image _knob;
    [Tooltip("The text used for showing the promt text.")]
    [SerializeField] private TMP_Text _promptText;

    [Tooltip("Fade duration for interaction UI animations.")]
    [SerializeField] private float _uiFadeDuration = 0.3f;

    [Tooltip("LayerMask specifying which layers contain interactables.")]
    [SerializeField] private LayerMask _interactionLayers = ~0;
    [SerializeField] private Transform _handPosition;
    [SerializeField] private Transform _viewPosition;

    // Runtime state fields
    private Vector3 _horizontalVelocity;
    private float _verticalVelocity;
    private float _cameraPitch = 0f;
    private Vector2 _smoothedLookInput;
    private float _headBobTimer = 0f;
    private Vector3 _currentCameraBasePosition;
    private bool _isInteracting = false;
    private bool _isSubscribedToInput = false;

    #region Public Properties
    public bool IsGrounded { get; private set; }
    public bool IsMoving { get; private set; }
    public bool IsSprinting { get; private set; }
    public bool IsCrouching { get; private set; }
    public float CurrentSpeed { get; private set; }
    public bool IsInteracting => _isInteracting;
    public IInteractable CurrentInteractable { get; private set; }

    #endregion

    private void Awake()
    {
        if (_characterController == null)
        {
            _characterController = GetComponent<CharacterController>();
        }

        if (_cameraHolder == null && Camera.main != null)
        {
            _cameraHolder = Camera.main.transform;
        }

        _currentCameraBasePosition = _standingCameraPosition;
    }

    private void OnEnable()
    {
        SubscribeToInputEvents();
    }

    private void Start()
    {
        // Lock and hide cursor for first-person immersion
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Initialize interaction UI to transparent
        if (_knob != null)
        {
            Color knobColor = _knob.color;
            knobColor.a = 0f;
            _knob.color = knobColor;
        }

        if (_promptText != null)
        {
            Color textColor = _promptText.color;
            textColor.a = 0f;
            _promptText.color = textColor;
        }

        SubscribeToInputEvents();
    }

    private void OnDisable()
    {
        UnsubscribeFromInputEvents();
    }

    private void Update()
    {
        if (InputManager.Instance == null) return;

        UpdateGroundedState();
        HandleCameraLook();
        HandleCrouch();
        HandleMovement();
        HandleHeadBob();
        HandleInteraction();
    }

    #region Public Methods

    public Vector3 GetCameraForward()
    {
        return _cameraHolder.forward;
    }

    public Transform GetViewTransform()
    {
        return _viewPosition;
    }

    /// <summary>
    /// Immediately halts all player momentum, velocities, and camera bobbing (useful when entering inspection/cutscenes).
    /// </summary>
    public void StopMovement()
    {
        _horizontalVelocity = Vector3.zero;
        _verticalVelocity = 0f;
        _smoothedLookInput = Vector2.zero;
        IsMoving = false;
        IsSprinting = false;
        CurrentSpeed = 0f;
        if (_cameraHolder != null)
        {
            _cameraHolder.localPosition = _currentCameraBasePosition;
        }
    }

    #endregion

    /// <summary>
    /// Checks grounded state and prevents infinite downward velocity accumulation.
    /// </summary>
    private void UpdateGroundedState()
    {
        IsGrounded = _characterController.isGrounded;

        if (IsGrounded && _verticalVelocity < 0.0f)
        {
            // Small downward force to stay glued to uneven floors / slopes
            _verticalVelocity = -2.0f;
        }
    }

    /// <summary>
    /// Handles first-person camera rotation with smooth cinematic interpolation and pitch clamping.
    /// </summary>
    private void HandleCameraLook()
    {
        if (_cameraHolder == null) return;

        if (_isInteracting)
        {
            _smoothedLookInput = Vector2.zero;
            return;
        }

        Vector2 rawLook = InputManager.Instance.LookInput * _mouseSensitivity;

        if (_enableCameraSmoothing)
        {
            _smoothedLookInput = Vector2.Lerp(_smoothedLookInput, rawLook, _cameraSmoothingSpeed * Time.deltaTime);
        }
        else
        {
            _smoothedLookInput = rawLook;
        }

        // Horizontal rotation turns the character body
        transform.Rotate(Vector3.up * _smoothedLookInput.x);

        // Vertical rotation tilts the camera holder
        _cameraPitch -= _smoothedLookInput.y;
        _cameraPitch = Mathf.Clamp(_cameraPitch, _minLookAngle, _maxLookAngle);

        _cameraHolder.localRotation = Quaternion.Euler(_cameraPitch, 0f, 0f);
    }

    /// <summary>
    /// Computes smooth acceleration, gentle sprinting, jumping, and gravity.
    /// </summary>
    private void HandleMovement()
    {
        if (_isInteracting)
        {
            _horizontalVelocity = Vector3.zero;
            IsMoving = false;
            CurrentSpeed = 0f;
            return;
        }

        Vector2 input = InputManager.Instance.MoveInput;
        Vector3 moveDirection = (transform.forward * input.y + transform.right * input.x).normalized;

        IsMoving = input.sqrMagnitude > 0.01f;
        IsCrouching = InputManager.Instance.IsCrouching;
        IsSprinting = InputManager.Instance.IsSprinting && IsMoving && !IsCrouching;

        // Determine target speed based on current movement mode
        float targetSpeed = _walkSpeed;
        if (IsCrouching)
        {
            targetSpeed = _crouchSpeed;
        }
        else if (IsSprinting)
        {
            targetSpeed = _sprintSpeed;
        }

        Vector3 targetVelocity = moveDirection * targetSpeed;
        _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, targetVelocity, _acceleration * Time.deltaTime);

        // Handle Jump
        //if (InputManager.Instance.JumpTriggered && IsGrounded && !IsCrouching)
        //{
        //    _verticalVelocity = Mathf.Sqrt(_jumpHeight * -2.0f * _gravity);
        //}

        // Apply gravity
        _verticalVelocity += _gravity * Time.deltaTime;

        // Combine horizontal movement and vertical gravity/jump
        Vector3 finalMovement = _horizontalVelocity + Vector3.up * _verticalVelocity;
        _characterController.Move(finalMovement * Time.deltaTime);

        CurrentSpeed = _horizontalVelocity.magnitude;
    }

    /// <summary>
    /// Smoothly transitions the CharacterController height, center, and camera position between standing and crouching.
    /// </summary>
    private void HandleCrouch()
    {
        float targetHeight = IsCrouching ? _crouchingHeight : _standingHeight;
        Vector3 targetCameraPosition = IsCrouching ? _crouchingCameraPosition : _standingCameraPosition;

        // Smooth controller height
        float currentHeight = Mathf.Lerp(_characterController.height, targetHeight, _crouchTransitionSpeed * Time.deltaTime);
        _characterController.height = currentHeight;
        _characterController.center = new Vector3(0f, currentHeight * 0.5f, 0f);

        // Smooth base camera position
        _currentCameraBasePosition = Vector3.Lerp(_currentCameraBasePosition, targetCameraPosition, _crouchTransitionSpeed * Time.deltaTime);
    }

    /// <summary>
    /// Adds a gentle, realistic head bob to enhance exploration immersion.
    /// </summary>
    private void HandleHeadBob()
    {
        if (_cameraHolder == null) return;

        if (_isInteracting)
        {
            _headBobTimer = 0f;
            _cameraHolder.localPosition = _currentCameraBasePosition;
            return;
        }

        if (!_enableHeadBob || !IsGrounded || !IsMoving)
        {
            _headBobTimer = 0f;
            _cameraHolder.localPosition = Vector3.Lerp(_cameraHolder.localPosition, _currentCameraBasePosition, 5.0f * Time.deltaTime);
            return;
        }

        // Advance bob cycle based on character speed
        float speedFactor = IsSprinting ? 1.35f : (IsCrouching ? 0.75f : 1.0f);
        _headBobTimer += Time.deltaTime * _bobFrequency * speedFactor * 3.5f;

        float horizontalBob = Mathf.Cos(_headBobTimer) * _bobHorizontalAmplitude;
        float verticalBob = Mathf.Sin(_headBobTimer * 2f) * _bobVerticalAmplitude;

        Vector3 bobOffset = new Vector3(horizontalBob, verticalBob, 0f);
        _cameraHolder.localPosition = _currentCameraBasePosition + bobOffset;
    }

    /// <summary>
    /// WHAT IT DOES:
    /// - Casts a continuous forward raycast from the camera center to detect objects implementing IInteractable.
    /// - Manages UI visual feedback: smoothly fades the interaction knob and prompt text IN or OUT when the player's crosshair enters or leaves an object.
    /// 
    /// WHEN IT EXECUTES:
    /// - Called EVERY FRAME inside Update(), but ONLY while NOT actively interacting (_isInteracting == false).
    /// - Does NOT execute interaction logic itself; it only tracks what object the player is currently aiming at.
    /// </summary>
    private void HandleInteraction()
    {
        if (_cameraHolder == null || _isInteracting) return;

        Ray ray = new Ray(_cameraHolder.position, _cameraHolder.forward);
        IInteractable detectedInteractable = null;

        if (Physics.Raycast(ray, out RaycastHit hit, _interactionDistance, _interactionLayers))
        {
            detectedInteractable = hit.collider.GetComponentInParent<IInteractable>();
        }

        // Only trigger animations when the focused object changes
        if (detectedInteractable != CurrentInteractable)
        {
            CurrentInteractable = detectedInteractable;

            if (CurrentInteractable != null)
            {
                ShowInteractionUI(CurrentInteractable.PromptMessage);
            }
            else
            {
                HideInteractionUI();
            }
        }
    }

    #region Input Event Handlers
    private void SubscribeToInputEvents()
    {
        if (_isSubscribedToInput || InputManager.Instance == null) return;

        InputManager.Instance.OnInteractPerformed += HandleInteractTriggered;
        InputManager.Instance.OnExitInteractPerformed += HandleExitInteractTriggered;
        _isSubscribedToInput = true;
    }

    private void UnsubscribeFromInputEvents()
    {
        if (!_isSubscribedToInput || InputManager.Instance == null) return;

        InputManager.Instance.OnInteractPerformed -= HandleInteractTriggered;
        InputManager.Instance.OnExitInteractPerformed -= HandleExitInteractTriggered;
        _isSubscribedToInput = false;
    }

    /// <summary>
    /// WHAT IT DOES:
    /// - Initiates the interaction/examination mode with the currently targeted object.
    /// - Freezes player movement, unlocks the mouse cursor for UI/inspection, hides prompt UI, and invokes OnInteract(this) on the interactable.
    /// 
    /// WHEN IT EXECUTES:
    /// - Triggered REACTIVELY (event-driven) the exact moment the player presses the Interact button (e.g., 'E' on keyboard, 'X' on gamepad).
    /// - Only proceeds if the player is not already interacting (_isInteracting == false) AND is aiming at a valid object (CurrentInteractable != null).
    /// </summary>
    private void HandleInteractTriggered()
    {
        if (!_isInteracting && CurrentInteractable != null)
        {
            StopMovement();
            _isInteracting = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            IInteractable interactable = CurrentInteractable;
            HideInteractionUI();
            interactable.OnInteract(this);
        }
    }

    /// <summary>
    /// WHAT IT DOES:
    /// - Exits the current interaction/examination mode (e.g., closes a note, puts down an inspected object).
    /// - Re-locks and hides the mouse cursor, restores first-person exploration control, and invokes OnExitInteract() on the interactable.
    /// 
    /// WHEN IT EXECUTES:
    /// - Triggered REACTIVELY (event-driven) the exact moment the player presses the Exit/Cancel button (e.g., Escape, right-click, or 'B' on gamepad).
    /// - Only proceeds if the player is currently in an active interaction state (_isInteracting == true).
    /// </summary>
    private void HandleExitInteractTriggered()
    {
        if (_isInteracting)
        {
            _isInteracting = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            IInteractable interactable = CurrentInteractable;
            CurrentInteractable = null;
            interactable?.OnExitInteract();
        }
    }
    #endregion

    /// <summary>
    /// Smoothly fades in the interaction knob and prompt text.
    /// </summary>
    private void ShowInteractionUI(string promptMessage)
    {
        if (_promptText != null)
        {
            _promptText.text = promptMessage;
            _promptText.DOKill();
            _promptText.DOFade(1f, _uiFadeDuration).SetEase(Ease.OutSine);
        }

        if (_knob != null)
        {
            _knob.DOKill();
            _knob.DOFade(1f, _uiFadeDuration).SetEase(Ease.OutSine);
        }
    }

    /// <summary>
    /// Smoothly fades out the interaction knob and prompt text.
    /// </summary>
    private void HideInteractionUI()
    {
        if (_promptText != null)
        {
            _promptText.DOKill();
            _promptText.DOFade(0f, _uiFadeDuration).SetEase(Ease.OutSine);
        }

        if (_knob != null)
        {
            _knob.DOKill();
            _knob.DOFade(0f, _uiFadeDuration).SetEase(Ease.OutSine);
        }
    }

    private void OnDestroy()
    {
        UnsubscribeFromInputEvents();
        _promptText?.DOKill();
        _knob?.DOKill();
    }

    private void OnDrawGizmosSelected()
    {
        if (_cameraHolder != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawRay(_cameraHolder.position, _cameraHolder.forward * _interactionDistance);
        }

        if (_handPosition != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(_handPosition.position, 0.2f);
        }

        if (_viewPosition != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(_viewPosition.position, 0.2f);
        }
    }
}

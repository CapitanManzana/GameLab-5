using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// First-person exploration controller tailored for narrative adventure games (e.g. What Remains of Edith Finch).
/// Emphasizes smooth, immersive movement, deliberate pacing, camera inspection, and contextual interactions.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour, ISaveable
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
    [SerializeField] private float _acceleration = 14.0f;

    [Tooltip("How fast the character comes to a stop when releasing movement keys. Higher values eliminate sliding.")]
    [SerializeField] private float _deceleration = 28.0f;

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

    [Tooltip("SphereCast radius used for forgiving volumetric detection of small interactables.")]
    [SerializeField] private float _interactionRadius = 0.2f;

    [Tooltip("The image used to mark the interaction")]
    [SerializeField] private Image _knob;
    [Tooltip("The text used for showing the promt text.")]
    [SerializeField] private TMP_Text _promptText;
    [SerializeField] private UnityEngine.Localization.Components.LocalizeStringEvent _promptLocalizeEvent;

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
    private int _interactionStartFrame = -1;
    private int _interactionExitFrame = -1;

    #region Public Properties
    public bool IsGrounded { get; private set; }
    public bool IsMoving { get; private set; }
    public bool IsSprinting { get; private set; }
    public bool IsCrouching { get; private set; }
    public float CurrentSpeed { get; private set; }
    public bool IsInteracting => _isInteracting;
    public bool WasInteractionExitedThisFrame => Time.frameCount == _interactionExitFrame;
    public IInteractable CurrentInteractable { get; private set; }
    public static PlayerController Instance { get; private set; }

    #endregion

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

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
        UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocaleChanged += OnSelectedLocaleChanged;
    }

    private void Start()
    {
        // Lock and hide cursor for first-person immersion
        CursorHelper.LockCursor(fromUserGesture: false);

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
        UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocaleChanged -= OnSelectedLocaleChanged;
    }

    private void OnSelectedLocaleChanged(UnityEngine.Localization.Locale locale)
    {
        if (_promptLocalizeEvent != null && (_promptText != null && _promptText.color.a > 0.05f || CurrentInteractable != null))
        {
            RefreshPromptStringImmediate();
        }
    }

    private void RefreshPromptStringImmediate()
    {
        if (_promptLocalizeEvent == null) return;
        _promptLocalizeEvent.RefreshString();

        try
        {
            var handle = _promptLocalizeEvent.StringReference.GetLocalizedStringAsync();
            if (!handle.IsValid()) return;

            if (handle.IsDone)
            {
                if (_promptText != null && !string.IsNullOrEmpty(handle.Result))
                {
                    _promptText.text = handle.Result;
                }
            }
            else
            {
                handle.Completed += op =>
                {
                    if (_promptText != null && op.IsValid() && !string.IsNullOrEmpty(op.Result))
                    {
                        _promptText.text = op.Result;
                    }
                };
            }
        }
        catch
        {
            // Fallback gracefully if async handle cannot be resolved immediately
        }
    }

    private void Update()
    {
        if (InputManager.Instance == null) return;

        // If the book, escape menu, modal UI, or a dialogue is active, freeze player movement and camera look completely
        if ((UIManager.Instance != null && (UIManager.Instance.IsBookOpen || UIManager.Instance.IsEscapeMenuOpen)) ||
            (DialogController.Instance != null && DialogController.Instance.IsTalking))
        {
            _smoothedLookInput = Vector2.zero;
            _horizontalVelocity = Vector3.zero;
            _verticalVelocity = 0f;
            IsMoving = false;
            IsSprinting = false;
            CurrentSpeed = 0f;

            if (CurrentInteractable != null)
            {
                CurrentInteractable = null;
                HideInteractionUI();
            }
            return;
        }

        UpdateGroundedState();
        HandleCursorLockState();
        HandleCameraLook();
        HandleCrouch();
        HandleMovement();
        HandleHeadBob();
        HandleInteraction();
    }

    /// <summary>
    /// Manages cursor locking for WebGL and desktop builds.
    /// Re-locks the cursor upon mouse click during first-person exploration,
    /// which satisfies browser Pointer Lock security requirements in WebGL iframes (e.g. itch.io).
    /// </summary>
    private void HandleCursorLockState()
    {
        if (_isInteracting) return;
        if (UIManager.Instance != null && (UIManager.Instance.IsBookOpen || UIManager.Instance.IsEscapeMenuOpen)) return;
        if (UIManager.Instance != null && UIManager.Instance.InformPopup != null && UIManager.Instance.InformPopup.IsOpen) return;

        if (Cursor.lockState != CursorLockMode.Locked)
        {
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
            {
                CursorHelper.LockCursor(fromUserGesture: true);
            }
#else
            if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
            {
                CursorHelper.LockCursor(fromUserGesture: true);
            }
#endif
        }
    }

    #region Public Methods

    public void SetReferences(Image knob, TMP_Text promt)
    {
        _knob = knob;
        _promptText = promt;
        EnsurePromptLocalizeEvent();
    }

    private bool _hasSubscribedPromptLse = false;

    private void EnsurePromptLocalizeEvent()
    {
        if (_promptText == null) return;

        if (_promptLocalizeEvent == null)
        {
            _promptLocalizeEvent = _promptText.GetComponent<UnityEngine.Localization.Components.LocalizeStringEvent>();
            if (_promptLocalizeEvent == null)
            {
                _promptLocalizeEvent = _promptText.gameObject.AddComponent<UnityEngine.Localization.Components.LocalizeStringEvent>();
            }
        }

        if (!_hasSubscribedPromptLse && _promptLocalizeEvent != null)
        {
            _promptLocalizeEvent.OnUpdateString.AddListener(OnPromptStringUpdated);
            _hasSubscribedPromptLse = true;
        }
    }

    private void OnPromptStringUpdated(string localizedText)
    {
        if (_promptText != null && !string.IsNullOrEmpty(localizedText))
        {
            _promptText.text = localizedText;
        }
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

        // Stop camera rotation during inspection, when book is open, or when cursor is unlocked (e.g. menus/browser focus)
        if (_isInteracting || Cursor.lockState != CursorLockMode.Locked || (UIManager.Instance != null && UIManager.Instance.IsBookOpen))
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
        float currentRate = IsMoving ? _acceleration : _deceleration;
        _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, targetVelocity, currentRate * Time.deltaTime);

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
    /// - Casts a continuous forward raycast and volumetric spherecast from the camera center to detect objects implementing IInteractable.
    /// - Prioritizes direct center aim, falling back to a volumetric SphereCast for forgiving detection of thin or small items (e.g., notes, keys).
    /// - Manages UI visual feedback: smoothly fades the interaction knob and prompt text IN or OUT when the player's crosshair enters or leaves an object.
    /// 
    /// WHEN IT EXECUTES:
    /// - Called EVERY FRAME inside Update(), but ONLY while NOT actively interacting (_isInteracting == false).
    /// - Does NOT execute interaction logic itself; it only tracks what object the player is currently aiming at.
    /// </summary>
    private void HandleInteraction()
    {
        if (_isInteracting) return;

        // Obtain ray originating from the exact screen center of the active camera (or fallback to camera holder)
        Ray ray;
        if (Camera.main != null)
        {
            ray = Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        }
        else if (_cameraHolder != null)
        {
            ray = new Ray(_cameraHolder.position, _cameraHolder.forward);
        }
        else
        {
            return;
        }

        IInteractable detectedInteractable = null;

        // Stage 1: Direct precision raycast (bullseye check)
        if (Physics.Raycast(ray, out RaycastHit hit, _interactionDistance, _interactionLayers, QueryTriggerInteraction.Collide))
        {
            detectedInteractable = ResolveInteractable(hit.collider);
        }

        // Stage 2: Volumetric fallback (SphereCast) for forgiving detection on small/thin colliders (notes, keys)
        if (detectedInteractable == null && _interactionRadius > 0f)
        {
            RaycastHit[] hits = Physics.SphereCastAll(ray, _interactionRadius, _interactionDistance, _interactionLayers, QueryTriggerInteraction.Collide);
            if (hits.Length > 0)
            {
                float bestScore = float.MaxValue;

                for (int i = 0; i < hits.Length; i++)
                {
                    RaycastHit candidateHit = hits[i];
                    if (candidateHit.collider == null) continue;

                    IInteractable candidate = ResolveInteractable(candidateHit.collider);
                    if (candidate == null) continue;

                    // Ensure solid environmental geometry (walls, large obstacles) does not occlude the interactable
                    Vector3 targetPoint = candidateHit.point != Vector3.zero ? candidateHit.point : candidateHit.collider.bounds.center;
                    Vector3 directionToTarget = targetPoint - ray.origin;
                    float distanceToTarget = directionToTarget.magnitude;

                    if (distanceToTarget > 0.05f)
                    {
                        if (Physics.Raycast(ray.origin, directionToTarget.normalized, out RaycastHit occluderHit, distanceToTarget - 0.05f, ~_interactionLayers, QueryTriggerInteraction.Ignore))
                        {
                            // Target is completely behind an environmental wall or solid obstacle
                            continue;
                        }
                    }

                    // Score candidate: favor objects aligned with screen center, with slight distance weighting
                    Vector3 dirFromOrigin = (candidateHit.collider.bounds.center - ray.origin).normalized;
                    float angleFromCrosshair = Vector3.Angle(ray.direction, dirFromOrigin);
                    float score = angleFromCrosshair + (candidateHit.distance * 1.5f);

                    if (score < bestScore)
                    {
                        bestScore = score;
                        detectedInteractable = candidate;
                    }
                }
            }
        }

        // Only trigger animations when the focused object changes
        if (detectedInteractable != CurrentInteractable)
        {
            CurrentInteractable = detectedInteractable;

            if (CurrentInteractable != null)
            {
                ShowInteractionUI(CurrentInteractable);
            }
            else
            {
                HideInteractionUI();
            }
        }
    }

    private static IInteractable ResolveInteractable(Collider collider)
    {
        if (collider == null) return null;

        IInteractable[] interactables = collider.GetComponentsInParent<IInteractable>();
        if (interactables == null || interactables.Length == 0) return null;

        // 1. Prefer any non-DialogTrigger interactable (Puzzle, PuzzlePickableObject, Note, PickUpable)
        for (int i = 0; i < interactables.Length; i++)
        {
            if (interactables[i] != null && !(interactables[i] is DialogTrigger))
            {
                return interactables[i];
            }
        }

        // 2. Otherwise, only return a DialogTrigger if it is in Character mode
        for (int i = 0; i < interactables.Length; i++)
        {
            if (interactables[i] is DialogTrigger dialogTrigger && dialogTrigger.TriggerMode == DialogTriggerMode.Character)
            {
                return dialogTrigger;
            }
        }

        return null;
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
    /// - Checks whether the focused object requires entering an inspection state (FreezePlayer == true).
    /// - If FreezePlayer is true (e.g. examining a note): stops movement, locks interaction mode, and unlocks cursor.
    /// - If FreezePlayer is false (e.g. picking up an item, switches): triggers interaction immediately without freezing the player.
    /// 
    /// WHEN IT EXECUTES:
    /// - Triggered REACTIVELY (event-driven) the exact moment the player presses the Interact button ('E').
    /// - Only proceeds if the player is not already in an active examination state and is aiming at an interactable.
    /// </summary>
    private void HandleInteractTriggered()
    {
        if (DialogController.Instance != null && DialogController.Instance.IsTalking) return;

        if (!_isInteracting && CurrentInteractable != null)
        {
            _interactionStartFrame = Time.frameCount;
            IInteractable interactable = CurrentInteractable;

            bool shouldFreeze = interactable.FreezePlayer && !(interactable is Puzzle p && p.IsSolved);
            if (shouldFreeze)
            {
                StopMovement();
                _isInteracting = true;
                CursorHelper.UnlockCursor();
            }
            else
            {
                // Non-freezing interactions (pickups, switches, or already solved puzzles) do not lock the player
                CurrentInteractable = null;
            }

            HideInteractionUI();
            interactable.OnInteract(this);

            // Safety net: if a Puzzle was expected to freeze the player but aborted entering interaction
            // (e.g., solved or missing requirements), restore exploration state immediately to prevent softlocks.
            if (shouldFreeze && interactable is Puzzle puzzle && puzzle.CurrentPlayer == null)
            {
                _isInteracting = false;
                CurrentInteractable = null;
                CursorHelper.LockCursor(fromUserGesture: true);
            }
        }
    }

    /// <summary>
    /// WHAT IT DOES:
    /// - Exits the current interaction/examination mode (e.g., closes a note, puts down an inspected object).
    /// - Re-locks and hides the mouse cursor, restores first-person exploration control, and invokes OnExitInteract() on the interactable.
    /// 
    /// WHEN IT EXECUTES:
    /// - Triggered REACTIVELY (event-driven) the exact moment the player presses the Exit/Cancel button (e.g., E, Escape, right-click, or 'B' on gamepad).
    /// - Only proceeds if the player is currently in an active interaction state (_isInteracting == true).
    /// </summary>
    private void HandleExitInteractTriggered()
    {
        if (DialogController.Instance != null && DialogController.Instance.IsTalking) return;

        if (_isInteracting)
        {
            // Prevent exiting in the exact same frame as entering the interaction
            if (Time.frameCount == _interactionStartFrame) return;

            _interactionExitFrame = Time.frameCount;
            _isInteracting = false;
            CursorHelper.LockCursor(fromUserGesture: true);
            IInteractable interactable = CurrentInteractable;
            CurrentInteractable = null;
            interactable?.OnExitInteract();
        }
    }

    /// <summary>
    /// Forces the player to exit the current interaction state programmatically.
    /// Useful for puzzle completion or UI exit buttons.
    /// </summary>
    public void ForceExitInteraction()
    {
        if (_isInteracting)
        {
            _interactionExitFrame = Time.frameCount;
            _isInteracting = false;
            CursorHelper.LockCursor(fromUserGesture: true);
            IInteractable interactable = CurrentInteractable;
            CurrentInteractable = null;
            interactable?.OnExitInteract();
        }
    }
    #endregion

    /// <summary>
    /// Smoothly fades in the interaction knob and prompt text, localizing via LocalizeStringEvent.
    /// </summary>
    private void ShowInteractionUI(IInteractable interactable)
    {
        if (interactable == null) return;

        EnsurePromptLocalizeEvent();

        // 1. Check if the interactable's GameObject has a LocalizeStringEvent component attached directly
        UnityEngine.Localization.Components.LocalizeStringEvent targetLse = null;
        if (interactable is MonoBehaviour mb && mb != null)
        {
            targetLse = mb.GetComponent<UnityEngine.Localization.Components.LocalizeStringEvent>();
        }

        if (interactable.LocalizedPrompt != null && !interactable.LocalizedPrompt.IsEmpty && _promptLocalizeEvent != null)
        {
            _promptLocalizeEvent.StringReference = interactable.LocalizedPrompt;
            RefreshPromptStringImmediate();
        }
        else if (targetLse != null && !targetLse.StringReference.IsEmpty && _promptLocalizeEvent != null)
        {
            _promptLocalizeEvent.StringReference = targetLse.StringReference;
            RefreshPromptStringImmediate();
        }
        else
        {
            string key = ResolvePromptKey(interactable.PromptMessage);
            if (!string.IsNullOrEmpty(key) && _promptLocalizeEvent != null)
            {
                _promptLocalizeEvent.StringReference.SetReference("UI", key);
                RefreshPromptStringImmediate();
            }
            else if (_promptText != null)
            {
                if (_promptLocalizeEvent != null)
                {
                    _promptLocalizeEvent.StringReference.TableReference = "";
                    _promptLocalizeEvent.StringReference.TableEntryReference = "";
                }
                _promptText.text = interactable.PromptMessage;
            }
        }

        if (_promptText != null)
        {
            _promptText.DOKill();
            _promptText.DOFade(1f, _uiFadeDuration).SetEase(Ease.OutSine);
        }

        if (_knob != null)
        {
            _knob.DOKill();
            _knob.DOFade(1f, _uiFadeDuration).SetEase(Ease.OutSine);
        }
    }

    private void ShowInteractionUI(string promptMessage)
    {
        EnsurePromptLocalizeEvent();

        string key = ResolvePromptKey(promptMessage);
        if (!string.IsNullOrEmpty(key) && _promptLocalizeEvent != null)
        {
            _promptLocalizeEvent.StringReference.SetReference("UI", key);
            RefreshPromptStringImmediate();
        }
        else if (_promptText != null)
        {
            if (_promptLocalizeEvent != null)
            {
                _promptLocalizeEvent.StringReference.TableReference = "";
                _promptLocalizeEvent.StringReference.TableEntryReference = "";
            }
            _promptText.text = promptMessage;
        }

        if (_promptText != null)
        {
            _promptText.DOKill();
            _promptText.DOFade(1f, _uiFadeDuration).SetEase(Ease.OutSine);
        }

        if (_knob != null)
        {
            _knob.DOKill();
            _knob.DOFade(1f, _uiFadeDuration).SetEase(Ease.OutSine);
        }
    }

    private static string ResolvePromptKey(string message)
    {
        if (string.IsNullOrEmpty(message)) return null;
        string lower = message.Trim().ToLowerInvariant();

        if (lower == "talk" || lower == "hablar" || lower == "snakk") return "prompt.talk";
        if (lower == "pick up" || lower == "recoger" || lower == "plukk opp") return "prompt.pickup";
        if (lower == "examine note" || lower == "examinar nota" || lower == "undersøk notat") return "prompt.examine_note";
        if (lower == "interact with puzzle" || lower == "examinar puzle" || lower == "undersøk gåte") return "prompt.puzzle_interact";
        if (lower == "puzzle solved" || lower == "puzle resuelto" || lower == "gåte løst") return "prompt.puzzle_solved";
        if (lower == "go to" || lower == "ir a" || lower == "gå til") return "prompt.goto";
        if (lower == "exit dormitory" || lower == "salir del dormitorio" || lower == "forlat sovesalen") return "prompt.exit_dormitory";
        if (lower == "go to dormitory" || lower == "ir al dormitorio" || lower == "gå til sovesalen") return "prompt.goto_dormitory";
        if (lower == "pick up collar" || lower == "recoger cuello" || lower == "plukk opp krage") return "prompt.pickup_collar";
        if (lower == "pick up dress" || lower == "recoger vestido" || lower == "plukk opp kjole") return "prompt.pickup_dress";
        if (lower == "pick up sleeve" || lower == "recoger manga" || lower == "plukk opp erme") return "prompt.pickup_sleeve";
        if (lower == "interact" || lower == "interactuar" || lower == "samhandle") return "prompt.interact";

        return null;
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
        if (Instance == this)
        {
            Instance = null;
        }

        UnsubscribeFromInputEvents();
        if (_hasSubscribedPromptLse && _promptLocalizeEvent != null)
        {
            _promptLocalizeEvent.OnUpdateString.RemoveListener(OnPromptStringUpdated);
            _hasSubscribedPromptLse = false;
        }
        _promptText?.DOKill();
        _knob?.DOKill();
    }

    private void OnDrawGizmosSelected()
    {
        Transform originTransform = Camera.main != null ? Camera.main.transform : _cameraHolder;
        if (originTransform != null)
        {
            Gizmos.color = Color.cyan;
            Vector3 startPos = originTransform.position;
            Vector3 endPos = startPos + originTransform.forward * _interactionDistance;
            Gizmos.DrawRay(startPos, originTransform.forward * _interactionDistance);

            if (_interactionRadius > 0f)
            {
                Gizmos.color = new Color(0f, 0.85f, 1f, 0.35f);
                Gizmos.DrawWireSphere(endPos, _interactionRadius);
            }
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

    #region ISaveable Implementation
    public void SaveData(GameSaveData data)
    {
        if (data.player == null) data.player = new PlayerSaveData();
        data.player.position = new Vector3Data(transform.position);
        data.player.rotationEuler = new Vector3Data(transform.eulerAngles);
        data.player.cameraPitch = _cameraPitch;
    }

    public void LoadData(GameSaveData data)
    {
        if (data.player == null || data.player.position == null) return;

        // Briefly disable CharacterController so direct position assignment is not overridden by physics
        if (_characterController != null)
        {
            _characterController.enabled = false;
        }

        transform.position = data.player.position.ToVector3();
        transform.rotation = Quaternion.Euler(0f, data.player.rotationEuler.y, 0f);
        _cameraPitch = data.player.cameraPitch;

        if (_cameraHolder != null)
        {
            _cameraHolder.localRotation = Quaternion.Euler(_cameraPitch, 0f, 0f);
        }

        if (_characterController != null)
        {
            _characterController.enabled = true;
        }

        StopMovement();
    }
    #endregion
}


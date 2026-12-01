using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DG.Tweening;
using TMPro;
using Unity.Cinemachine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Defines a modular spawn point for the player depending on which scene they came from.
/// </summary>
[Serializable]
public class SceneSpawnEntry
{
    [Tooltip("Name (or partial name) of the origin scene (e.g. 'Temp Classroom', 'CutSceneIntroDemo', 'PunishmentRoom').")]
    public string fromSceneName;

    [Tooltip("Build index of the origin scene in Build Settings (-1 to match by scene name only).")]
    public int fromSceneBuildIndex = -1;

    [Tooltip("Transform in the scene defining the spawn position and Y rotation (facing direction).")]
    public Transform spawnTransform;

    [Tooltip("Fallback world position used if no Spawn Transform is assigned.")]
    public Vector3 fallbackPosition;

    [Tooltip("Fallback Y rotation (yaw in degrees) used if no Spawn Transform is assigned.")]
    public float fallbackYawRotation;
}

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
    [SerializeField] private float _interactionDistance = 1.6f;

    [Tooltip("SphereCast radius used for forgiving volumetric detection of small interactables.")]
    [SerializeField] private float _interactionRadius = 0.1f;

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

    [Header("Contextual Scene Spawns")]
    [Tooltip("Modular list of spawn locations depending on which scene the player came from (e.g. 'Temp Classroom' -> Door, 'CutSceneIntroDemo' -> Bedroom).")]
    [SerializeField] private List<SceneSpawnEntry> _spawnPoints = new List<SceneSpawnEntry>();

    [Header("Help & Overview Camera")]
    [Tooltip("Extra Field-Of-View degrees applied briefly when triggering Help / Overview.")]
    [SerializeField] private float _helpZoomOutDeltaFov = 12f;

    [Tooltip("Duration in seconds of the zoomed-out overview & remaining-item highlight pulse.")]
    [SerializeField] private float _helpOverviewDuration = 4.0f;

    // Static scene transition tracking
    private static string _lastActiveSceneName = string.Empty;
    private static int _lastActiveSceneBuildIndex = -1;
    private static string _previousSceneName = string.Empty;
    private static int _previousSceneBuildIndex = -1;
    private static bool _sceneTrackerSubscribed = false;
    private static bool _cameThroughBookSelector = false;

    // Trackpad-safe lossless exponential smoothing & lock transition guard
    private Vector2 _pendingLookDelta = Vector2.zero;
    private bool _wasCursorLockedLastFrame = false;

    // Overview zoom & reset tracking
    private CinemachineCamera _playerVirtualCamera;
    private float _baseFieldOfView = 58f;
    private bool _helpStateInitialized = false;
    private Vector3 _initialSpawnPosition;
    private float _initialSpawnYaw;
    private bool _initialSpawnRecorded = false;
    private Coroutine _helpOverviewCoroutine;

    public static string PreviousSceneName => _previousSceneName;
    public static int PreviousSceneBuildIndex => _previousSceneBuildIndex;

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
    private bool _hasAppliedContextualSpawn = false;

    #region Public Properties
    public bool IsGrounded { get; private set; }
    public bool IsMoving { get; private set; }
    public bool IsSprinting { get; private set; }
    public bool IsCrouching { get; private set; }
    public float CurrentSpeed { get; private set; }
    public bool IsInteracting => _isInteracting;
    public bool WasInteractionExitedThisFrame => Time.frameCount == _interactionExitFrame;
    public IInteractable CurrentInteractable { get; private set; }
    public List<SceneSpawnEntry> SpawnPoints => _spawnPoints;
    public Transform CameraHolder => _cameraHolder;
    public CharacterController CharacterController => _characterController;
    public float CameraPitch => _cameraPitch;
    public float MinLookAngle => _minLookAngle;
    public float MaxLookAngle => _maxLookAngle;
    public bool IsExternalCameraRotationActive { get; set; }
    public static PlayerController Instance { get; private set; }

    #endregion

    #region Scene Transition Tracking
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSceneTracker()
    {
        _lastActiveSceneName = string.Empty;
        _lastActiveSceneBuildIndex = -1;
        _previousSceneName = string.Empty;
        _previousSceneBuildIndex = -1;
        _sceneTrackerSubscribed = false;
        _cameThroughBookSelector = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InitializeSceneTracker()
    {
        EnsureSceneTrackerSubscribed();
        UpdateTrackedScene(SceneManager.GetActiveScene());
    }

    private static void EnsureSceneTrackerSubscribed()
    {
        if (_sceneTrackerSubscribed) return;
        SceneManager.sceneLoaded -= OnTrackedSceneLoaded;
        SceneManager.sceneLoaded += OnTrackedSceneLoaded;
        _sceneTrackerSubscribed = true;
    }

    private static void OnTrackedSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        UpdateTrackedScene(scene);
    }

    /// <summary>
    /// Explicitly records the current active scene as the outgoing scene right before a scene transition begins.
    /// </summary>
    public static void NotifyOutgoingScene()
    {
        EnsureSceneTrackerSubscribed();
        Scene active = SceneManager.GetActiveScene();
        if (active.IsValid() && !string.IsNullOrEmpty(active.name) &&
            !string.Equals(active.name, "BookLevelSelector", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(active.name, "DormToClass", StringComparison.OrdinalIgnoreCase))
        {
            _lastActiveSceneName = active.name;
            _lastActiveSceneBuildIndex = active.buildIndex;
        }
    }

    private static void UpdateTrackedScene(Scene newScene)
    {
        if (!newScene.IsValid() || string.IsNullOrEmpty(newScene.name)) return;

        if (string.Equals(newScene.name, "BookLevelSelector", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(newScene.name, "DormToClass", StringComparison.OrdinalIgnoreCase))
        {
            _cameThroughBookSelector = true;
            return;
        }

        if (_cameThroughBookSelector)
        {
            _cameThroughBookSelector = false;
            if (newScene.name.IndexOf("Dormitory", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                _previousSceneName = "ClassroomV2";
                _previousSceneBuildIndex = 5;
            }
            else if (newScene.name.IndexOf("Classroom", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                _previousSceneName = "DormitoryV2";
                _previousSceneBuildIndex = 2;
            }
            _lastActiveSceneName = newScene.name;
            _lastActiveSceneBuildIndex = newScene.buildIndex;
            return;
        }

        if (!string.IsNullOrEmpty(_lastActiveSceneName) &&
            !string.Equals(_lastActiveSceneName, newScene.name, StringComparison.OrdinalIgnoreCase))
        {
            _previousSceneName = _lastActiveSceneName;
            _previousSceneBuildIndex = _lastActiveSceneBuildIndex;
        }

        _lastActiveSceneName = newScene.name;
        _lastActiveSceneBuildIndex = newScene.buildIndex;
    }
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

        // Disable any redundant CapsuleCollider on the same root as CharacterController to prevent double collision/bouncing
        if (TryGetComponent<CapsuleCollider>(out CapsuleCollider redundantCapsule))
        {
            redundantCapsule.enabled = false;
        }

        // Ensure child RBHolder Rigidbodies remain kinematic triggers/detectors and deduplicate any accidental extra RBHolder children
        Rigidbody[] childRbs = GetComponentsInChildren<Rigidbody>(true);
        bool keptRbHolder = false;
        for (int i = 0; i < childRbs.Length; i++)
        {
            Rigidbody childRb = childRbs[i];
            if (childRb == null || childRb.transform == transform) continue;

            if (childRb.name.IndexOf("RBHolder", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (keptRbHolder)
                {
                    Destroy(childRb.gameObject);
                    continue;
                }
                keptRbHolder = true;
            }

            childRb.isKinematic = true;
            childRb.useGravity = false;
            childRb.constraints = RigidbodyConstraints.FreezeAll;
        }

        if (_characterController != null)
        {
            _characterController.height = _standingHeight;
            _characterController.center = new Vector3(0f, _standingHeight * 0.5f, 0f);
        }

        if (_cameraHolder == null && Camera.main != null)
        {
            _cameraHolder = Camera.main.transform;
        }

        _currentCameraBasePosition = _standingCameraPosition;
        if (_cameraHolder != null)
        {
            _cameraHolder.localPosition = _currentCameraBasePosition;
        }

        EnsureDefaultSceneSpawns();
        EnsureSceneTrackerSubscribed();
        UpdateTrackedScene(gameObject.scene);
        _hasAppliedContextualSpawn = ApplyContextualSpawn();
        if (!_hasAppliedContextualSpawn)
        {
            SnapToGround();
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (!Application.isPlaying)
        {
            EnsureDefaultSceneSpawns();
        }
    }
#endif

    /// <summary>
    /// Populates default spawn entries for DormitoryV2 if the list is empty,
    /// so Classroom -> Dormitory Door and Cutscene -> Bedroom work out of the box
    /// while remaining 100% editable in the Inspector.
    /// </summary>
    public void EnsureDefaultSceneSpawns()
    {
        if (_spawnPoints == null)
        {
            _spawnPoints = new List<SceneSpawnEntry>();
        }

        if (_spawnPoints.Count > 0) return;

        string sceneName = gameObject.scene.IsValid() ? gameObject.scene.name : string.Empty;
        if (!string.IsNullOrEmpty(sceneName) && sceneName.IndexOf("Dormitory", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            _spawnPoints.Add(new SceneSpawnEntry
            {
                fromSceneName = "CutSceneIntroDemo",
                fromSceneBuildIndex = 1,
                fallbackPosition = new Vector3(4.77f, 1.24f, 5.93f),
                fallbackYawRotation = 292.5f
            });

            _spawnPoints.Add(new SceneSpawnEntry
            {
                fromSceneName = "ClassroomV2",
                fromSceneBuildIndex = 5,
                fallbackPosition = new Vector3(-6.5f, 1.24f, 0f),
                fallbackYawRotation = 90f
            });

            _spawnPoints.Add(new SceneSpawnEntry
            {
                fromSceneName = "PunishmentRoom",
                fromSceneBuildIndex = 3,
                fallbackPosition = new Vector3(6.5f, 1.24f, 0f),
                fallbackYawRotation = 270f
            });
        }
    }

    private void OnEnable()
    {
        SubscribeToInputEvents();
        UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocaleChanged += OnSelectedLocaleChanged;
    }

    private void Start()
    {
        if (!_hasAppliedContextualSpawn)
        {
            _hasAppliedContextualSpawn = ApplyContextualSpawn();
        }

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

    /// <summary>
    /// Checks the modular _spawnPoints list for an entry matching the scene the player just came from
    /// and teleports the player to that spawn point.
    /// </summary>
    public bool ApplyContextualSpawn()
    {
        if (SaveManager.Instance != null && SaveManager.Instance.HasPendingSlotLoad)
        {
            return false;
        }

        if (_spawnPoints == null || _spawnPoints.Count == 0)
        {
            return false;
        }

        if (string.IsNullOrEmpty(_previousSceneName) && _previousSceneBuildIndex < 0)
        {
            return false;
        }

        SceneSpawnEntry matched = null;

        // 1. Exact scene name or exact build index match
        for (int i = 0; i < _spawnPoints.Count; i++)
        {
            SceneSpawnEntry entry = _spawnPoints[i];
            if (entry == null) continue;

            if (!string.IsNullOrWhiteSpace(entry.fromSceneName) && !string.IsNullOrEmpty(_previousSceneName))
            {
                if (string.Equals(entry.fromSceneName.Trim(), _previousSceneName.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    matched = entry;
                    break;
                }
            }

            if (entry.fromSceneBuildIndex >= 0 && entry.fromSceneBuildIndex == _previousSceneBuildIndex)
            {
                matched = entry;
                break;
            }
        }

        // 1b. Treat MainMenu (1), CutSceneIntroDemo, and GrandmaAptV3 (0) interchangeably as initial entry spawn
        if (matched == null && (_previousSceneBuildIndex == 0 || _previousSceneBuildIndex == 1 ||
            string.Equals(_previousSceneName, "MainMenu", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(_previousSceneName, "CutSceneIntroDemo", StringComparison.OrdinalIgnoreCase) ||
            _previousSceneName.IndexOf("GrandmaApt", StringComparison.OrdinalIgnoreCase) >= 0))
        {
            for (int i = 0; i < _spawnPoints.Count; i++)
            {
                SceneSpawnEntry entry = _spawnPoints[i];
                if (entry == null) continue;
                if (entry.fromSceneBuildIndex == 0 || entry.fromSceneBuildIndex == 1 ||
                    (!string.IsNullOrEmpty(entry.fromSceneName) &&
                     (entry.fromSceneName.IndexOf("CutScene", StringComparison.OrdinalIgnoreCase) >= 0 ||
                      entry.fromSceneName.IndexOf("GrandmaApt", StringComparison.OrdinalIgnoreCase) >= 0 ||
                      entry.fromSceneName.IndexOf("MainMenu", StringComparison.OrdinalIgnoreCase) >= 0)))
                {
                    matched = entry;
                    break;
                }
            }
        }

        // 2. Partial/substring scene name match fallback (e.g. 'Classroom' matches 'Temp Classroom', 'CutScene' matches 'CutSceneIntroDemo')
        if (matched == null && !string.IsNullOrEmpty(_previousSceneName))
        {
            for (int i = 0; i < _spawnPoints.Count; i++)
            {
                SceneSpawnEntry entry = _spawnPoints[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.fromSceneName)) continue;

                string pattern = entry.fromSceneName.Trim();
                if (_previousSceneName.IndexOf(pattern, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    pattern.IndexOf(_previousSceneName, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    matched = entry;
                    break;
                }
            }
        }

        // 2b. Transition cutscene -> destination room fallback (e.g. 'DormToClass' arrives into Classroom from Dormitory)
        if (matched == null && !string.IsNullOrEmpty(_previousSceneName) &&
            _previousSceneName.IndexOf("DormToClass", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            for (int i = 0; i < _spawnPoints.Count; i++)
            {
                SceneSpawnEntry entry = _spawnPoints[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.fromSceneName)) continue;

                if (entry.fromSceneName.IndexOf("Dorm", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    matched = entry;
                    break;
                }
            }
        }

        if (matched == null)
        {
            return false;
        }

        Vector3 targetPos = matched.spawnTransform != null ? matched.spawnTransform.position : matched.fallbackPosition;
        float targetYaw = matched.spawnTransform != null ? matched.spawnTransform.eulerAngles.y : matched.fallbackYawRotation;

        _initialSpawnPosition = targetPos;
        _initialSpawnYaw = targetYaw;
        _initialSpawnRecorded = true;

        TeleportTo(targetPos, targetYaw, 0f);
        Debug.Log($"[PlayerController] Contextual spawn applied -> '{(matched.spawnTransform != null ? matched.spawnTransform.name : targetPos.ToString())}' (came from scene '{_previousSceneName}' [index {_previousSceneBuildIndex}]).");
        return true;
    }

    /// <summary>
    /// Safely teleports the player to a world position and yaw rotation, disabling and re-enabling the CharacterController.
    /// </summary>
    public void TeleportTo(Vector3 position, float yawRotation, float pitchRotation = 0f)
    {
        if (_characterController == null)
        {
            _characterController = GetComponent<CharacterController>();
        }

        if (_characterController != null)
        {
            _characterController.enabled = false;
        }

        transform.position = position;
        Quaternion targetRot = Quaternion.Euler(0f, yawRotation, 0f);
        transform.rotation = targetRot;
        if (TryGetComponent(out Rigidbody rb))
        {
            rb.position = position;
            rb.rotation = targetRot;
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }
        _cameraPitch = pitchRotation;

        if (_cameraHolder != null)
        {
            _cameraHolder.localRotation = Quaternion.Euler(_cameraPitch, 0f, 0f);
        }

        Physics.SyncTransforms();

        if (_characterController != null)
        {
            _characterController.enabled = true;
        }

        SnapToGround();
        StopMovement();
    }

    /// <summary>
    /// Snaps the player cleanly onto the floor directly beneath them so there is no initial drop or double-fall on scene entry.
    /// </summary>
    public void SnapToGround()
    {
        if (_characterController == null)
        {
            _characterController = GetComponent<CharacterController>();
        }

        bool wasEnabled = _characterController != null && _characterController.enabled;
        if (wasEnabled)
        {
            _characterController.enabled = false;
        }

        Vector3 rayOrigin = transform.position + Vector3.up * 0.5f;
        int mask = ~((1 << gameObject.layer) | _interactionLayers.value);
        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 5f, mask, QueryTriggerInteraction.Ignore))
        {
            float skin = _characterController != null ? _characterController.skinWidth : 0.08f;
            transform.position = new Vector3(transform.position.x, hit.point.y + skin, transform.position.z);
        }

        if (wasEnabled)
        {
            _characterController.enabled = true;
        }

        _verticalVelocity = -2f;
        IsGrounded = true;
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
        InitializeHelpAndCameraState();

        if (InputManager.Instance == null) return;

        // If the book, escape menu, modal UI, a dialogue, or a screen fade transition is active, freeze player movement and camera look completely
        if ((UIManager.Instance != null && (UIManager.Instance.IsBookOpen || UIManager.Instance.IsEscapeMenuOpen || (UIManager.Instance.InformPopup != null && UIManager.Instance.InformPopup.IsOpen))) ||
            (DialogController.Instance != null && DialogController.Instance.IsTalking) ||
            (Fader.Instance != null && (Fader.Instance.IsFading || Fader.Instance.IsChangingScene)))
        {
            _smoothedLookInput = Vector2.zero;
            _pendingLookDelta = Vector2.zero;
            _wasCursorLockedLastFrame = false;
            _horizontalVelocity = Vector3.zero;
            _verticalVelocity = 0f;
            IsMoving = false;
            IsSprinting = false;
            CurrentSpeed = 0f;

            if (!_isInteracting && CurrentInteractable != null)
            {
                CurrentInteractable = null;
                HideInteractionUI();
            }
            else if (_isInteracting)
            {
                HideInteractionUI();
            }
            return;
        }

#if ENABLE_INPUT_SYSTEM
        if (!_isInteracting && !Puzzle.IsAnyPuzzleActive && Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
        {
            TriggerHelpOverviewAndReset();
        }
#endif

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
        if (_isInteracting || Puzzle.IsAnyPuzzleActive) return;
        if (DialogController.Instance != null && DialogController.Instance.IsTalking) return;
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
        _pendingLookDelta = Vector2.zero;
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
    /// Sets the player's horizontal yaw (on transform) and vertical pitch (on _cameraHolder, clamped to look limits),
    /// keeping internal _cameraPitch state synchronized so manual mouse control never snaps afterwards.
    /// </summary>
    public void SetLookAngles(float yawRotation, float pitchRotation)
    {
        Quaternion targetRot = Quaternion.Euler(0f, yawRotation, 0f);
        transform.rotation = targetRot;
        if (TryGetComponent(out Rigidbody rb))
        {
            rb.rotation = targetRot;
            if (!rb.isKinematic)
            {
                rb.angularVelocity = Vector3.zero;
            }
        }

        _cameraPitch = Mathf.Clamp(pitchRotation, _minLookAngle, _maxLookAngle);
        _smoothedLookInput = Vector2.zero;
        _pendingLookDelta = Vector2.zero;

        if (_cameraHolder != null)
        {
            _cameraHolder.localRotation = Quaternion.Euler(_cameraPitch, 0f, 0f);
        }

        Physics.SyncTransforms();
    }

    /// <summary>
    /// Computes the target yaw (Y) and clamped pitch (X) needed for the player camera to look at a world position.
    /// </summary>
    public bool TryCalculateLookAnglesToPoint(Vector3 worldTarget, out float targetYaw, out float targetPitch)
    {
        Vector3 eyeOrigin = _cameraHolder != null ? _cameraHolder.position : (transform.position + Vector3.up * _standingCameraPosition.y);
        Vector3 dir = worldTarget - eyeOrigin;
        if (dir.sqrMagnitude < 0.0001f)
        {
            targetYaw = transform.eulerAngles.y;
            targetPitch = _cameraPitch;
            return false;
        }

        Quaternion lookRotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        targetYaw = lookRotation.eulerAngles.y;

        float rawPitch = lookRotation.eulerAngles.x;
        if (rawPitch > 180f)
        {
            rawPitch -= 360f;
        }

        targetPitch = Mathf.Clamp(rawPitch, _minLookAngle, _maxLookAngle);
        return true;
    }

    /// <summary>
    /// Handles first-person camera rotation with smooth cinematic interpolation and pitch clamping.
    /// </summary>
    private void HandleCameraLook()
    {
        if (_cameraHolder == null) return;

        // Stop camera rotation during external scripted look-at, inspection, when book is open, or when cursor is unlocked
        if (IsExternalCameraRotationActive || _isInteracting || Cursor.lockState != CursorLockMode.Locked || (UIManager.Instance != null && UIManager.Instance.IsBookOpen))
        {
            _smoothedLookInput = Vector2.zero;
            _pendingLookDelta = Vector2.zero;
            _wasCursorLockedLastFrame = false;
            return;
        }

        // Ignore the single frame right after acquiring Pointer Lock to prevent browser/trackpad warp spikes
        if (!_wasCursorLockedLastFrame)
        {
            _wasCursorLockedLastFrame = true;
            _smoothedLookInput = Vector2.zero;
            _pendingLookDelta = Vector2.zero;
            return;
        }

        // Clamp abnormally large single-frame HID/trackpad delta spikes while keeping rapid mouse flicks responsive
        Vector2 clampedRawDelta = Vector2.ClampMagnitude(InputManager.Instance.LookInput, 120f);
        Vector2 targetAngleDelta = clampedRawDelta * _mouseSensitivity;

        if (_enableCameraSmoothing)
        {
            // Lossless framerate-independent exponential smoothing preserves 100% of total rotation while eliminating trackpad cadence jitter
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0.0001f, 0.05f);
            float smoothFactor = 1f - Mathf.Exp(-Mathf.Max(_cameraSmoothingSpeed, 28f) * dt);
            _pendingLookDelta += targetAngleDelta;
            Vector2 stepDelta = _pendingLookDelta * smoothFactor;
            _pendingLookDelta -= stepDelta;
            if (_pendingLookDelta.sqrMagnitude < 1e-6f)
            {
                _pendingLookDelta = Vector2.zero;
            }
            _smoothedLookInput = stepDelta;
        }
        else
        {
            _pendingLookDelta = Vector2.zero;
            _smoothedLookInput = targetAngleDelta;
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
        if (_isInteracting || IsExternalCameraRotationActive)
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
        int occluderMask = GetInteractionOccluderMask();

        // Stage 1: Direct precision raycast (bullseye check)
        RaycastHit[] directHits = Physics.RaycastAll(ray, _interactionDistance, _interactionLayers, QueryTriggerInteraction.Collide);
        if (directHits != null && directHits.Length > 0)
        {
            if (directHits.Length > 1)
            {
                Array.Sort(directHits, (a, b) => a.distance.CompareTo(b.distance));
            }

            for (int i = 0; i < directHits.Length; i++)
            {
                RaycastHit hit = directHits[i];
                if (hit.collider == null) continue;

                IInteractable candidate = ResolveInteractable(hit.collider);
                if (candidate == null) continue;

                Vector3 targetPoint = (hit.distance > 0f && hit.point != Vector3.zero)
                    ? hit.point
                    : GetSafeClosestPoint(hit.collider, ray.origin);

                if (!IsPointOccluded(ray.origin, targetPoint, hit.collider, candidate, occluderMask))
                {
                    detectedInteractable = candidate;
                    break;
                }
            }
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

                    // Ensure solid environmental geometry (walls, furniture, other objects) does not occlude the interactable
                    Vector3 targetPoint = (candidateHit.distance > 0f && candidateHit.point != Vector3.zero)
                        ? candidateHit.point
                        : GetSafeClosestPoint(candidateHit.collider, ray.origin);

                    if (IsPointOccluded(ray.origin, targetPoint, candidateHit.collider, candidate, occluderMask))
                    {
                        continue;
                    }

                    // Score candidate: favor objects aligned with screen center, with slight distance weighting
                    Vector3 toCenter = candidateHit.collider.bounds.center - ray.origin;
                    Vector3 dirFromOrigin = toCenter.sqrMagnitude > 0.0001f ? toCenter.normalized : ray.direction;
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

        // Stage 3: Close-range proximity fallback (fixes standing too close/flush against low beds, desks, or floor items)
        if (detectedInteractable == null)
        {
            detectedInteractable = FindCloseRangeInteractable(ray, occluderMask);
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

    private IInteractable FindCloseRangeInteractable(Ray ray, int occluderMask)
    {
        float bestScore = float.MaxValue;
        IInteractable best = null;

        // Only check colliders right around the camera origin (point-blank / inside-collider fallback)
        Collider[] eyeNearby = Physics.OverlapSphere(ray.origin, 0.35f, _interactionLayers, QueryTriggerInteraction.Collide);
        EvaluateCloseRangeCandidates(eyeNearby, ray, occluderMask, 0.45f, ref bestScore, ref best);
        return best;
    }

    private void EvaluateCloseRangeCandidates(Collider[] colliders, Ray ray, int occluderMask, float maxRange, ref float bestScore, ref IInteractable best)
    {
        if (colliders == null) return;

        Ray backstepRay = new Ray(ray.origin - ray.direction * 0.25f, ray.direction);

        for (int i = 0; i < colliders.Length; i++)
        {
            Collider col = colliders[i];
            if (col == null || col.transform.IsChildOf(transform)) continue;

            IInteractable candidate = ResolveInteractable(col);
            if (candidate == null) continue;

            // The player's look ray must actually point into the collider (never trigger when looking up at the ceiling or away)
            if (!col.Raycast(backstepRay, out RaycastHit hit, _interactionDistance + 0.25f))
            {
                continue;
            }

            Vector3 closestPoint = GetSafeClosestPoint(col, ray.origin);
            Vector3 toPoint = closestPoint - ray.origin;
            float distance = toPoint.magnitude;
            if (distance > maxRange) continue;

            float angle = toPoint.sqrMagnitude > 0.0001f ? Vector3.Angle(ray.direction, toPoint / distance) : 0f;
            if (angle > 35f) continue;

            if (IsPointOccluded(ray.origin, closestPoint, col, candidate, occluderMask)) continue;

            // Prioritize puzzle/pickup objects slightly ahead of generic background dialogue triggers
            float typePenalty = (candidate is DialogTrigger) ? 0.35f : 0f;
            float score = distance * 2.5f + angle * 0.025f + typePenalty;
            if (score < bestScore)
            {
                bestScore = score;
                best = candidate;
            }
        }
    }

    private static Vector3 GetSafeClosestPoint(Collider col, Vector3 point)
    {
        if (col == null) return point;
        if (col is BoxCollider || col is SphereCollider || col is CapsuleCollider || (col is MeshCollider mc && mc.convex))
        {
            return col.ClosestPoint(point);
        }
        return col.bounds.ClosestPoint(point);
    }

    private int GetInteractionOccluderMask()
    {
        int ignoreRaycastLayer = LayerMask.NameToLayer("Ignore Raycast");
        int excludedLayers = (1 << gameObject.layer) | (ignoreRaycastLayer >= 0 ? (1 << ignoreRaycastLayer) : 0);
        return ~excludedLayers;
    }

    private bool IsPointOccluded(Vector3 origin, Vector3 targetPoint, Collider targetCollider, IInteractable targetInteractable, int occluderMask)
    {
        Vector3 direction = targetPoint - origin;
        float distance = direction.magnitude;
        if (distance <= 0.06f) return false;

        RaycastHit[] occluderHits = Physics.RaycastAll(origin, direction / distance, distance - 0.01f, occluderMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < occluderHits.Length; i++)
        {
            Collider occCollider = occluderHits[i].collider;
            if (occCollider == null || occCollider == targetCollider) continue;
            if (occCollider.transform.IsChildOf(transform)) continue;

            // Allow child/sibling colliders belonging to the exact same interactable object
            if (targetCollider != null && (occCollider.transform.IsChildOf(targetCollider.transform) || targetCollider.transform.IsChildOf(occCollider.transform)))
            {
                continue;
            }

            if (targetInteractable is MonoBehaviour targetMb && targetMb != null && occCollider.transform.IsChildOf(targetMb.transform))
            {
                continue;
            }

            if (targetInteractable is InteractableDoor)
            {
                if (occCollider.GetComponentInParent<InteractableDoor>() != null)
                {
                    continue;
                }

                if (targetCollider != null && targetCollider.transform.parent != null &&
                    occCollider.transform.IsChildOf(targetCollider.transform.parent))
                {
                    continue;
                }
            }

            // Do not let supporting furniture/desk/podium colliders whose bounds intersect or enclose
            // a puzzle, pickup, or note collider block interaction with the item sitting on top of them.
            if (targetCollider != null &&
                (targetInteractable is Puzzle || targetInteractable is PuzzlePickableObject || targetInteractable is Note))
            {
                Bounds expandedTargetBounds = targetCollider.bounds;
                expandedTargetBounds.Expand(0.25f);
                if (expandedTargetBounds.Intersects(occCollider.bounds))
                {
                    continue;
                }
            }

            return true;
        }

        return false;
    }

    private static IInteractable ResolveInteractable(Collider collider)
    {
        if (collider == null) return null;

        IInteractable[] interactables = collider.GetComponentsInParent<IInteractable>();
        if (interactables == null || interactables.Length == 0) return null;

        // 1. Prefer any non-DialogTrigger interactable (Puzzle, PuzzlePickableObject, Note, PickUpable)
        for (int i = 0; i < interactables.Length; i++)
        {
            if (interactables[i] != null && !(interactables[i] is DialogTrigger) && interactables[i].CanInteract())
            {
                return interactables[i];
            }
        }

        // 2. Otherwise, only return a DialogTrigger if it is in Character mode
        for (int i = 0; i < interactables.Length; i++)
        {
            if (interactables[i] is DialogTrigger dialogTrigger &&
                dialogTrigger.TriggerMode == DialogTriggerMode.Character &&
                interactables[i].CanInteract())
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
        if (Fader.Instance != null && (Fader.Instance.IsFading || Fader.Instance.IsChangingScene)) return;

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
            if (interactable != null)
            {
                interactable.OnExitInteract();
            }
            else if (Puzzle.ActivePuzzle != null)
            {
                Puzzle.ActivePuzzle.OnExitInteract();
            }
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
            if (interactable != null)
            {
                interactable.OnExitInteract();
            }
            else if (Puzzle.ActivePuzzle != null)
            {
                Puzzle.ActivePuzzle.OnExitInteract();
            }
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
        if (lower == "read note" || lower == "examinar nota" || lower == "les notat") return "prompt.examine_note";
        if (lower == "interact with puzzle" || lower == "examinar puzle" || lower == "start puslespill") return "prompt.puzzle_interact";
        if (lower == "puzzle solved" || lower == "puzle resuelto" || lower == "gåte løst") return "prompt.puzzle_solved";
        if (lower == "go to" || lower == "ir a" || lower == "gå videre") return "prompt.goto";
        if (lower == "exit dormitory" || lower == "salir del dormitorio" || lower == "forlat soverom") return "prompt.exit_dormitory";
        if (lower == "go to dormitory" || lower == "ir al dormitorio" || lower == "gå til soverom") return "prompt.goto_dormitory";
        if (lower == "go to hallway" || lower == "ir al pasillo" || lower == "gå ut til gangen" || lower == "hallway" || lower == "pasillo" || lower == "gang") return "prompt.goto_hallway";
        if (lower == "go to classroom" || lower == "ir a la clase" || lower == "ir al aula" || lower == "gå til klasserommet" || lower == "classroom" || lower == "clase" || lower == "aula" || lower == "klasserom") return "prompt.goto_classroom";
        if (lower == "go to dormitory" || lower == "ir a la habitación" || lower == "ir a la habitacion" || lower == "gå til soverommet" || lower == "bedroom" || lower == "habitación" || lower == "habitacion" || lower == "soverom") return "prompt.goto_bedroom";
        if (lower == "pick up collar" || lower == "recoger cuello" || lower == "plukk opp krage") return "prompt.pickup_collar";
        if (lower == "pick up dress" || lower == "recoger vestido" || lower == "plukk opp kjole") return "prompt.pickup_dress";
        if (lower == "pick up sleeve" || lower == "recoger manga" || lower == "plukk opp erme") return "prompt.pickup_sleeve";
        if (lower == "interact" || lower == "interactuar" || lower == "bruk") return "prompt.interact";

        return null;
    }

    /// <summary>D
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

    private void InitializeHelpAndCameraState()
    {
        if (_helpStateInitialized) return;
        _helpStateInitialized = true;

        _playerVirtualCamera = GetComponentInChildren<CinemachineCamera>(true);
        if (_playerVirtualCamera != null)
        {
            _baseFieldOfView = _playerVirtualCamera.Lens.FieldOfView;
        }

        if (!_initialSpawnRecorded)
        {
            _initialSpawnPosition = transform.position;
            _initialSpawnYaw = transform.eulerAngles.y;
            _initialSpawnRecorded = true;
        }
    }

    /// <summary>
    /// Safely resets the player back to the current room's entry point.
    /// </summary>
    public void ResetPlayerPosition()
    {
        InitializeHelpAndCameraState();

        if (!ApplyContextualSpawn() && _initialSpawnRecorded)
        {
            TeleportTo(_initialSpawnPosition, _initialSpawnYaw, 0f);
        }
        else
        {
            StopMovement();
        }
    }

    /// <summary>
    /// Resets the player position to a safe entry point, briefly zooms out camera FOV for a wider view,
    /// and highlights remaining uncollected pieces and unsolved puzzle stations.
    /// </summary>
    public void TriggerHelpOverviewAndReset()
    {
        if (_isInteracting || Puzzle.IsAnyPuzzleActive) return;

        ResetPlayerPosition();

        if (_helpOverviewCoroutine != null)
        {
            StopCoroutine(_helpOverviewCoroutine);
            _helpOverviewCoroutine = null;
        }

        _helpOverviewCoroutine = StartCoroutine(HelpOverviewRoutine());
    }

    private System.Collections.IEnumerator HelpOverviewRoutine()
    {
        List<InteractableHighlighter> pulsedHighlighters = CollectRemainingPieceHighlighters();
        for (int i = 0; i < pulsedHighlighters.Count; i++)
        {
            if (pulsedHighlighters[i] != null)
            {
                pulsedHighlighters[i].SetHighlight(true);
            }
        }

        float targetFov = _playerVirtualCamera != null
            ? Mathf.Clamp(_baseFieldOfView + Mathf.Max(4f, _helpZoomOutDeltaFov), 45f, 82f)
            : _baseFieldOfView;

        if (_playerVirtualCamera != null)
        {
            yield return EaseCameraFov(_playerVirtualCamera.Lens.FieldOfView, targetFov, 0.4f);
        }

        float holdDuration = Mathf.Max(1.5f, _helpOverviewDuration - 1.25f);
        float elapsedHold = 0f;
        while (elapsedHold < holdDuration)
        {
            elapsedHold += Time.unscaledDeltaTime;
            yield return null;
        }

        if (_playerVirtualCamera != null)
        {
            yield return EaseCameraFov(_playerVirtualCamera.Lens.FieldOfView, _baseFieldOfView, 0.85f);
        }

        ClearRemainingPieceHighlighters(pulsedHighlighters);
        _helpOverviewCoroutine = null;
    }

    private System.Collections.IEnumerator EaseCameraFov(float fromFov, float toFov, float duration)
    {
        if (_playerVirtualCamera == null || duration <= 0f) yield break;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (_playerVirtualCamera == null) yield break;
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = t * t * (3f - 2f * t);

            var lens = _playerVirtualCamera.Lens;
            lens.FieldOfView = Mathf.Lerp(fromFov, toFov, eased);
            _playerVirtualCamera.Lens = lens;
            yield return null;
        }

        if (_playerVirtualCamera != null)
        {
            var lens = _playerVirtualCamera.Lens;
            lens.FieldOfView = toFov;
            _playerVirtualCamera.Lens = lens;
        }
    }

    private static List<InteractableHighlighter> CollectRemainingPieceHighlighters()
    {
        List<InteractableHighlighter> results = new List<InteractableHighlighter>();
        InteractableHighlighter[] allHighlighters = FindObjectsByType<InteractableHighlighter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

        for (int i = 0; i < allHighlighters.Length; i++)
        {
            InteractableHighlighter highlighter = allHighlighters[i];
            if (highlighter == null) continue;

            IInteractable interactable = highlighter.GetComponent<IInteractable>() ?? highlighter.GetComponentInParent<IInteractable>();
            if (interactable == null || !interactable.CanInteract()) continue;

            bool shouldHighlight = (interactable is Puzzle puzzle && !puzzle.IsSolved) ||
                                   interactable is PuzzlePickableObject ||
                                   interactable is Item ||
                                   interactable is Note;

            if (shouldHighlight)
            {
                results.Add(highlighter);
            }
        }

        return results;
    }

    private void ClearRemainingPieceHighlighters(List<InteractableHighlighter> pulsedHighlighters)
    {
        if (pulsedHighlighters == null) return;

        InteractableHighlighter focusedHighlighter = null;
        if (CurrentInteractable is MonoBehaviour focusedMb && focusedMb != null)
        {
            focusedHighlighter = focusedMb.GetComponentInChildren<InteractableHighlighter>(true) ?? focusedMb.GetComponentInParent<InteractableHighlighter>();
        }

        for (int i = 0; i < pulsedHighlighters.Count; i++)
        {
            InteractableHighlighter highlighter = pulsedHighlighters[i];
            if (highlighter != null && highlighter != focusedHighlighter)
            {
                highlighter.SetHighlight(false);
            }
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }

        if (_helpOverviewCoroutine != null)
        {
            StopCoroutine(_helpOverviewCoroutine);
            _helpOverviewCoroutine = null;
        }

        if (_playerVirtualCamera != null)
        {
            var lens = _playerVirtualCamera.Lens;
            lens.FieldOfView = _baseFieldOfView;
            _playerVirtualCamera.Lens = lens;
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

        DrawSpawnGizmos();
    }

    private void DrawSpawnGizmos()
    {
        if (_spawnPoints == null) return;

        for (int i = 0; i < _spawnPoints.Count; i++)
        {
            SceneSpawnEntry entry = _spawnPoints[i];
            if (entry == null) continue;

            Vector3 pos = entry.spawnTransform != null ? entry.spawnTransform.position : entry.fallbackPosition;
            float yaw = entry.spawnTransform != null ? entry.spawnTransform.eulerAngles.y : entry.fallbackYawRotation;
            Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

            Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.85f);
            Gizmos.DrawWireSphere(pos, 0.35f);
            Gizmos.DrawRay(pos, forward * 1.2f);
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

        TeleportTo(
            data.player.position.ToVector3(),
            data.player.rotationEuler.y,
            data.player.cameraPitch
        );
    }
    #endregion
}

using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/* =========================================================================================================
 * INPUT MANAGER DOCUMENTATION & USER GUIDE
 * =========================================================================================================
 * 
 * 1. ARCHITECTURE & HOW IT WORKS:
 * ---------------------------------------------------------------------------------------------------------
 * - Singleton Pattern:
 *   Globally accessible from any script via `InputManager.Instance`.
 *   [DefaultExecutionOrder(-100)] ensures Awake() runs before other consumer scripts.
 * 
 * - Dual Consumption Model:
 *   a) Continuous Polling (Public Properties):
 *      Used for continuous inputs read every frame in Update/FixedUpdate (e.g., MoveInput, LookInput,
 *      IsSprinting, IsCrouching). Values are read and cached once per frame in UpdateInputValues().
 *   b) Reactive C# Events (Callbacks):
 *      Used for discrete, one-shot triggers (e.g., OnInteractPerformed, OnExitInteractPerformed,
 *      OnJumpPerformed). Consumer scripts subscribe in OnEnable() and unsubscribe in OnDisable().
 *      This decouples gameplay logic and prevents checking booleans repeatedly in Update().
 * 
 * - Action Map Control (Narrative Adventure Pacing):
 *   Switch action maps depending on gameplay context:
 *   - EnablePlayerInput() / DisablePlayerInput(): Enable or disable walking and camera rotation
 *     (ideal when examining items, reading letters, opening diaries, or during cutscenes).
 *   - EnableUIInput() / DisableUIInput(): Controls UI navigation.
 *   - EnableInteractInput() / DisableInteractInput(): Dedicated map for 3D inspection controls.
 * 
 * ---------------------------------------------------------------------------------------------------------
 * 2. STEP-BY-STEP: HOW TO ADD A NEW INPUT ACTION:
 * ---------------------------------------------------------------------------------------------------------
 * STEP 1: Add the Action in the Input Actions Asset (Unity Editor)
 *   1. Double-click `InputSystem_Actions.inputactions` in the Project window.
 *   2. Select the target Action Map (e.g., "Player", "Interact", or "UI").
 *   3. Click '+' on Actions to create a new action (e.g., "Flashlight", "Pause", "Zoom").
 *   4. Set Action Type:
 *      * "Button" -> For instantaneous press/release actions (jump, interact, toggle).
 *      * "Value"  -> For analog axis inputs (Vector2 movement, triggers).
 *   5. Add Bindings: assign keyboard keys, mouse buttons, or gamepad controls.
 *   6. Click "Save Asset" in the Input Actions window so Unity regenerates the C# wrapper.
 * 
 * STEP 2 (For Continuous Polling): Expose a Public Property
 *   1. In `InputManager.cs` under `#region Public Properties`, add:
 *      `public bool FlashlightTriggered { get; private set; }`
 *   2. In `UpdateInputValues()`, read and cache the value:
 *      `FlashlightTriggered = _inputActions.Player.Flashlight.WasPressedThisFrame();`
 *   3. In `DisablePlayerInput()`, reset the value to false:
 *      `FlashlightTriggered = false;`
 * 
 * STEP 3 (For Reactive Events): Expose a C# Event
 *   1. Under `#region C# Events`, declare:
 *      `public event Action OnFlashlightPerformed;`
 * 
 * STEP 4: Register and Unregister Callbacks
 *   1. In `RegisterCallbacks()`:
 *      `_inputActions.Player.Flashlight.performed += HandleFlashlightPerformed;`
 *   2. In `UnregisterCallbacks()`:
 *      `_inputActions.Player.Flashlight.performed -= HandleFlashlightPerformed;`
 *   3. Add the callback forwarder method:
 *      `private void HandleFlashlightPerformed(InputAction.CallbackContext context) => OnFlashlightPerformed?.Invoke();`
 * 
 * STEP 5: How Other Scripts Consume the New Input
 *   - Via Polling:
 *     `if (InputManager.Instance.FlashlightTriggered) { ... }`
 *   - Via Event (Recommended for triggers):
 *     `private void OnEnable() => InputManager.Instance.OnFlashlightPerformed += ToggleLight;`
 *     `private void OnDisable() => InputManager.Instance.OnFlashlightPerformed -= ToggleLight;`
 * =========================================================================================================
 */

/// <summary>
/// Centralized input manager using Unity's new Input System.
/// Implements the Singleton pattern for global access from any script.
/// </summary>
[DefaultExecutionOrder(-100)]
public class InputManager : MonoBehaviour
{
    public static InputManager Instance { get; private set; }

    [Header("Settings")]
    [Tooltip("Persist this object across scene loads.")]
    [SerializeField] private bool _dontDestroyOnLoad = true;

    private InputSystem_Actions _inputActions;

    #region Public Properties
    public Vector2 MoveInput { get; private set; }
    public Vector2 LookInput { get; private set; }
    public bool IsSprinting { get; private set; }
    public bool IsCrouching { get; private set; }
    [field: SerializeField] public bool InteractTriggered { get; private set; }
    public bool InteractHeld { get; private set; }

    [field: SerializeField] public bool BookOpened { get; private set; }
    public bool BookHeld { get; private set; }

    // Interact
    public bool ExitInteractTriggered { get; private set; }

    public bool ExitBookTriggered { get; private set; }

    public InputSystem_Actions Actions { get; private set; }
    #endregion

    #region C# Events
    public event Action OnInteractStarted;
    public event Action OnInteractPerformed;
    public event Action OnInteractCanceled;

    public event Action OnJumpPerformed;

    public event Action OnExitInteractPerformed;

    public event Action OnBookOpenedStarted;
    public event Action OnBookOpenedPerformed;
    public event Action OnBookOpenedCanceled;

    public event Action OnHPressed;
    #endregion

    private void Awake()
    {
        // Singleton pattern
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (_dontDestroyOnLoad)
        {
            DontDestroyOnLoad(gameObject);
        }

        _inputActions = new InputSystem_Actions();
        Actions = _inputActions;

        RegisterCallbacks();
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnablePlayerInput();
        EnableUIInput();
        CleanDeadEventListeners();
    }

    private void CleanDeadEventListeners()
    {
        if (OnHPressed == null) return;
        foreach (Delegate handler in OnHPressed.GetInvocationList())
        {
            if (handler.Target is UnityEngine.Object unityObj && unityObj == null)
            {
                OnHPressed -= (Action)handler;
            }
        }
    }

    private void OnEnable()
    {
        _inputActions?.Enable();
        _inputActions?.Interact.Disable();
    }

    private void OnDisable()
    {
        _inputActions?.Disable();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            UnregisterCallbacks();
            _inputActions?.Dispose();
            Instance = null;
        }
    }

    private void Update()
    {
        UpdateInputValues();
    }

    /// <summary>
    /// Reads and caches input states each frame for polling.
    /// </summary>
    private void UpdateInputValues()
    {
        if (_inputActions == null) return;

        if (_inputActions.Player.enabled)
        {
            MoveInput = _inputActions.Player.Move.ReadValue<Vector2>();
            LookInput = _inputActions.Player.Look.ReadValue<Vector2>();
            IsSprinting = _inputActions.Player.Sprint.IsPressed();
            IsCrouching = _inputActions.Player.Crouch.IsPressed();
            InteractTriggered = _inputActions.Player.Interact.WasPressedThisFrame();
            InteractHeld = _inputActions.Player.Interact.IsPressed();
        }
        else
        {
            MoveInput = Vector2.zero;
            LookInput = Vector2.zero;
            IsSprinting = false;
            IsCrouching = false;
            InteractTriggered = false;
            InteractHeld = false;
        }

        BookOpened = _inputActions.Player.BookInteract.WasPressedThisFrame();
        BookHeld = _inputActions.Player.BookInteract.IsPressed();

        //Interact
        ExitInteractTriggered = _inputActions.Interact.Exit.WasPressedThisFrame();
        ExitBookTriggered = _inputActions.Interact.Exit.WasPressedThisFrame();

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame)
        {
            TriggerHPressed();
        }
#else
        if (Input.GetKeyDown(KeyCode.H))
        {
            TriggerHPressed();
        }
#endif
    }

    #region Callback Registration
    private void RegisterCallbacks()
    {
        if (_inputActions == null) return;

        // Interaction callbacks
        _inputActions.Player.Interact.started += HandleInteractStarted;
        _inputActions.Player.Interact.performed += HandleInteractPerformed;
        _inputActions.Player.Interact.canceled += HandleInteractCanceled;

        // Book callbacks
        _inputActions.Player.BookInteract.started += HandleBookOpenedStarted;
        _inputActions.Player.BookInteract.performed += HandleBookOpenedPerformed;
        _inputActions.Player.BookInteract.canceled += HandleBookOpenedCanceled;

        // Exit interaction callback
        _inputActions.Interact.Exit.performed += HandleExitInteractPerformed;

        // H interaction
        _inputActions.Player.HideControls.started += HandleHPressed;
    }

    private void UnregisterCallbacks()
    {
        if (_inputActions == null) return;

        _inputActions.Player.Interact.started -= HandleInteractStarted;
        _inputActions.Player.Interact.performed -= HandleInteractPerformed;
        _inputActions.Player.Interact.canceled -= HandleInteractCanceled;

        _inputActions.Player.BookInteract.started -= HandleBookOpenedStarted;
        _inputActions.Player.BookInteract.performed -= HandleBookOpenedPerformed;
        _inputActions.Player.BookInteract.canceled -= HandleBookOpenedCanceled;

        _inputActions.Interact.Exit.performed -= HandleExitInteractPerformed;

        _inputActions.Player.HideControls.started -= HandleHPressed;
    }

    /// <summary>
    /// WHAT IT DOES:
    /// - Forwards the raw Input System callback to the C# event `OnInteractStarted`.
    /// 
    /// WHEN IT EXECUTES:
    /// - The exact moment the player begins pressing down the Interact key/button (first frame of contact).
    /// </summary>
    private void HandleInteractStarted(InputAction.CallbackContext context) => OnInteractStarted?.Invoke();

    /// <summary>
    /// WHAT IT DOES:
    /// - Forwards the raw Input System callback to the C# event `OnInteractPerformed`.
    /// 
    /// WHEN IT EXECUTES:
    /// - The exact moment the Interact action is successfully performed/triggered (e.g. key fully pressed).
    /// - This is the primary event listened to by PlayerController to inspect notes, doors, or items.
    /// </summary>
    private void HandleInteractPerformed(InputAction.CallbackContext context) => OnInteractPerformed?.Invoke();

    /// <summary>
    /// WHAT IT DOES:
    /// - Forwards the raw Input System callback to the C# event `OnInteractCanceled`.
    /// 
    /// WHEN IT EXECUTES:
    /// - When the player releases the Interact key/button, or when the input is interrupted.
    /// </summary>
    private void HandleInteractCanceled(InputAction.CallbackContext context) => OnInteractCanceled?.Invoke();

    private void HandleBookOpenedStarted(InputAction.CallbackContext context) => OnBookOpenedStarted?.Invoke();
    private void HandleBookOpenedPerformed(InputAction.CallbackContext context) => OnBookOpenedPerformed?.Invoke();
    private void HandleBookOpenedCanceled(InputAction.CallbackContext context) => OnBookOpenedCanceled?.Invoke();

    /// <summary>
    /// WHAT IT DOES:
    /// - Forwards the raw Input System callback to the C# event `OnExitInteractPerformed`.
    /// 
    /// WHEN IT EXECUTES:
    /// - The exact moment the player presses the Exit/Back button within the Interact action map (e.g., Escape/B).
    /// - Listened to by PlayerController to close notes and exit inspection mode.
    /// </summary>
    private void HandleExitInteractPerformed(InputAction.CallbackContext context) => OnExitInteractPerformed?.Invoke();

    private void HandleHPressed(InputAction.CallbackContext context) => TriggerHPressed();

    /// <summary>
    /// Safely invokes OnHPressed listeners, pruning any destroyed/stale Unity object targets
    /// to prevent unhandled MissingReferenceExceptions from breaking subsequent listeners.
    /// </summary>
    private int _lastHFrame = -1;
    private float _lastHTime = -1f;

    public void TriggerHPressed()
    {
        if (Time.frameCount == _lastHFrame) return;
        if (Time.unscaledTime - _lastHTime < 0.25f) return;
        _lastHFrame = Time.frameCount;
        _lastHTime = Time.unscaledTime;

        if (OnHPressed == null) return;
        foreach (Delegate handler in OnHPressed.GetInvocationList())
        {
            try
            {
                if (handler.Target is UnityEngine.Object unityObj && unityObj == null)
                {
                    OnHPressed -= (Action)handler;
                    continue;
                }
                ((Action)handler).Invoke();
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[InputManager] Error invoking OnHPressed handler: {ex.Message}");
                OnHPressed -= (Action)handler;
            }
        }
    }
    #endregion

    #region Action Map Management
    /// <summary>
    /// Enables gameplay movement and camera controls.
    /// </summary>
    public void EnablePlayerInput()
    {
        _inputActions?.Player.Enable();
    }

    /// <summary>
    /// Disables gameplay movement and camera controls (e.g. for reading notes, examining objects, or cutscenes).
    /// </summary>
    public void DisablePlayerInput()
    {
        _inputActions?.Player.Disable();

        // Reset values to prevent residual movement while input is disabled
        MoveInput = Vector2.zero;
        LookInput = Vector2.zero;
        IsSprinting = false;
        IsCrouching = false;
        InteractTriggered = false;
        InteractHeld = false;
        BookOpened = false;
        BookHeld = false;
    }

    /// <summary>
    /// Enables UI input actions.
    /// </summary>
    public void EnableUIInput()
    {
        _inputActions?.UI.Enable();
    }

    /// <summary>
    /// Disables UI input actions.
    /// </summary>
    public void DisableUIInput()
    {
        _inputActions?.UI.Disable();
    }

    /// <summary>
    /// Enables UI input actions.
    /// </summary>
    public void EnableInteractInput()
    {
        _inputActions?.Interact.Enable();
        ExitInteractTriggered = false;
        ExitBookTriggered = false;
    }

    /// <summary>
    /// Disables UI input actions.
    /// </summary>
    public void DisableInteractInput()
    {
        _inputActions?.Interact.Disable();
        ExitInteractTriggered = false;
        ExitBookTriggered = false;
    }
    /// <summary>
    /// Enables the BookInteract action even if general Player movement input is disabled.
    /// Used when the book/journal UI is open so pressing Q can close it.
    /// </summary>
    public void EnableBookInput()
    {
        _inputActions?.Player.BookInteract.Enable();
    }

    /// <summary>
    /// Disables the BookInteract action specifically.
    /// </summary>
    public void DisableBookInput()
    {
        _inputActions?.Player.BookInteract.Disable();
        BookOpened = false;
        BookHeld = false;
    }

    #endregion
}
using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Centralized input manager using Unity's new Input System.
/// Implements the Singleton pattern for global access from any script.
/// Tailored for narrative adventure games (e.g., locking controls during inspection, notes, or cutscenes).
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
    public bool JumpTriggered { get; private set; }

    // Interact
    public bool ExitInteractTriggered { get; private set; }

    public InputSystem_Actions Actions { get; private set; }
    #endregion

    #region C# Events
    public event Action OnInteractStarted;
    public event Action OnInteractPerformed;
    public event Action OnInteractCanceled;

    public event Action OnJumpPerformed;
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
    }

    private void OnEnable()
    {
        _inputActions?.Enable();
    }

    private void OnDisable()
    {
        _inputActions?.Disable();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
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

        MoveInput = _inputActions.Player.Move.ReadValue<Vector2>();
        LookInput = _inputActions.Player.Look.ReadValue<Vector2>();
        IsSprinting = _inputActions.Player.Sprint.IsPressed();
        IsCrouching = _inputActions.Player.Crouch.IsPressed();
        InteractTriggered = _inputActions.Player.Interact.WasPressedThisFrame();
        InteractHeld = _inputActions.Player.Interact.IsPressed();
        JumpTriggered = _inputActions.Player.Jump.WasPressedThisFrame();

        //Interact
        ExitInteractTriggered = _inputActions.Interact.Exit.WasPressedThisFrame();
    }

    #region Callback Registration
    private void RegisterCallbacks()
    {
        if (_inputActions == null) return;

        // Interaction callbacks
        _inputActions.Player.Interact.started += HandleInteractStarted;
        _inputActions.Player.Interact.performed += HandleInteractPerformed;
        _inputActions.Player.Interact.canceled += HandleInteractCanceled;

        // Jump callback
        _inputActions.Player.Jump.performed += HandleJumpPerformed;
    }

    private void UnregisterCallbacks()
    {
        if (_inputActions == null) return;

        _inputActions.Player.Interact.started -= HandleInteractStarted;
        _inputActions.Player.Interact.performed -= HandleInteractPerformed;
        _inputActions.Player.Interact.canceled -= HandleInteractCanceled;

        _inputActions.Player.Jump.performed -= HandleJumpPerformed;
    }

    private void HandleInteractStarted(InputAction.CallbackContext context) => OnInteractStarted?.Invoke();
    private void HandleInteractPerformed(InputAction.CallbackContext context) => OnInteractPerformed?.Invoke();
    private void HandleInteractCanceled(InputAction.CallbackContext context) => OnInteractCanceled?.Invoke();
    private void HandleJumpPerformed(InputAction.CallbackContext context) => OnJumpPerformed?.Invoke();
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
        JumpTriggered = false;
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
    }

    /// <summary>
    /// Disables UI input actions.
    /// </summary>
    public void DisableInteractInput()
    {
        _inputActions?.Interact.Disable();
        ExitInteractTriggered = false;
    }

    #endregion
}

public abstract class InputMode
{

}
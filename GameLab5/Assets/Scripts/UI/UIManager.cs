using UnityEngine;
using UnityEngine.InputSystem;

/* =========================================================================================================
 * UI MANAGER
 * =========================================================================================================
 * Manages game UI screens and canvases, specifically the journal / book interface.
 * Handles opening and closing the book, controlling cursor visibility and lock state,
 * and coordinating with InputManager to freeze/restore player movement appropriately.
 * =========================================================================================================
 */
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Book / Journal Settings")]
    [Tooltip("The Canvas or parent GameObject containing the book/journal UI.")]
    [SerializeField] private GameObject bookCanvas;

    [Space(5)]
    [SerializeField] private Fader _fader;

    [Header("Inform Popup Settings")]
    [Tooltip("The popup dialog used for informative notifications/modals.")]
    [SerializeField] private UIInformPopup _informPopup;

    private bool _isOpen = false;

    public bool IsBookOpen => _isOpen;
    public Fader Fader => _fader != null ? _fader : Fader.Instance;
    public UIInformPopup InformPopup => _informPopup;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        if (bookCanvas != null)
        {
            bookCanvas.SetActive(false);
        }
        _isOpen = false;

        if (_fader == null)
        {
            _fader = Fader.Instance;
        }

        if (_fader == null)
        {
            Debug.LogError("Fader component not found in the scene. Please assign it in the UIManager.");
        }

        if (_informPopup == null)
        {
            _informPopup = GetComponentInChildren<UIInformPopup>(true);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        if (InputManager.Instance == null) return;

        bool toggleRequested = InputManager.Instance.BookOpened;

#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.qKey.wasPressedThisFrame)
            {
                toggleRequested = true;
            }

            // Allow closing the book with Escape if it is currently open
            if (_isOpen && kb.escapeKey.wasPressedThisFrame)
            {
                CloseBook();
                return;
            }
        }
#endif

        // Allow closing with Interact Exit / Cancel action if configured in InputManager
        if (_isOpen && InputManager.Instance.ExitBookTriggered)
        {
            CloseBook();
            return;
        }

        if (toggleRequested)
        {
            ToggleBook();
        }
    }

    /// <summary>
    /// Toggles the book open or closed.
    /// </summary>
    public void ToggleBook()
    {
        if (_isOpen)
        {
            CloseBook();
        }
        else
        {
            OpenBook();
        }
    }

    /// <summary>
    /// Opens the book UI, stops player movement, reveals the mouse cursor, and enables UI interactions.
    /// </summary>
    public void OpenBook()
    {
        // Prevent opening the book while actively inspecting a 3D note or interactive puzzle
        if (PlayerController.Instance != null && PlayerController.Instance.IsInteracting)
        {
            return;
        }

        _isOpen = true;

        if (bookCanvas != null)
        {
            bookCanvas.SetActive(true);
        }

        // Stop player physical momentum and camera interpolation
        PlayerController.Instance?.StopMovement();

        // Unlock and display the cursor for UI interaction
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (InputManager.Instance != null)
        {
            // Disable player exploration movement/look
            InputManager.Instance.DisablePlayerInput();

            // Enable UI navigation and interaction exit (Escape)
            InputManager.Instance.EnableUIInput();
            InputManager.Instance.EnableInteractInput();

            // Re-enable the BookInteract action specifically so pressing Q can close the book
            InputManager.Instance.EnableBookInput();
        }
    }

    /// <summary>
    /// Closes the book UI, locks the mouse cursor, and restores player movement.
    /// </summary>
    public void CloseBook()
    {
        _isOpen = false;

        if (bookCanvas != null)
        {
            bookCanvas.SetActive(false);
        }

        // Lock and hide the cursor for first-person exploration
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (InputManager.Instance != null)
        {
            // Restore player exploration movement and camera controls
            InputManager.Instance.EnablePlayerInput();
            InputManager.Instance.DisableUIInput();
            InputManager.Instance.DisableInteractInput();
        }
    }

    /// <summary>
    /// Backwards compatibility method for any existing references.
    /// </summary>
    public void OnQPerformed()
    {
        ToggleBook();
    }

    /// <summary>
    /// Adds a book GameObject to the book canvas, ensuring it is a child of the canvas for proper UI display.
    /// </summary>
    /// <param name="book">The book to assign</param>
    public void AddBook(GameObject book)
    {
        if (bookCanvas == null) bookCanvas = book;
    }

    /// <summary>
    /// Adds a Fader component to the UIManager for scene transitions. If a Fader is already assigned, it will not be replaced.
    /// </summary>
    /// <param name="fader">The fader to assign</param>
    public void AddFader(Fader fader)
    {
        if (_fader == null) _fader = fader;
    }

    /// <summary>
    /// Displays an informative popup with a message, a button to dismiss, and visual feedback via DOTween.
    /// </summary>
    /// <param name="message">The text message to display</param>
    /// <param name="onClose">Optional callback invoked when the popup is closed</param>
    public void UIInform(string message, System.Action onClose = null)
    {
        UIInform("Información", message, "Aceptar", onClose);
    }

    /// <summary>
    /// Displays an informative popup with a message, custom button text, and visual feedback via DOTween.
    /// </summary>
    /// <param name="message">The text message to display</param>
    /// <param name="buttonText">The text on the close button (e.g. 'Aceptar', 'Entendido', 'Cerrar')</param>
    /// <param name="onClose">Optional callback invoked when the popup is closed</param>
    public void UIInform(string message, string buttonText, System.Action onClose = null)
    {
        UIInform("Información", message, buttonText, onClose);
    }

    /// <summary>
    /// Displays an informative popup with title, message, custom button text, and visual feedback via DOTween.
    /// </summary>
    /// <param name="title">The title/header of the popup</param>
    /// <param name="message">The text message to display</param>
    /// <param name="buttonText">The text on the close button</param>
    /// <param name="onClose">Optional callback invoked when the popup is closed</param>
    public void UIInform(string title, string message, string buttonText, System.Action onClose = null)
    {
        if (_informPopup != null)
        {
            _informPopup.Show(title, message, buttonText, onClose);
        }
        else
        {
            Debug.LogError("[UIManager] Could not show UIInform: No UIInformPopup assigned. Please assign it in the UIManager Inspector.");
        }
    }

    /// <summary>
    /// Assigns a UIInformPopup instance to this UIManager.
    /// </summary>
    /// <param name="popup">The popup to assign</param>
    public void AddInformPopup(UIInformPopup popup)
    {
        if (_informPopup == null) _informPopup = popup;
    }
}

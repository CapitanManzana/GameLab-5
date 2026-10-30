using System.Collections;
using TMPro;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Controls displaying and toggling the tutorial popup using the UIManager.UIInform (UIInformPopup) system
/// when the scene starts and whenever the player presses the H key.
/// Properly manages subscription to InputManager and direct input fallbacks to guarantee
/// that pressing H toggles the popup under all gameplay circumstances.
/// </summary>
public class tutorialScript : MonoBehaviour
{
    [Header("Tutorial UIInform Settings")]
    [Tooltip("Automatically display the tutorial popup when entering the scene.")]
    [SerializeField] private bool _showOnStart = true;

    [Tooltip("Title displayed at the top of the UIInform popup.")]
    [SerializeField] private string _tutorialTitle = "Controls";

    [Tooltip("Message displayed inside the UIInform popup.")]
    [SerializeField, TextArea(4, 10)] private string _tutorialMessage =
        "Press WASD to move.\n\nPress E to Interact.\n\nPress Q to open Scrapbook.\n\nPress H to show/hide controls.";

    [Tooltip("Label on the confirmation button of the UIInform popup.")]
    [SerializeField] private string _closeButtonText = "OK";

    private static bool _hasShownTutorialThisSession = false;
    private int _lastToggleFrame = -1;
    private float _lastToggleTime = -1f;

    /// <summary>
    /// Resets the tutorial shown flag (e.g. when starting a brand new game from the Main Menu).
    /// </summary>
    public static void ResetTutorialStatus()
    {
        _hasShownTutorialThisSession = false;
    }

    private void Awake()
    {
        // Hide any legacy child visuals (e.g. Blackground, TutorialText) while keeping this GameObject active
        // so H key handling remains active at all times.
        TMP_Text legacyText = GetComponentInChildren<TMP_Text>(true);
        if (legacyText != null && !string.IsNullOrWhiteSpace(legacyText.text) && string.IsNullOrWhiteSpace(_tutorialMessage))
        {
            _tutorialMessage = legacyText.text.Trim();
        }

        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            if (child != null && child.gameObject.activeSelf)
            {
                child.gameObject.SetActive(false);
            }
        }
    }

    private void OnEnable()
    {
        if (InputManager.Instance != null)
        {
            InputManager.Instance.OnHPressed -= ToggleTutorial;
            InputManager.Instance.OnHPressed += ToggleTutorial;
        }
    }

    private IEnumerator Start()
    {
        if (InputManager.Instance != null)
        {
            InputManager.Instance.OnHPressed -= ToggleTutorial;
            InputManager.Instance.OnHPressed += ToggleTutorial;
        }

        if (_showOnStart && !_hasShownTutorialThisSession)
        {
            _hasShownTutorialThisSession = true;
            // Wait one frame so UIManager and UIInformPopup finish initializing
            yield return null;
            ShowTutorial();
        }
    }

    private void Update()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null && kb.hKey.wasPressedThisFrame)
        {
            ToggleTutorial();
        }
#else
        if (Input.GetKeyDown(KeyCode.H))
        {
            ToggleTutorial();
        }
#endif
    }

    private void OnDisable()
    {
        if (InputManager.Instance != null)
        {
            InputManager.Instance.OnHPressed -= ToggleTutorial;
        }
    }

    private void OnDestroy()
    {
        if (InputManager.Instance != null)
        {
            InputManager.Instance.OnHPressed -= ToggleTutorial;
        }
    }

    /// <summary>
    /// Toggles the tutorial UIInformPopup open or closed when the player presses H.
    /// Uses frame guard to avoid duplicate invocations in the same frame from multiple input listeners.
    /// </summary>
    public void ToggleTutorial()
    {
        if (this == null) return;
        if (Time.frameCount == _lastToggleFrame) return;
        if (Time.unscaledTime - _lastToggleTime < 0.25f) return;

        _lastToggleFrame = Time.frameCount;
        _lastToggleTime = Time.unscaledTime;

        if (UIManager.Instance != null && UIManager.Instance.InformPopup != null)
        {
            if (UIManager.Instance.InformPopup.IsOpen)
            {
                UIManager.Instance.InformPopup.Close();
            }
            else
            {
                ShowTutorial();
            }
            return;
        }
    }

    /// <summary>
    /// Backwards compatibility forwarder.
    /// </summary>
    public void HideUI() => ToggleTutorial();

    /// <summary>
    /// Opens the tutorial using UIManager.Instance.UIInform.
    /// </summary>
    public void ShowTutorial()
    {
        if (UIManager.Instance == null) return;

        // Avoid opening over the Escape Menu or Book
        if (UIManager.Instance.IsEscapeMenuOpen || UIManager.Instance.IsBookOpen) return;

        UIManager.Instance.UIInform(_tutorialTitle, _tutorialMessage, _closeButtonText);
    }
}

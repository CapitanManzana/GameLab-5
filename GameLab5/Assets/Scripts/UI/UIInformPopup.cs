using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Informative popup modal with title, message text, and a confirmation button.
/// Includes visual feedback powered by DOTween (scale, fade, punch feedback).
/// All UI references are assigned by the user in the Inspector.
/// </summary>
public class UIInformPopup : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private RectTransform _panelRect;
    [SerializeField] private Image _backdrop;
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _messageText;
    [SerializeField] private Button _closeButton;
    [SerializeField] private TMP_Text _buttonText;

    [Header("Animation Settings")]
    [Tooltip("Duration of the entry animation in seconds.")]
    [SerializeField] private float _fadeInDuration = 0.35f;

    [Tooltip("Duration of the exit animation in seconds.")]
    [SerializeField] private float _fadeOutDuration = 0.2f;

    [Tooltip("Ease curve for the popup appearance.")]
    [SerializeField] private Ease _openEase = Ease.OutBack;

    [Tooltip("Ease curve for the popup dismissal.")]
    [SerializeField] private Ease _closeEase = Ease.InBack;

    [Tooltip("Target alpha for the dimmed background overlay.")]
    [SerializeField] private float _backdropMaxAlpha = 0.6f;

    private Action _onCloseCallback;
    private bool _isOpen = false;
    private int _openedFrame = -1;
    private float _openedTime = -1f;

    public bool IsOpen => _isOpen;

    private void Awake()
    {
        if (_closeButton != null)
        {
            _closeButton.onClick.RemoveAllListeners();
            _closeButton.onClick.AddListener(Close);
        }
    }

    private void Update()
    {
        if (!_isOpen) return;
        // Ignore input during the frame it opened and for a brief grace window to prevent accidental instant closure
        if (Time.frameCount <= _openedFrame || Time.unscaledTime - _openedTime < 0.2f) return;

#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || 
                kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame || 
                kb.eKey.wasPressedThisFrame)
            {
                Close();
            }
        }
#else
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || 
            Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape) || 
            Input.GetKeyDown(KeyCode.E))
        {
            Close();
        }
#endif
    }

    /// <summary>
    /// Displays the informative pop-up with visual feedback.
    /// </summary>
    /// <param name="title">Title text displayed at the top</param>
    /// <param name="message">Informative message content</param>
    /// <param name="buttonText">Label for the confirmation button</param>
    /// <param name="onClose">Callback executed after the popup closes</param>
    public void Show(string title, string message, string buttonText = "OK", Action onClose = null)
    {
        if (_isOpen) return;
        _isOpen = true;
        _openedFrame = Time.frameCount;
        _openedTime = Time.unscaledTime;
        _onCloseCallback = onClose;

        gameObject.SetActive(true);

        if (_titleText != null) _titleText.text = string.IsNullOrEmpty(title) ? "Information" : title;
        if (_messageText != null) _messageText.text = message;
        if (_buttonText != null) _buttonText.text = string.IsNullOrEmpty(buttonText) ? "OK" : buttonText;

        // Stop player momentum and unlock cursor for user interaction
        PlayerController.Instance?.StopMovement();
        CursorHelper.UnlockCursor();

        if (InputManager.Instance != null)
        {
            InputManager.Instance.DisablePlayerInput();
            InputManager.Instance.EnableUIInput();
            InputManager.Instance.EnableInteractInput();
        }

        KillTweens();

        // Initialize state for opening animation
        if (_canvasGroup != null)
        {
            _canvasGroup.alpha = 0f;
            _canvasGroup.blocksRaycasts = true;
            _canvasGroup.interactable = true;
            _canvasGroup.DOFade(1f, _fadeInDuration * 0.75f).SetUpdate(true).SetLink(gameObject);
        }

        // 1. Backdrop fade in
        if (_backdrop != null)
        {
            _backdrop.color = new Color(_backdrop.color.r, _backdrop.color.g, _backdrop.color.b, 0f);
            _backdrop.DOFade(_backdropMaxAlpha, _fadeInDuration).SetUpdate(true).SetLink(gameObject);
        }

        // 2. Panel bouncy scale-up entrance
        if (_panelRect != null)
        {
            _panelRect.localScale = Vector3.one * 0.7f;
            _panelRect.DOScale(Vector3.one, _fadeInDuration).SetEase(_openEase).SetUpdate(true).SetLink(gameObject);
        }

        // 3. Subtle button attention pulse
        if (_closeButton != null)
        {
            _closeButton.transform.localScale = Vector3.one;
            DOVirtual.DelayedCall(_fadeInDuration * 0.7f, () =>
            {
                if (_isOpen && _closeButton != null)
                {
                    _closeButton.transform.DOPunchScale(new Vector3(0.08f, 0.08f, 0f), 0.25f, 6, 0.5f)
                        .SetUpdate(true)
                        .SetLink(gameObject);
                }
            }).SetUpdate(true).SetLink(gameObject);
        }
    }

    /// <summary>
    /// Closes the pop-up with visual feedback and restores gameplay state.
    /// </summary>
    public void Close()
    {
        if (!_isOpen) return;
        _isOpen = false;

        KillTweens();

        // 1. Button click punch feedback
        if (_closeButton != null)
        {
            _closeButton.transform.DOPunchScale(new Vector3(-0.15f, -0.15f, 0f), 0.15f, 8, 1f)
                .SetUpdate(true)
                .SetLink(gameObject);
        }

        // 2. Backdrop fade out
        if (_backdrop != null)
        {
            _backdrop.DOFade(0f, _fadeOutDuration).SetUpdate(true).SetLink(gameObject);
        }

        // 3. Panel scale down exit
        if (_panelRect != null)
        {
            _panelRect.DOScale(Vector3.one * 0.75f, _fadeOutDuration).SetEase(_closeEase).SetUpdate(true).SetLink(gameObject);
        }

        if (_canvasGroup != null)
        {
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;
            _canvasGroup.DOFade(0f, _fadeOutDuration).SetUpdate(true).SetLink(gameObject).OnComplete(OnCloseAnimationComplete);
        }
        else
        {
            DOVirtual.DelayedCall(_fadeOutDuration, OnCloseAnimationComplete).SetUpdate(true).SetLink(gameObject);
        }
    }

    private void OnCloseAnimationComplete()
    {
        gameObject.SetActive(false);

        // Restore player exploration input unless the Book or Escape Menu is actively open
        if (UIManager.Instance == null || (!UIManager.Instance.IsBookOpen && !UIManager.Instance.IsEscapeMenuOpen))
        {
            CursorHelper.LockCursor(fromUserGesture: true);

            if (InputManager.Instance != null)
            {
                InputManager.Instance.EnablePlayerInput();
                InputManager.Instance.DisableUIInput();
                InputManager.Instance.DisableInteractInput();
            }
        }

        Action callback = _onCloseCallback;
        _onCloseCallback = null;
        callback?.Invoke();
    }

    private void KillTweens()
    {
        _canvasGroup?.DOKill();
        _panelRect?.DOKill();
        _backdrop?.DOKill();
        _closeButton?.transform.DOKill();
    }

    private void OnDestroy()
    {
        KillTweens();
    }
}

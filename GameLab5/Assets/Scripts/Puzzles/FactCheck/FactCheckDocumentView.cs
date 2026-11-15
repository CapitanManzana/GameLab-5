using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Controls the UI presentation and DOTween focus/unfocus transitions for a single paper document
/// (either the Newspaper or the Teacher's Letter) inside <see cref="FactCheckPuzzle"/>.
/// Clicking an unfocused document brings it to the front and scales it up smoothly.
/// </summary>
[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(CanvasGroup))]
public class FactCheckDocumentView : MonoBehaviour, IPointerClickHandler
{
    [Header("Focused Transform State")]
    [Tooltip("Anchored position when this document is actively focused.")]
    [SerializeField] private Vector2 _focusedPosition = new Vector2(-80f, 0f);

    [Tooltip("Uniform scale when this document is actively focused.")]
    [SerializeField] private float _focusedScale = 1.05f;

    [Tooltip("Z rotation angle (in degrees) when this document is actively focused.")]
    [SerializeField] private float _focusedRotationZ = 0f;

    [Tooltip("CanvasGroup alpha when this document is actively focused.")]
    [SerializeField] private float _focusedAlpha = 1f;

    [Header("Unfocused Transform State")]
    [Tooltip("Anchored position when this document is in the background.")]
    [SerializeField] private Vector2 _unfocusedPosition = new Vector2(260f, -20f);

    [Tooltip("Uniform scale when this document is in the background.")]
    [SerializeField] private float _unfocusedScale = 0.78f;

    [Tooltip("Z rotation angle (in degrees) when this document is in the background.")]
    [SerializeField] private float _unfocusedRotationZ = -4.5f;

    [Tooltip("CanvasGroup alpha when this document is in the background.")]
    [SerializeField] private float _unfocusedAlpha = 0.88f;

    [Header("Tween Settings")]
    [Tooltip("Duration in seconds for the DOTween focus swap animation.")]
    [SerializeField] private float _tweenDuration = 0.38f;

    [Tooltip("Easing curve used when transitioning between focused and unfocused states.")]
    [SerializeField] private Ease _tweenEase = Ease.OutCubic;

    [Header("Optional Tint")]
    [SerializeField] private Image _paperBackground;
    [SerializeField] private Color _focusedPaperColor = new Color(0.96f, 0.93f, 0.85f, 1f);
    [SerializeField] private Color _unfocusedPaperColor = new Color(0.80f, 0.77f, 0.70f, 1f);

    private RectTransform _rectTransform;
    private CanvasGroup _canvasGroup;
    private bool _isFocused = false;

    public event Action<FactCheckDocumentView> OnFocusRequested;

    public bool IsFocused => _isFocused;
    public RectTransform RectTransform => _rectTransform != null ? _rectTransform : (_rectTransform = GetComponent<RectTransform>());
    public CanvasGroup CanvasGroup => _canvasGroup != null ? _canvasGroup : (_canvasGroup = GetComponent<CanvasGroup>());

    private void Awake()
    {
        EnsureComponents();
    }

    private void OnDisable()
    {
        KillTweens();
    }

    public void EnsureComponents()
    {
        if (_rectTransform == null) _rectTransform = GetComponent<RectTransform>();
        if (_canvasGroup == null) _canvasGroup = GetComponent<CanvasGroup>();
        if (_paperBackground == null) TryGetComponent(out _paperBackground);
    }

    /// <summary>
    /// Configures the layout targets for focused and unfocused states.
    /// </summary>
    public void ConfigurePose(
        Vector2 focusedPos,
        float focusedScale,
        float focusedRotZ,
        Vector2 unfocusedPos,
        float unfocusedScale,
        float unfocusedRotZ,
        Color focusedColor,
        Color unfocusedColor)
    {
        _focusedPosition = focusedPos;
        _focusedScale = focusedScale;
        _focusedRotationZ = focusedRotZ;
        _unfocusedPosition = unfocusedPos;
        _unfocusedScale = unfocusedScale;
        _unfocusedRotationZ = unfocusedRotZ;
        _focusedPaperColor = focusedColor;
        _unfocusedPaperColor = unfocusedColor;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!_isFocused)
        {
            RequestFocus();
        }
    }

    public void RequestFocus()
    {
        OnFocusRequested?.Invoke(this);
    }

    /// <summary>
    /// Applies or animates the focused/unfocused state using DOTween.
    /// When focused, moves this document in front of the sibling paper via SetAsLastSibling().
    /// </summary>
    public void SetFocusState(bool focused, bool instant = false)
    {
        EnsureComponents();
        _isFocused = focused;

        if (_isFocused)
        {
            transform.SetAsLastSibling();
        }

        Vector2 targetPos = _isFocused ? _focusedPosition : _unfocusedPosition;
        Vector3 targetScale = Vector3.one * (_isFocused ? _focusedScale : _unfocusedScale);
        Quaternion targetRot = Quaternion.Euler(0f, 0f, _isFocused ? _focusedRotationZ : _unfocusedRotationZ);
        float targetAlpha = _isFocused ? _focusedAlpha : _unfocusedAlpha;
        Color targetPaperColor = _isFocused ? _focusedPaperColor : _unfocusedPaperColor;

        KillTweens();

        if (instant || !gameObject.activeInHierarchy)
        {
            _rectTransform.anchoredPosition = targetPos;
            _rectTransform.localScale = targetScale;
            _rectTransform.localRotation = targetRot;
            if (_canvasGroup != null) _canvasGroup.alpha = targetAlpha;
            if (_paperBackground != null) _paperBackground.color = targetPaperColor;
            return;
        }

        _rectTransform.DOAnchorPos(targetPos, _tweenDuration).SetEase(_tweenEase).SetUpdate(true);
        _rectTransform.DOScale(targetScale, _tweenDuration).SetEase(_tweenEase).SetUpdate(true);
        _rectTransform.DOLocalRotateQuaternion(targetRot, _tweenDuration).SetEase(_tweenEase).SetUpdate(true);

        if (_canvasGroup != null)
        {
            _canvasGroup.DOFade(targetAlpha, _tweenDuration).SetEase(_tweenEase).SetUpdate(true);
        }

        if (_paperBackground != null)
        {
            _paperBackground.DOColor(targetPaperColor, _tweenDuration).SetEase(_tweenEase).SetUpdate(true);
        }
    }

    public void KillTweens()
    {
        if (_rectTransform != null) _rectTransform.DOKill();
        if (_canvasGroup != null) _canvasGroup.DOKill();
        if (_paperBackground != null) _paperBackground.DOKill();
    }
}

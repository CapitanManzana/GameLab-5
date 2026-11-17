using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using DG.Tweening;

/* =========================================================================================================
 * MENU BUTTON FEEDBACK
 * =========================================================================================================
 * Provides smooth hover, press, and selected-tab visual feedback using DOTween:
 * - Scales the button slightly on hover and squishes on press.
 * - Tints the button's TMP_Text (and optional background Image) on hover / selection.
 * - Supports a persistent "selected" state for navigation tabs (e.g. left page of the book menu).
 * =========================================================================================================
 */
[RequireComponent(typeof(Button))]
public class MenuButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [Header("Scale Settings")]
    [SerializeField] private float _hoverScale = 1.06f;
    [SerializeField] private float _pressScale = 0.94f;
    [SerializeField] private float _selectedScale = 1.04f;
    [SerializeField] private float _tweenDuration = 0.12f;

    [Header("Text Color Settings")]
    [SerializeField] private Color _hoverTextColor = new Color(0.55f, 0.22f, 0.05f, 1f);
    [SerializeField] private Color _selectedTextColor = new Color(0.55f, 0.22f, 0.05f, 1f);

    private Button _button;
    private TMP_Text _label;
    private Image _background;
    private Color _baseTextColor = Color.black;
    private Color _baseBgColor = Color.clear;
    private bool _hasBaseTextColor = false;
    private bool _hasBaseBgColor = false;
    private bool _isHovered = false;
    private bool _isPressed = false;
    private bool _isSelected = false;

    private void Awake()
    {
        CacheComponents();
    }

    private void OnEnable()
    {
        CacheComponents();
        ApplyVisualState(instant: true);
    }

    private void OnDisable()
    {
        transform.DOKill();
        transform.localScale = Vector3.one;
        _isHovered = false;
        _isPressed = false;
        if (_label != null && _hasBaseTextColor)
        {
            _label.DOKill();
            _label.color = _isSelected ? _selectedTextColor : _baseTextColor;
        }
        if (_background != null)
        {
            _background.DOKill();
        }
    }

    private void OnDestroy()
    {
        transform.DOKill();
        if (_label != null) _label.DOKill();
        if (_background != null) _background.DOKill();
    }

    private void CacheComponents()
    {
        if (_button == null) _button = GetComponent<Button>();
        if (_label == null) _label = GetComponentInChildren<TMP_Text>(true);
        if (_background == null) _background = GetComponent<Image>();

        if (_label != null && !_hasBaseTextColor)
        {
            _baseTextColor = _label.color;
            _hasBaseTextColor = true;
        }

        if (_background != null && !_hasBaseBgColor)
        {
            _baseBgColor = _background.color;
            _hasBaseBgColor = true;
        }
    }

    public void SetSelected(bool selected)
    {
        CacheComponents();
        if (_isSelected == selected) return;
        _isSelected = selected;
        ApplyVisualState(instant: false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_button != null && !_button.interactable) return;
        _isHovered = true;
        ApplyVisualState(instant: false);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _isHovered = false;
        _isPressed = false;
        ApplyVisualState(instant: false);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (_button != null && !_button.interactable) return;
        _isPressed = true;
        ApplyVisualState(instant: false);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        _isPressed = false;
        ApplyVisualState(instant: false);
    }

    private void ApplyVisualState(bool instant)
    {
        float targetScale = 1f;
        if (_isPressed)
            targetScale = _pressScale;
        else if (_isHovered)
            targetScale = _hoverScale;
        else if (_isSelected)
            targetScale = _selectedScale;

        Color targetTextColor = _baseTextColor;
        if (_isSelected)
            targetTextColor = _selectedTextColor;
        else if (_isHovered || _isPressed)
            targetTextColor = _hoverTextColor;

        float duration = instant ? 0f : _tweenDuration;

        transform.DOKill();
        if (duration <= 0f)
        {
            transform.localScale = Vector3.one * targetScale;
        }
        else
        {
            transform.DOScale(targetScale, duration).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
        }

        if (_label != null && _hasBaseTextColor)
        {
            _label.DOKill();
            if (duration <= 0f)
            {
                _label.color = targetTextColor;
            }
            else
            {
                _label.DOColor(targetTextColor, duration).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(_label.gameObject);
            }
        }

        if (_background != null && _hasBaseBgColor && _baseBgColor.a > 0.01f)
        {
            Color targetBgColor = _baseBgColor;
            if (_isPressed)
                targetBgColor = new Color(_baseBgColor.r, _baseBgColor.g, _baseBgColor.b, Mathf.Clamp01(_baseBgColor.a * 1.8f));
            else if (_isHovered || _isSelected)
                targetBgColor = new Color(_baseBgColor.r, _baseBgColor.g, _baseBgColor.b, Mathf.Clamp01(_baseBgColor.a * 1.45f));

            _background.DOKill();
            if (duration <= 0f)
            {
                _background.color = targetBgColor;
            }
            else
            {
                _background.DOColor(targetBgColor, duration).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(_background.gameObject);
            }
        }
    }
}

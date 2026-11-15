using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Represents a single clickable blank space ("_______") inside the prayer/poem of <see cref="SamiNotePuzzle"/>.
/// Clicking an unsolved blank opens the floating 3-option Sámi word bar above this slot.
/// Once solved, displays the correct Sámi word (and transcribes it on hover).
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class SamiNoteBlankSlot : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Blank Slot Options (3 Sámi Words)")]
    [Tooltip("The 3 Sámi word choices displayed when the player clicks this blank space.")]
    [SerializeField] private List<SamiNoteOptionData> _options = new List<SamiNoteOptionData>();

    [Header("UI References")]
    [Tooltip("TextMeshPro component showing either the blank underline or the filled word.")]
    [SerializeField] private TMP_Text _slotText;

    [Tooltip("Background highlight Image behind the blank space.")]
    [SerializeField] private Image _highlightImage;

    [Header("Visual Colors")]
    [SerializeField] private string _emptyPlaceholder = "___________";
    [SerializeField] private Color _emptyTextColor = new Color(0.25f, 0.22f, 0.20f, 0.85f);
    [SerializeField] private Color _activeTextColor = new Color(0.42f, 0.20f, 0.62f, 1f);
    [SerializeField] private Color _solvedSamiTextColor = new Color(0.32f, 0.16f, 0.50f, 1f);
    [SerializeField] private Color _solvedTranscribedTextColor = new Color(0.16f, 0.42f, 0.24f, 1f);

    [SerializeField] private Color _normalHighlightColor = new Color(0.55f, 0.38f, 0.78f, 0.08f);
    [SerializeField] private Color _hoverHighlightColor = new Color(0.55f, 0.38f, 0.78f, 0.24f);
    [SerializeField] private Color _activeHighlightColor = new Color(0.95f, 0.82f, 0.22f, 0.45f);
    [SerializeField] private Color _solvedHighlightColor = new Color(0.28f, 0.72f, 0.42f, 0.20f);

    private RectTransform _rectTransform;
    private bool _isSolved = false;
    private bool _isActiveSlot = false;
    private bool _isHovered = false;
    private SamiNoteOptionData _solvedOption;

    public event Action<SamiNoteBlankSlot> OnBlankSlotClicked;

    public RectTransform RectTransform => _rectTransform != null ? _rectTransform : (_rectTransform = GetComponent<RectTransform>());
    public IReadOnlyList<SamiNoteOptionData> Options => _options;
    public bool IsSolved => _isSolved;
    public bool IsActiveSlot => _isActiveSlot;

    private void Awake()
    {
        AutoFindReferences();
        RefreshVisualStateImmediate();
    }

    private void OnEnable()
    {
        RefreshVisualStateImmediate();
    }

    private void OnDisable()
    {
        KillTweens();
    }

    public void AutoFindReferences()
    {
        if (_rectTransform == null) _rectTransform = GetComponent<RectTransform>();
        if (_highlightImage == null) TryGetComponent(out _highlightImage);
        if (_slotText == null) _slotText = GetComponentInChildren<TMP_Text>(true);
    }

    public void ConfigureOptions(List<SamiNoteOptionData> options)
    {
        _options = options ?? new List<SamiNoteOptionData>();
        AutoFindReferences();
        RefreshVisualStateImmediate();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (_isSolved) return;
        OnBlankSlotClicked?.Invoke(this);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _isHovered = true;

        if (_isSolved && _solvedOption != null)
        {
            ShowSolvedTranscribedOnHover();
            return;
        }

        if (!_isActiveSlot)
        {
            AnimateHighlight(_hoverHighlightColor, 1.03f, 0.15f);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _isHovered = false;

        if (_isSolved)
        {
            RefreshVisualStateImmediate();
            return;
        }

        if (!_isActiveSlot)
        {
            AnimateHighlight(_normalHighlightColor, 1f, 0.15f);
        }
    }

    public void SetActiveSlot(bool active)
    {
        if (_isSolved) return;
        _isActiveSlot = active;

        if (_isActiveSlot)
        {
            if (_slotText != null) _slotText.color = _activeTextColor;
            AnimateHighlight(_activeHighlightColor, 1.05f, 0.18f);
        }
        else
        {
            if (_slotText != null) _slotText.color = _emptyTextColor;
            Color bg = _isHovered ? _hoverHighlightColor : _normalHighlightColor;
            AnimateHighlight(bg, 1f, 0.18f);
        }
    }

    public void MarkSolved(SamiNoteOptionData chosenOption = null, bool animate = true)
    {
        if (chosenOption == null && _options != null)
        {
            for (int i = 0; i < _options.Count; i++)
            {
                if (_options[i] != null && _options[i].isCorrect)
                {
                    chosenOption = _options[i];
                    break;
                }
            }
        }

        _solvedOption = chosenOption;
        _isSolved = true;
        _isActiveSlot = false;

        KillTweens();
        RefreshVisualStateImmediate();

        if (animate && gameObject.activeInHierarchy && _rectTransform != null)
        {
            _rectTransform.localScale = Vector3.one;
            _rectTransform.DOPunchScale(new Vector3(0.08f, 0.12f, 0f), 0.32f, 8, 0.6f).SetUpdate(true);
        }
    }

    public void ResetSlot()
    {
        _isSolved = false;
        _isActiveSlot = false;
        _isHovered = false;
        _solvedOption = null;

        KillTweens();
        RefreshVisualStateImmediate();
    }

    private void ShowSolvedTranscribedOnHover()
    {
        if (_solvedOption == null || _slotText == null) return;

        string fallback = !string.IsNullOrEmpty(_solvedOption.fallbackMeaning)
            ? _solvedOption.fallbackMeaning
            : _solvedOption.samiWord;

        if (_solvedOption.localizedMeaning != null && !_solvedOption.localizedMeaning.IsEmpty)
        {
            var op = _solvedOption.localizedMeaning.GetLocalizedStringAsync();
            if (op.IsDone && !string.IsNullOrEmpty(op.Result))
            {
                _slotText.text = op.Result;
            }
            else
            {
                _slotText.text = fallback;
                op.Completed += handle =>
                {
                    if (_isHovered && _slotText != null && !string.IsNullOrEmpty(handle.Result))
                    {
                        _slotText.text = handle.Result;
                    }
                };
            }
        }
        else
        {
            _slotText.text = fallback;
        }

        _slotText.color = _solvedTranscribedTextColor;
        _slotText.fontStyle = FontStyles.Italic | FontStyles.Underline;
    }

    public void RefreshVisualStateImmediate()
    {
        if (_rectTransform != null)
        {
            _rectTransform.localScale = Vector3.one;
        }

        if (_slotText != null)
        {
            if (_isSolved && _solvedOption != null)
            {
                _slotText.text = _solvedOption.samiWord;
                _slotText.color = _solvedSamiTextColor;
                _slotText.fontStyle = FontStyles.Bold | FontStyles.Italic | FontStyles.Underline;
            }
            else
            {
                _slotText.text = _emptyPlaceholder;
                _slotText.color = _isActiveSlot ? _activeTextColor : _emptyTextColor;
                _slotText.fontStyle = FontStyles.Normal;
            }
        }

        if (_highlightImage != null)
        {
            if (_isSolved)
            {
                _highlightImage.color = _solvedHighlightColor;
            }
            else if (_isActiveSlot)
            {
                _highlightImage.color = _activeHighlightColor;
            }
            else if (_isHovered)
            {
                _highlightImage.color = _hoverHighlightColor;
            }
            else
            {
                _highlightImage.color = _normalHighlightColor;
            }
        }
    }

    private void AnimateHighlight(Color targetColor, float targetScale, float duration)
    {
        if (_highlightImage != null)
        {
            _highlightImage.DOKill();
            _highlightImage.DOColor(targetColor, duration).SetEase(Ease.OutQuad).SetUpdate(true);
        }

        if (_rectTransform != null)
        {
            _rectTransform.DOKill();
            _rectTransform.DOScale(targetScale, duration).SetEase(Ease.OutQuad).SetUpdate(true);
        }
    }

    private void KillTweens()
    {
        if (_highlightImage != null) _highlightImage.DOKill();
        if (_rectTransform != null) _rectTransform.DOKill();
    }
}

using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

/// <summary>
/// Defines whether a clickable phrase belongs to the Teacher's Letter (a claim to verify)
/// or to the Newspaper article (factual evidence used to debunk a false claim).
/// </summary>
public enum FactCheckPhraseRole
{
    LetterClaim = 0,
    NewspaperEvidence = 1
}

/// <summary>
/// Interactive UI phrase element used in <see cref="FactCheckPuzzle"/>.
/// Handles localization, hover/selection/correction/error visual feedback via DOTween,
/// and notifies the puzzle controller when clicked.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class FactCheckPhraseButton : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Phrase Identity")]
    [Tooltip("Role of this phrase: LetterClaim (statement in the teacher's letter) or NewspaperEvidence (fact in the newspaper).")]
    [SerializeField] private FactCheckPhraseRole _role = FactCheckPhraseRole.LetterClaim;

    [Tooltip("Correlation ID linking a false claim in the letter with its contradicting evidence in the newspaper (e.g., 'claim_heating').")]
    [SerializeField] private string _pairId = "claim_1";

    [Tooltip("For LetterClaim phrases: true if this sentence is a lie that must be debunked; false if it is an accurate/distractor sentence.")]
    [SerializeField] private bool _isFalseClaim = true;

    [Header("Localization")]
    [Tooltip("LocalizedString reference in the 'UI' String Table for this phrase.")]
    [SerializeField] private LocalizedString _localizedText;

    [Tooltip("Fallback English text displayed if localization is not yet initialized.")]
    [TextArea(2, 4)]
    [SerializeField] private string _fallbackText = "Sample phrase text.";

    [Header("UI References")]
    [Tooltip("TextMeshProUGUI component rendering the phrase text.")]
    [SerializeField] private TMP_Text _textComponent;

    [Tooltip("Background or highlight Image behind the phrase.")]
    [SerializeField] private Image _highlightImage;

    [Tooltip("Optional graphic (e.g., red strikethrough line or 'DEBUNKED' stamp) shown when corrected.")]
    [SerializeField] private GameObject _correctedMarkObject;

    [Header("Visual Feedback Colors")]
    [SerializeField] private Color _normalHighlightColor = new Color(0f, 0f, 0f, 0f);
    [SerializeField] private Color _hoverHighlightColor = new Color(0.85f, 0.72f, 0.35f, 0.25f);
    [SerializeField] private Color _selectedHighlightColor = new Color(0.95f, 0.75f, 0.18f, 0.48f);
    [SerializeField] private Color _correctedHighlightColor = new Color(0.22f, 0.68f, 0.36f, 0.32f);
    [SerializeField] private Color _errorHighlightColor = new Color(0.88f, 0.22f, 0.22f, 0.55f);

    [SerializeField] private Color _normalTextColor = new Color(0.16f, 0.14f, 0.12f, 1f);
    [SerializeField] private Color _correctedTextColor = new Color(0.55f, 0.14f, 0.14f, 1f);

    private LocalizeStringEvent _localizeStringEvent;
    private RectTransform _rectTransform;
    private RectTransform _textRectTransform;
    private Vector2 _initialTextAnchoredPos;
    private bool _initialTextPosCached = false;

    private bool _isSelected = false;
    private bool _isCorrected = false;
    private bool _isHovered = false;
    private bool _isPlayingError = false;

    public event Action<FactCheckPhraseButton> OnPhraseClicked;

    #region Public Properties
    public FactCheckPhraseRole Role => _role;
    public string PairId => _pairId != null ? _pairId.Trim() : string.Empty;
    public bool IsFalseClaim => _isFalseClaim;
    public bool IsSelected => _isSelected;
    public bool IsCorrected => _isCorrected;
    public TMP_Text TextComponent => _textComponent;
    #endregion

    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
        AutoFindReferences();
        SetupLocalization();
        ApplyVisualStateImmediate();
    }

    private void OnEnable()
    {
        AutoFindReferences();
        if (_textRectTransform != null && !_initialTextPosCached)
        {
            _initialTextAnchoredPos = _textRectTransform.anchoredPosition;
            _initialTextPosCached = true;
        }
        RefreshLocalizedText();
        ApplyVisualStateImmediate();
    }

    private void OnDisable()
    {
        _isHovered = false;
        _isPlayingError = false;
        KillTweens();
        if (_rectTransform != null)
        {
            _rectTransform.localScale = Vector3.one;
        }
        if (_textRectTransform != null && _initialTextPosCached)
        {
            _textRectTransform.anchoredPosition = _initialTextAnchoredPos;
        }
    }

    public void AutoFindReferences()
    {
        if (_rectTransform == null)
        {
            _rectTransform = GetComponent<RectTransform>();
        }

        if (_highlightImage == null)
        {
            TryGetComponent(out _highlightImage);
        }

        if (_textComponent == null)
        {
            _textComponent = GetComponentInChildren<TMP_Text>(true);
        }

        if (_textComponent != null && _textRectTransform == null)
        {
            _textRectTransform = _textComponent.rectTransform;
            if (_textRectTransform != null && !_initialTextPosCached)
            {
                _initialTextAnchoredPos = _textRectTransform.anchoredPosition;
                _initialTextPosCached = true;
            }
        }

        if (_correctedMarkObject == null)
        {
            Transform mark = transform.Find("CorrectedMark");
            if (mark != null)
            {
                _correctedMarkObject = mark.gameObject;
            }
        }
    }

    /// <summary>
    /// Configures this phrase programmatically (used by the Editor setup builder or runtime initialization).
    /// </summary>
    public void Configure(
        FactCheckPhraseRole role,
        string pairId,
        bool isFalseClaim,
        string tableName,
        string entryKey,
        string fallbackText)
    {
        _role = role;
        _pairId = pairId;
        _isFalseClaim = isFalseClaim;
        _fallbackText = fallbackText;
        _localizedText = new LocalizedString(tableName, entryKey);

        AutoFindReferences();
        if (_textComponent != null && !string.IsNullOrEmpty(_fallbackText))
        {
            _textComponent.text = _fallbackText;
        }

        SetupLocalization();
        ApplyVisualStateImmediate();
    }

    private void SetupLocalization()
    {
        if (_textComponent == null) return;

        if (!string.IsNullOrEmpty(_fallbackText) && string.IsNullOrEmpty(_textComponent.text))
        {
            _textComponent.text = _fallbackText;
        }

        if (_localizedText == null || _localizedText.IsEmpty) return;

        if (_localizeStringEvent == null)
        {
            _localizeStringEvent = _textComponent.GetComponent<LocalizeStringEvent>();
            if (_localizeStringEvent == null)
            {
                _localizeStringEvent = _textComponent.gameObject.AddComponent<LocalizeStringEvent>();
            }
        }

        _localizeStringEvent.StringReference = _localizedText;
        _localizeStringEvent.OnUpdateString.RemoveListener(HandleLocalizedTextUpdated);
        _localizeStringEvent.OnUpdateString.AddListener(HandleLocalizedTextUpdated);
    }

    public void RefreshLocalizedText()
    {
        if (_localizeStringEvent != null && !_localizeStringEvent.StringReference.IsEmpty)
        {
            _localizeStringEvent.RefreshString();
        }
        else if (_textComponent != null && !string.IsNullOrEmpty(_fallbackText))
        {
            _textComponent.text = _fallbackText;
        }
    }

    private void HandleLocalizedTextUpdated(string value)
    {
        if (_textComponent != null && !string.IsNullOrEmpty(value))
        {
            _textComponent.text = value;
        }
    }

    #region Pointer Events
    public void OnPointerClick(PointerEventData eventData)
    {
        if (_isCorrected || _isPlayingError) return;
        OnPhraseClicked?.Invoke(this);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_isCorrected || _isPlayingError) return;
        _isHovered = true;

        if (!_isSelected)
        {
            AnimateHighlight(_hoverHighlightColor, 1.015f, 0.15f);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _isHovered = false;
        if (_isCorrected || _isPlayingError) return;

        if (!_isSelected)
        {
            AnimateHighlight(_normalHighlightColor, 1f, 0.15f);
        }
    }
    #endregion

    #region State Control
    public void SetSelected(bool selected)
    {
        if (_isCorrected) return;

        _isSelected = selected;
        _isPlayingError = false;

        if (_isSelected)
        {
            AnimateHighlight(_selectedHighlightColor, 1.025f, 0.18f);
        }
        else
        {
            Color targetColor = _isHovered ? _hoverHighlightColor : _normalHighlightColor;
            float targetScale = _isHovered ? 1.015f : 1f;
            AnimateHighlight(targetColor, targetScale, 0.18f);
        }
    }

    public void MarkCorrected(bool animate = true)
    {
        _isCorrected = true;
        _isSelected = false;
        _isPlayingError = false;

        KillTweens();

        if (_correctedMarkObject != null)
        {
            _correctedMarkObject.SetActive(true);
        }

        if (_textComponent != null)
        {
            if (_role == FactCheckPhraseRole.LetterClaim)
            {
                _textComponent.fontStyle |= FontStyles.Strikethrough;
                _textComponent.color = _correctedTextColor;
            }
            else
            {
                _textComponent.fontStyle |= FontStyles.Underline;
            }
        }

        if (animate && gameObject.activeInHierarchy)
        {
            if (_highlightImage != null)
            {
                _highlightImage.DOColor(_correctedHighlightColor, 0.25f).SetEase(Ease.OutQuad).SetUpdate(true);
            }

            if (_rectTransform != null)
            {
                _rectTransform.localScale = Vector3.one;
                _rectTransform.DOPunchScale(new Vector3(0.04f, 0.06f, 0f), 0.3f, 8, 0.6f).SetUpdate(true);
            }
        }
        else
        {
            ApplyVisualStateImmediate();
        }
    }

    public void PlayErrorFeedback()
    {
        if (_isCorrected) return;

        _isSelected = false;
        _isPlayingError = true;

        KillTweens();

        if (_highlightImage != null)
        {
            Color restColor = _isHovered ? _hoverHighlightColor : _normalHighlightColor;
            _highlightImage.color = _errorHighlightColor;
            _highlightImage
                .DOColor(restColor, 0.45f)
                .SetEase(Ease.OutQuad)
                .SetUpdate(true)
                .OnComplete(() => _isPlayingError = false);
        }
        else
        {
            _isPlayingError = false;
        }

        if (_rectTransform != null)
        {
            _rectTransform.localScale = Vector3.one;
        }

        // Shake the child TMP RectTransform (never the LayoutGroup-controlled button root) so layout never breaks
        if (_textRectTransform != null && _textRectTransform != _rectTransform)
        {
            if (!_initialTextPosCached)
            {
                _initialTextAnchoredPos = _textRectTransform.anchoredPosition;
                _initialTextPosCached = true;
            }

            _textRectTransform.DOKill();
            _textRectTransform
                .DOShakeAnchorPos(0.35f, new Vector2(10f, 0f), 20, 90f, false, true)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    if (_textRectTransform != null && _initialTextPosCached)
                    {
                        _textRectTransform.anchoredPosition = _initialTextAnchoredPos;
                    }
                    _isPlayingError = false;
                });
        }
        else if (_rectTransform != null)
        {
            _rectTransform
                .DOPunchScale(new Vector3(-0.04f, -0.04f, 0f), 0.35f, 10, 0.6f)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    if (_rectTransform != null) _rectTransform.localScale = Vector3.one;
                    _isPlayingError = false;
                });
        }
    }

    public void ResetPhrase()
    {
        _isSelected = false;
        _isCorrected = false;
        _isHovered = false;
        _isPlayingError = false;

        KillTweens();
        ApplyVisualStateImmediate();
    }

    private void ApplyVisualStateImmediate()
    {
        if (_rectTransform != null)
        {
            _rectTransform.localScale = Vector3.one;
        }
        if (_textRectTransform != null && _initialTextPosCached)
        {
            _textRectTransform.anchoredPosition = _initialTextAnchoredPos;
        }

        if (_correctedMarkObject != null)
        {
            _correctedMarkObject.SetActive(_isCorrected);
        }

        if (_textComponent != null)
        {
            _textComponent.fontStyle &= ~(FontStyles.Strikethrough | FontStyles.Underline);
            if (_isCorrected)
            {
                if (_role == FactCheckPhraseRole.LetterClaim)
                {
                    _textComponent.fontStyle |= FontStyles.Strikethrough;
                    _textComponent.color = _correctedTextColor;
                }
                else
                {
                    _textComponent.fontStyle |= FontStyles.Underline;
                    _textComponent.color = _normalTextColor;
                }
            }
            else
            {
                _textComponent.color = _normalTextColor;
            }
        }

        if (_highlightImage != null)
        {
            if (_isCorrected)
            {
                _highlightImage.color = _correctedHighlightColor;
            }
            else if (_isSelected)
            {
                _highlightImage.color = _selectedHighlightColor;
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
        if (_textRectTransform != null)
        {
            _textRectTransform.DOKill();
            if (_initialTextPosCached)
            {
                _textRectTransform.anchoredPosition = _initialTextAnchoredPos;
            }
        }
    }
    #endregion
}

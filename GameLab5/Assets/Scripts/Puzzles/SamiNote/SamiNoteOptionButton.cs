using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.UI;

/// <summary>
/// Serializable data for a single Sámi word choice in <see cref="SamiNoteBlankSlot"/>.
/// The word is always displayed in Northern Sámi by default, and transcribes to the active
/// GameLoc language only while the player hovers the mouse over the option.
/// </summary>
[Serializable]
public class SamiNoteOptionData
{
    [Tooltip("Word written in Sámi (never translated in resting state, e.g., 'Albmi').")]
    public string samiWord = "Albmi";

    [Tooltip("Localized transcription shown while hovering with the mouse (from the 'UI' String Table).")]
    public LocalizedString localizedMeaning;

    [Tooltip("Fallback translated meaning if Localization is not yet initialized.")]
    public string fallbackMeaning = "the sky";

    [Tooltip("True if this option is the correct word for the blank slot.")]
    public bool isCorrect = false;

    public SamiNoteOptionData() { }

    public SamiNoteOptionData(string samiWord, string tableName, string entryKey, string fallbackMeaning, bool isCorrect)
    {
        this.samiWord = samiWord;
        this.localizedMeaning = new LocalizedString(tableName, entryKey);
        this.fallbackMeaning = fallbackMeaning;
        this.isCorrect = isCorrect;
    }
}

/// <summary>
/// Interactive option button inside the floating 3-choice banner of <see cref="SamiNotePuzzle"/>.
/// Displays the word in Sámi by default, and smoothly transcribes it into the selected GameLoc language
/// using DOTween while the mouse cursor hovers over it.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class SamiNoteOptionButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [Header("UI References")]
    [Tooltip("TextMeshPro component displaying the Sámi word (or its localized transcription on hover).")]
    [SerializeField] private TMP_Text _wordText;

    [Tooltip("Optional background highlight Image behind the word.")]
    [SerializeField] private Image _backgroundImage;

    [Header("Visual Styling")]
    [SerializeField] private Color _samiTextColor = new Color(0.38f, 0.22f, 0.58f, 1f);
    [SerializeField] private Color _transcribedTextColor = new Color(0.18f, 0.12f, 0.28f, 1f);
    [SerializeField] private Color _normalBgColor = new Color(1f, 0.92f, 0.25f, 0f);
    [SerializeField] private Color _hoverBgColor = new Color(0.98f, 0.88f, 0.22f, 0.85f);
    [SerializeField] private Color _errorBgColor = new Color(0.90f, 0.25f, 0.25f, 0.85f);

    [Header("DOTween Settings")]
    [SerializeField] private float _hoverScale = 1.10f;
    [SerializeField] private float _tweenDuration = 0.18f;

    private RectTransform _rectTransform;
    private RectTransform _textRectTransform;
    private Vector2 _initialTextAnchoredPos;
    private bool _textPosCached = false;

    private SamiNoteOptionData _currentData;
    private bool _isHovered = false;
    private bool _isPlayingError = false;

    public event Action<SamiNoteOptionButton> OnOptionClicked;

    public SamiNoteOptionData OptionData => _currentData;
    public bool IsCorrect => _currentData != null && _currentData.isCorrect;

    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
        if (_wordText == null) _wordText = GetComponentInChildren<TMP_Text>(true);
        if (_wordText != null)
        {
            _textRectTransform = _wordText.rectTransform;
            if (_textRectTransform != null && !_textPosCached)
            {
                _initialTextAnchoredPos = _textRectTransform.anchoredPosition;
                _textPosCached = true;
            }
        }
        if (_backgroundImage == null) TryGetComponent(out _backgroundImage);
    }

    private void OnDisable()
    {
        KillTweens();
        _isHovered = false;
        _isPlayingError = false;
        if (_rectTransform != null)
        {
            _rectTransform.localScale = Vector3.one;
        }
        if (_textRectTransform != null && _textPosCached)
        {
            _textRectTransform.anchoredPosition = _initialTextAnchoredPos;
        }
    }

    /// <summary>
    /// Binds a <see cref="SamiNoteOptionData"/> choice to this option button and resets its visual state to Sámi.
    /// </summary>
    public void Bind(SamiNoteOptionData data)
    {
        if (_rectTransform == null) _rectTransform = GetComponent<RectTransform>();
        if (_wordText == null) _wordText = GetComponentInChildren<TMP_Text>(true);
        if (_wordText != null && _textRectTransform == null)
        {
            _textRectTransform = _wordText.rectTransform;
            if (_textRectTransform != null && !_textPosCached)
            {
                _initialTextAnchoredPos = _textRectTransform.anchoredPosition;
                _textPosCached = true;
            }
        }
        if (_backgroundImage == null) TryGetComponent(out _backgroundImage);

        _currentData = data;
        _isHovered = false;
        _isPlayingError = false;

        KillTweens();

        _rectTransform.localScale = Vector3.one;
        if (_backgroundImage != null)
        {
            _backgroundImage.color = _normalBgColor;
        }

        ShowSamiTextImmediate();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_currentData == null || _isPlayingError) return;
        _isHovered = true;
        TranscribeToLocalizedLanguage();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _isHovered = false;
        if (_currentData == null || _isPlayingError) return;
        RevertToSamiLanguage();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (_currentData == null || _isPlayingError) return;
        OnOptionClicked?.Invoke(this);
    }

    /// <summary>
    /// Smoothly transcribes the Sámi word into the active GameLoc language while hovered.
    /// </summary>
    private void TranscribeToLocalizedLanguage()
    {
        KillTweens();

        if (_rectTransform != null)
        {
            _rectTransform.DOScale(_hoverScale, _tweenDuration).SetEase(Ease.OutBack).SetUpdate(true);
        }

        if (_backgroundImage != null)
        {
            _backgroundImage.DOColor(_hoverBgColor, _tweenDuration).SetEase(Ease.OutQuad).SetUpdate(true);
        }

        ResolveLocalizedMeaning(meaning =>
        {
            if (!_isHovered || _wordText == null) return;

            _wordText.DOKill();
            _wordText.text = $"[{meaning}]";
            _wordText.fontStyle = FontStyles.Italic | FontStyles.Bold;
            _wordText.color = _transcribedTextColor;
        });
    }

    /// <summary>
    /// Reverts the displayed text back to the untranslated Sámi word when the mouse leaves.
    /// </summary>
    private void RevertToSamiLanguage()
    {
        KillTweens();

        if (_rectTransform != null)
        {
            _rectTransform.DOScale(1f, _tweenDuration).SetEase(Ease.OutQuad).SetUpdate(true);
        }

        if (_backgroundImage != null)
        {
            _backgroundImage.DOColor(_normalBgColor, _tweenDuration).SetEase(Ease.OutQuad).SetUpdate(true);
        }

        ShowSamiTextImmediate();
    }

    private void ShowSamiTextImmediate()
    {
        if (_wordText == null) return;
        _wordText.text = _currentData != null ? _currentData.samiWord : string.Empty;
        _wordText.fontStyle = FontStyles.Bold | FontStyles.Italic;
        _wordText.color = _samiTextColor;
    }

    private void ResolveLocalizedMeaning(Action<string> onResolved)
    {
        if (_currentData == null)
        {
            onResolved?.Invoke(string.Empty);
            return;
        }

        string fallback = !string.IsNullOrEmpty(_currentData.fallbackMeaning) ? _currentData.fallbackMeaning : _currentData.samiWord;

        if (_currentData.localizedMeaning != null && !_currentData.localizedMeaning.IsEmpty)
        {
            var op = _currentData.localizedMeaning.GetLocalizedStringAsync();
            if (op.IsDone && !string.IsNullOrEmpty(op.Result))
            {
                onResolved?.Invoke(op.Result);
            }
            else
            {
                onResolved?.Invoke(fallback);
                op.Completed += handle =>
                {
                    if (!string.IsNullOrEmpty(handle.Result))
                    {
                        onResolved?.Invoke(handle.Result);
                    }
                };
            }
        }
        else
        {
            onResolved?.Invoke(fallback);
        }
    }

    /// <summary>
    /// Plays a DOTween shake and red flash when an incorrect Sámi word is clicked.
    /// </summary>
    public void PlayWrongFeedback()
    {
        _isPlayingError = true;
        KillTweens();

        if (_rectTransform != null)
        {
            _rectTransform.localScale = Vector3.one;
        }

        if (_textRectTransform != null && _textRectTransform != _rectTransform)
        {
            if (!_textPosCached)
            {
                _initialTextAnchoredPos = _textRectTransform.anchoredPosition;
                _textPosCached = true;
            }

            _textRectTransform
                .DOShakeAnchorPos(0.32f, new Vector2(12f, 0f), 22, 90f, false, true)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    if (_textRectTransform != null && _textPosCached)
                    {
                        _textRectTransform.anchoredPosition = _initialTextAnchoredPos;
                    }
                    _isPlayingError = false;
                    if (_isHovered) TranscribeToLocalizedLanguage();
                    else RevertToSamiLanguage();
                });
        }
        else if (_rectTransform != null)
        {
            _rectTransform
                .DOPunchScale(new Vector3(-0.06f, -0.06f, 0f), 0.32f, 10, 0.6f)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    if (_rectTransform != null) _rectTransform.localScale = Vector3.one;
                    _isPlayingError = false;
                    if (_isHovered) TranscribeToLocalizedLanguage();
                    else RevertToSamiLanguage();
                });
        }

        if (_backgroundImage != null)
        {
            _backgroundImage.color = _errorBgColor;
            _backgroundImage.DOColor(_isHovered ? _hoverBgColor : _normalBgColor, 0.35f).SetEase(Ease.OutQuad).SetUpdate(true);
        }
    }

    private void KillTweens()
    {
        if (_rectTransform != null) _rectTransform.DOKill();
        if (_backgroundImage != null) _backgroundImage.DOKill();
        if (_wordText != null)
        {
            _wordText.DOKill();
            if (_textRectTransform != null)
            {
                _textRectTransform.DOKill();
                if (_textPosCached)
                {
                    _textRectTransform.anchoredPosition = _initialTextAnchoredPos;
                }
            }
        }
    }
}

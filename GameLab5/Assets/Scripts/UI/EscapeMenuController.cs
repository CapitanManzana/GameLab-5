using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using DG.Tweening;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

/* =========================================================================================================
 * ESCAPE MENU CONTROLLER
 * =========================================================================================================
 * Controls the pause / escape menu with slot-based saving and loading, and in-game runtime language switching.
 * Automatically discovers UI elements, buttons, and texts if not explicitly wired in the Inspector.
 * =========================================================================================================
 */
public class EscapeMenuController : MonoBehaviour
{
    public const string PREF_KEY_LOCALE = "SelectedLanguageCode";

    [Serializable]
    public class SaveSlotEntry
    {
        public int slotIndex = 1;
        public TMP_Text titleText;
        public TMP_Text statusText;
        public Button saveButton;
        public Button loadButton;
    }

    [Header("Action Buttons")]
    [Tooltip("Button to resume gameplay and close pause menu.")]
    [SerializeField] private Button _resumeButton;

    [Tooltip("Button to restart the level from the beginning without saving.")]
    [SerializeField] private Button _restartButton;

    [Header("Language Selector UI")]
    [Tooltip("Header label for the language section (e.g. 'LANGUAGE' / 'IDIOMA').")]
    [SerializeField] private TMP_Text _languageHeaderLabel;

    [Tooltip("Text displaying the currently active language name.")]
    [SerializeField] private TMP_Text _currentLanguageText;

    [Tooltip("Button to cycle to the previous language.")]
    [SerializeField] private Button _prevLanguageButton;

    [Tooltip("Button to cycle to the next language.")]
    [SerializeField] private Button _nextLanguageButton;

    [Tooltip("Center button displaying language name, clickable to cycle to the next language.")]
    [SerializeField] private Button _cycleLanguageButton;

    [Tooltip("Optional dropdown to pick a language directly.")]
    [SerializeField] private TMP_Dropdown _languageDropdown;

    [Header("Localized Menu Labels (Auto-updates on locale change)")]
    [SerializeField] private TMP_Text _menuTitleText;
    [SerializeField] private TMP_Text _resumeButtonText;
    [SerializeField] private TMP_Text _restartButtonText;

    [Header("Localization Table Settings")]
    [Tooltip("The Table Collection name in Unity Localization used for UI texts.")]
    [SerializeField] private string _uiTableName = "UI";

    [Header("Save Slots Configuration")]
    [SerializeField] private SaveSlotEntry[] _slots = new SaveSlotEntry[3];

    private bool _isChangingLocale = false;

    /// <summary>
    /// Retrieves a localized string from the UI Localization Table asynchronously (with immediate fallback).
    /// </summary>
    public string GetUIText(string key, string fallback = "")
    {
        try
        {
            var op = LocalizationSettings.StringDatabase.GetLocalizedStringAsync(_uiTableName, key);
            return op.IsDone ? op.Result : op.WaitForCompletion();
        }
        catch
        {
            return fallback;
        }
    }

    private void Awake()
    {
        AutoFindReferences();
        SetupListeners();
    }

    private void OnEnable()
    {
        LocalizationSettings.SelectedLocaleChanged += OnSelectedLocaleChanged;
        StartCoroutine(InitializeLanguageRoutine());
        RefreshAllSlots();
    }

    private void OnDisable()
    {
        LocalizationSettings.SelectedLocaleChanged -= OnSelectedLocaleChanged;
    }

    private void OnDestroy()
    {
        LocalizationSettings.SelectedLocaleChanged -= OnSelectedLocaleChanged;
    }

    #region Setup & Auto-Discovery

    private void AutoFindReferences()
    {
        // 1. Action buttons & texts
        if (_resumeButton == null)
        {
            Transform t = transform.Find("Container/LeftColumn_Actions/Btn_Resume");
            if (t != null) _resumeButton = t.GetComponent<Button>();
        }
        if (_resumeButtonText == null && _resumeButton != null)
        {
            _resumeButtonText = _resumeButton.GetComponentInChildren<TMP_Text>();
        }

        if (_restartButton == null)
        {
            Transform t = transform.Find("Container/LeftColumn_Actions/Btn_RestartNoSave");
            if (t != null) _restartButton = t.GetComponent<Button>();
        }
        if (_restartButtonText == null && _restartButton != null)
        {
            _restartButtonText = _restartButton.GetComponentInChildren<TMP_Text>();
        }

        if (_menuTitleText == null)
        {
            Transform t = transform.Find("Container/Txt_Title");
            if (t != null) _menuTitleText = t.GetComponent<TMP_Text>();
        }

        // 2. Language selector references
        Transform langRoot = transform.Find("Container/LeftColumn_Actions/LanguageSelector");
        if (langRoot != null)
        {
            if (_languageHeaderLabel == null)
            {
                Transform t = langRoot.Find("Txt_LanguageHeader");
                if (t != null) _languageHeaderLabel = t.GetComponent<TMP_Text>();
            }

            if (_prevLanguageButton == null)
            {
                Transform t = langRoot.Find("Row/Btn_PrevLanguage");
                if (t != null) _prevLanguageButton = t.GetComponent<Button>();
            }

            if (_nextLanguageButton == null)
            {
                Transform t = langRoot.Find("Row/Btn_NextLanguage");
                if (t != null) _nextLanguageButton = t.GetComponent<Button>();
            }

            if (_cycleLanguageButton == null)
            {
                Transform t = langRoot.Find("Row/Btn_CurrentLanguage");
                if (t != null) _cycleLanguageButton = t.GetComponent<Button>();
            }

            if (_currentLanguageText == null)
            {
                if (_cycleLanguageButton != null)
                {
                    _currentLanguageText = _cycleLanguageButton.GetComponentInChildren<TMP_Text>();
                }
                else
                {
                    Transform t = langRoot.Find("Row/Txt_CurrentLanguage");
                    if (t != null) _currentLanguageText = t.GetComponent<TMP_Text>();
                }
            }

            if (_languageDropdown == null)
            {
                Transform t = langRoot.Find("Dropdown_Language");
                if (t != null) _languageDropdown = t.GetComponent<TMP_Dropdown>();
            }
        }

        // 3. Save Slots
        if (_slots == null || _slots.Length != 3)
        {
            _slots = new SaveSlotEntry[3];
        }

        for (int i = 0; i < 3; i++)
        {
            int slotNum = i + 1;
            if (_slots[i] == null) _slots[i] = new SaveSlotEntry { slotIndex = slotNum };
            _slots[i].slotIndex = slotNum;

            Transform slotTrans = transform.Find($"Container/RightColumn_Slots/Slot_{slotNum}");
            if (slotTrans != null)
            {
                if (_slots[i].titleText == null)
                {
                    Transform t = slotTrans.Find($"Txt_Slot{slotNum}_Title");
                    if (t != null) _slots[i].titleText = t.GetComponent<TMP_Text>();
                }

                if (_slots[i].statusText == null)
                {
                    Transform t = slotTrans.Find($"Txt_Slot{slotNum}_Status");
                    if (t != null) _slots[i].statusText = t.GetComponent<TMP_Text>();
                }

                if (_slots[i].saveButton == null)
                {
                    Transform t = slotTrans.Find($"Btn_Save_Slot{slotNum}");
                    if (t != null) _slots[i].saveButton = t.GetComponent<Button>();
                }

                if (_slots[i].loadButton == null)
                {
                    Transform t = slotTrans.Find($"Btn_Load_Slot{slotNum}");
                    if (t != null) _slots[i].loadButton = t.GetComponent<Button>();
                }
            }
        }
    }

    private void SetupListeners()
    {
        if (_resumeButton != null)
        {
            _resumeButton.onClick.RemoveAllListeners();
            _resumeButton.onClick.AddListener(OnResumeClicked);
        }

        if (_restartButton != null)
        {
            _restartButton.onClick.RemoveAllListeners();
            _restartButton.onClick.AddListener(OnRestartClicked);
        }

        if (_prevLanguageButton != null)
        {
            _prevLanguageButton.onClick.RemoveAllListeners();
            _prevLanguageButton.onClick.AddListener(CyclePrevLanguage);
        }

        if (_nextLanguageButton != null)
        {
            _nextLanguageButton.onClick.RemoveAllListeners();
            _nextLanguageButton.onClick.AddListener(CycleNextLanguage);
        }

        if (_cycleLanguageButton != null)
        {
            _cycleLanguageButton.onClick.RemoveAllListeners();
            _cycleLanguageButton.onClick.AddListener(CycleNextLanguage);
        }

        if (_languageDropdown != null)
        {
            _languageDropdown.onValueChanged.RemoveAllListeners();
            _languageDropdown.onValueChanged.AddListener(OnDropdownValueChanged);
        }

        if (_slots != null)
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                int slotIndex = _slots[i].slotIndex;
                Button saveBtn = _slots[i].saveButton;
                Button loadBtn = _slots[i].loadButton;

                if (saveBtn != null)
                {
                    saveBtn.onClick.RemoveAllListeners();
                    saveBtn.onClick.AddListener(() => OnSaveSlotClicked(slotIndex));
                }

                if (loadBtn != null)
                {
                    loadBtn.onClick.RemoveAllListeners();
                    loadBtn.onClick.AddListener(() => OnLoadSlotClicked(slotIndex));
                }
            }
        }
    }

    #endregion

    #region Language Switching Logic

    private IEnumerator InitializeLanguageRoutine()
    {
        if (!LocalizationSettings.InitializationOperation.IsDone)
        {
            yield return LocalizationSettings.InitializationOperation;
        }

        // Apply saved language preference if present
        if (PlayerPrefs.HasKey(PREF_KEY_LOCALE))
        {
            string savedCode = PlayerPrefs.GetString(PREF_KEY_LOCALE);
            if (!string.IsNullOrEmpty(savedCode))
            {
                Locale savedLocale = LocalizationSettings.AvailableLocales?.GetLocale(new LocaleIdentifier(savedCode));
                if (savedLocale != null && LocalizationSettings.SelectedLocale != savedLocale)
                {
                    LocalizationSettings.SelectedLocale = savedLocale;
                }
            }
        }

        PopulateDropdownIfPresent();
        UpdateLanguageDisplay(LocalizationSettings.SelectedLocale);
        UpdateMenuTextsForLocale(LocalizationSettings.SelectedLocale);
        RefreshAllSlots();
    }

    private void OnSelectedLocaleChanged(Locale newLocale)
    {
        UpdateLanguageDisplay(newLocale);
        UpdateMenuTextsForLocale(newLocale);
        RefreshAllSlots();
    }

    public void CycleNextLanguage()
    {
        ChangeLanguageRelative(1);
    }

    public void CyclePrevLanguage()
    {
        ChangeLanguageRelative(-1);
    }

    public void ChangeLanguageRelative(int direction)
    {
        if (_isChangingLocale) return;

        var locales = LocalizationSettings.AvailableLocales?.Locales;
        if (locales == null || locales.Count == 0) return;

        int currentIndex = locales.IndexOf(LocalizationSettings.SelectedLocale);
        if (currentIndex < 0) currentIndex = 0;

        int newIndex = (currentIndex + direction) % locales.Count;
        if (newIndex < 0) newIndex += locales.Count;

        SetLanguage(locales[newIndex]);

        // Subtle punch animation on the language button for tactile feedback
        if (_cycleLanguageButton != null)
        {
            _cycleLanguageButton.transform.DOKill();
            _cycleLanguageButton.transform.localScale = Vector3.one;
            _cycleLanguageButton.transform.DOPunchScale(new Vector3(0.08f, 0.08f, 0f), 0.2f, 10, 1f);
        }
    }

    public void SetLanguage(Locale locale)
    {
        if (locale == null || _isChangingLocale) return;

        StartCoroutine(SetLanguageRoutine(locale));
    }

    private IEnumerator SetLanguageRoutine(Locale locale)
    {
        _isChangingLocale = true;

        if (!LocalizationSettings.InitializationOperation.IsDone)
        {
            yield return LocalizationSettings.InitializationOperation;
        }

        LocalizationSettings.SelectedLocale = locale;
        PlayerPrefs.SetString(PREF_KEY_LOCALE, locale.Identifier.Code);
        PlayerPrefs.Save();

        UpdateLanguageDisplay(locale);
        UpdateMenuTextsForLocale(locale);
        RefreshAllSlots();

        _isChangingLocale = false;
    }

    private void OnDropdownValueChanged(int index)
    {
        var locales = LocalizationSettings.AvailableLocales?.Locales;
        if (locales != null && index >= 0 && index < locales.Count)
        {
            SetLanguage(locales[index]);
        }
    }

    private void PopulateDropdownIfPresent()
    {
        if (_languageDropdown == null) return;

        var locales = LocalizationSettings.AvailableLocales?.Locales;
        if (locales == null || locales.Count == 0) return;

        _languageDropdown.ClearOptions();
        List<string> options = new List<string>();
        int selectedIndex = 0;

        for (int i = 0; i < locales.Count; i++)
        {
            options.Add(GetFriendlyLocaleName(locales[i]));
            if (locales[i] == LocalizationSettings.SelectedLocale)
            {
                selectedIndex = i;
            }
        }

        _languageDropdown.AddOptions(options);
        _languageDropdown.SetValueWithoutNotify(selectedIndex);
    }

    private void UpdateLanguageDisplay(Locale locale)
    {
        if (locale == null) return;

        string friendlyName = GetFriendlyLocaleName(locale);

        if (_currentLanguageText != null)
        {
            _currentLanguageText.text = friendlyName;
        }

        if (_languageDropdown != null)
        {
            var locales = LocalizationSettings.AvailableLocales?.Locales;
            if (locales != null)
            {
                int idx = locales.IndexOf(locale);
                if (idx >= 0)
                {
                    _languageDropdown.SetValueWithoutNotify(idx);
                }
            }
        }
    }

    public static string GetFriendlyLocaleName(Locale locale)
    {
        if (locale == null) return "Unknown";
        string code = locale.Identifier.Code.ToLowerInvariant();
        if (code.StartsWith("es")) return "Español";
        if (code.StartsWith("nb") || code.StartsWith("no")) return "Norsk Bokmål";
        if (code.StartsWith("en")) return "English";
        return locale.LocaleName;
    }

    private void UpdateMenuTextsForLocale(Locale locale)
    {
        if (locale == null) return;

        // Pause Menu Title
        if (_menuTitleText != null)
        {
            _menuTitleText.text = GetUIText("ui.pause.title", "PAUSE");
        }

        // Action Buttons
        if (_resumeButtonText != null)
        {
            _resumeButtonText.text = GetUIText("ui.pause.resume", "RESUME");
        }

        if (_restartButtonText != null)
        {
            _restartButtonText.text = GetUIText("ui.pause.restart", "RESTART LEVEL");
        }

        // Language Section Header
        if (_languageHeaderLabel != null)
        {
            _languageHeaderLabel.text = GetUIText("ui.pause.language", "LANGUAGE");
        }

        // Slot Buttons & Headers
        string slotPrefix = GetUIText("ui.pause.slot", "SLOT");
        string saveLabel = GetUIText("ui.pause.save", "SAVE");
        string loadLabel = GetUIText("ui.pause.load", "LOAD");

        if (_slots != null)
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                var slot = _slots[i];
                if (slot == null) continue;

                if (slot.titleText != null)
                {
                    slot.titleText.text = $"{slotPrefix} {slot.slotIndex}";
                }

                if (slot.saveButton != null)
                {
                    TMP_Text txt = slot.saveButton.GetComponentInChildren<TMP_Text>();
                    if (txt != null)
                    {
                        txt.text = saveLabel;
                    }
                }

                if (slot.loadButton != null)
                {
                    TMP_Text txt = slot.loadButton.GetComponentInChildren<TMP_Text>();
                    if (txt != null)
                    {
                        txt.text = loadLabel;
                    }
                }
            }
        }
    }

    #endregion

    #region UI Refresh

    /// <summary>
    /// Updates the display labels and button interactability for all save slots.
    /// </summary>
    public void RefreshAllSlots()
    {
        if (_slots == null) return;

        for (int i = 0; i < _slots.Length; i++)
        {
            RefreshSlot(_slots[i]);
        }
    }

    private void RefreshSlot(SaveSlotEntry slot)
    {
        if (slot == null) return;

        bool hasData = SaveManager.Instance != null && SaveManager.Instance.HasSaveData(slot.slotIndex);

        if (slot.titleText != null)
        {
            string slotPrefix = GetUIText("ui.pause.slot", "SLOT");
            slot.titleText.text = $"{slotPrefix} {slot.slotIndex}";
        }

        if (slot.statusText != null)
        {
            if (hasData)
            {
                GameSaveData data = SaveManager.Instance.GetSaveDataForSlot(slot.slotIndex);
                if (data != null)
                {
                    string scene = string.IsNullOrEmpty(data.sceneName) ? $"Level {data.sceneBuildIndex}" : data.sceneName;
                    string date = string.IsNullOrEmpty(data.saveTimestamp) ? "" : data.saveTimestamp;
                    int solved = data.puzzles != null ? System.Linq.Enumerable.Count(data.puzzles, p => p.isSolved) : 0;
                    int total = data.puzzles != null ? data.puzzles.Count : 0;
                    int objectsCount = data.collectedObjectIds != null ? data.collectedObjectIds.Count : 0;

                    string puzzleLabel = GetUIText("ui.pause.puzzles", "Puzzles");
                    string itemLabel = GetUIText("ui.pause.items", "Items");

                    slot.statusText.text = $"{scene}  |  {date}\n{puzzleLabel}: {solved}/{total}  |  {itemLabel}: {objectsCount}";
                }
                else
                {
                    slot.statusText.text = GetUIText("ui.pause.saved_game", "Saved Game");
                }
            }
            else
            {
                string emptyText = GetUIText("ui.pause.empty_slot", "Empty Slot");
                slot.statusText.text = $"<color=#777777>{emptyText}</color>";
            }
        }

        if (slot.loadButton != null)
        {
            slot.loadButton.interactable = hasData;
        }
    }

    #endregion

    #region Button Callbacks

    private void OnResumeClicked()
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.CloseEscapeMenu();
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    private void OnRestartClicked()
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.CloseEscapeMenu();
        }

        // Reset runtime session data so restarted level is completely fresh
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.ClearRuntimeSession();
        }

        Scene current = SceneManager.GetActiveScene();
        if (Fader.Instance != null)
        {
            Fader.Instance.FadeAndChangeScene(current.buildIndex);
        }
        else
        {
            SceneManager.LoadScene(current.buildIndex);
        }
    }

    private void OnSaveSlotClicked(int slotIndex)
    {
        if (SaveManager.Instance == null) return;

        SaveManager.Instance.SaveGame(slotIndex);

        // Visual feedback
        SaveSlotEntry slot = System.Array.Find(_slots, s => s.slotIndex == slotIndex);
        if (slot != null && slot.saveButton != null)
        {
            slot.saveButton.transform.DOPunchScale(new Vector3(0.12f, 0.12f, 0f), 0.25f, 10, 1f);
        }

        RefreshAllSlots();
    }

    private void OnLoadSlotClicked(int slotIndex)
    {
        if (SaveManager.Instance == null || !SaveManager.Instance.HasSaveData(slotIndex)) return;

        if (UIManager.Instance != null)
        {
            UIManager.Instance.CloseEscapeMenu();
        }

        SaveManager.Instance.LoadGame(slotIndex);
    }

    #endregion
}

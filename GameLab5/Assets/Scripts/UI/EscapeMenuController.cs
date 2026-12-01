using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using UnityEngine.SceneManagement;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

/* =========================================================================================================
 * ESCAPE / PAUSE MENU CONTROLLER
 * =========================================================================================================
 * Manages the in-game pause screen:
 * - Resume gameplay.
 * - Save Game (direct save to active slot).
 * - Load Game (direct load from active slot).
 * - Return to Main Menu.
 * - Real-time language selector (cycles through project locales using "UI" localization table).
 * - Backwards-compatible multi-slot support.
 * =========================================================================================================
 */
public class EscapeMenuController : MonoBehaviour
{
    private const string PREF_KEY_LOCALE = "SelectedLocale_Code";

    [System.Serializable]
    public class SaveSlotEntry
    {
        public int slotIndex;
        public TMP_Text titleText;
        public TMP_Text statusText;
        public Button saveButton;
        public Button loadButton;
    }

    [Header("Primary Pause Actions")]
    [Tooltip("Button to resume gameplay and close pause menu.")]
    [SerializeField] private Button _resumeButton;
    [SerializeField] private TMP_Text _resumeButtonText;

    [Tooltip("Button to save progress directly to the current active slot.")]
    [SerializeField] private Button _saveButton;
    [SerializeField] private TMP_Text _saveButtonText;

    [Tooltip("Button to load progress directly from the current active slot.")]
    [SerializeField] private Button _loadButton;
    [SerializeField] private TMP_Text _loadButtonText;

    [Tooltip("Button to return to the Main Menu scene.")]
    [SerializeField] private Button _mainMenuButton;
    [SerializeField] private TMP_Text _mainMenuButtonText;

    [Tooltip("Optional button to restart the level from the beginning without saving.")]
    [SerializeField] private Button _restartButton;
    [SerializeField] private TMP_Text _restartButtonText;

    [Tooltip("Button to reset the player to a safe room entry point and briefly highlight/overview the room.")]
    [SerializeField] private Button _helpResetButton;
    [SerializeField] private TMP_Text _helpResetButtonText;

    [Header("Status & Feedback Displays")]
    [SerializeField] private TMP_Text _menuTitleText;
    [SerializeField] private TMP_Text _activeSlotInfoText;
    [SerializeField] private TMP_Text _saveFeedbackText;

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

    [Header("Scene Navigation")]
    [Tooltip("Build index or name of the Main Menu scene.")]
    [SerializeField] private int _mainMenuBuildIndex = 1;
    [SerializeField] private string _mainMenuSceneName = "MainMenu";

    [Header("Localization Table Settings")]
    [Tooltip("The Table Collection name in Unity Localization used for UI texts.")]
    [SerializeField] private string _uiTableName = "UI";

    [Header("Save Slots Configuration (Optional / Backwards Compatible)")]
    [SerializeField] private SaveSlotEntry[] _slots = new SaveSlotEntry[3];

    private bool _isChangingLocale = false;
    private Coroutine _feedbackCoroutine = null;

    /// <summary>
    /// Retrieves a localized string from the UI Localization Table asynchronously (with immediate fallback).
    /// </summary>
    public string GetUIText(string key, string fallback = "")
    {
        try
        {
            if (!LocalizationSettings.InitializationOperation.IsDone)
            {
                return fallback;
            }

            var tableOp = LocalizationSettings.StringDatabase.GetTableAsync(_uiTableName);
            if (tableOp.IsValid() && tableOp.IsDone && tableOp.Result != null)
            {
                var entry = tableOp.Result.GetEntry(key);
                if (entry != null && !string.IsNullOrEmpty(entry.GetLocalizedString()))
                {
                    return entry.GetLocalizedString();
                }
            }

            var op = LocalizationSettings.StringDatabase.GetLocalizedStringAsync(_uiTableName, key);
            if (op.IsValid() && op.IsDone && !string.IsNullOrEmpty(op.Result))
            {
                return op.Result;
            }

            return fallback;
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
        LocalizationSettings.SelectedLocaleChanged -= OnSelectedLocaleChanged;
        LocalizationSettings.SelectedLocaleChanged += OnSelectedLocaleChanged;
        StartCoroutine(InitializeLanguageRoutine());
        RefreshPauseMenu();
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
        // 1. Title
        if (_menuTitleText == null)
        {
            Transform t = transform.Find("Container/Txt_Title");
            if (t != null) _menuTitleText = t.GetComponent<TMP_Text>();
        }

        if (_activeSlotInfoText == null)
        {
            Transform t = transform.Find("Container/Txt_ActiveSlotInfo");
            if (t != null) _activeSlotInfoText = t.GetComponent<TMP_Text>();
        }

        if (_saveFeedbackText == null)
        {
            Transform t = transform.Find("Container/Txt_SaveFeedback");
            if (t != null)
            {
                _saveFeedbackText = t.GetComponent<TMP_Text>();
                _saveFeedbackText.gameObject.SetActive(false);
            }
        }

        // 2. Action buttons
        Transform actionsRoot = transform.Find("Container/Actions");
        if (actionsRoot == null) actionsRoot = transform.Find("Container/LeftColumn_Actions");

        if (actionsRoot != null)
        {
            if (_resumeButton == null)
            {
                Transform t = actionsRoot.Find("Btn_Resume");
                if (t != null) _resumeButton = t.GetComponent<Button>();
            }
            if (_resumeButtonText == null && _resumeButton != null)
            {
                _resumeButtonText = _resumeButton.GetComponentInChildren<TMP_Text>();
            }

            if (_saveButton == null)
            {
                Transform t = actionsRoot.Find("Btn_SaveGame");
                if (t != null) _saveButton = t.GetComponent<Button>();
            }
            if (_saveButtonText == null && _saveButton != null)
            {
                _saveButtonText = _saveButton.GetComponentInChildren<TMP_Text>();
            }

            if (_loadButton == null)
            {
                Transform t = actionsRoot.Find("Btn_LoadGame");
                if (t != null) _loadButton = t.GetComponent<Button>();
            }
            if (_loadButtonText == null && _loadButton != null)
            {
                _loadButtonText = _loadButton.GetComponentInChildren<TMP_Text>();
            }

            if (_mainMenuButton == null)
            {
                Transform t = actionsRoot.Find("Btn_MainMenu");
                if (t != null) _mainMenuButton = t.GetComponent<Button>();
            }
            if (_mainMenuButtonText == null && _mainMenuButton != null)
            {
                _mainMenuButtonText = _mainMenuButton.GetComponentInChildren<TMP_Text>();
            }

            if (_restartButton == null)
            {
                Transform t = actionsRoot.Find("Btn_RestartNoSave");
                if (t != null) _restartButton = t.GetComponent<Button>();
            }
            if (_restartButtonText == null && _restartButton != null)
            {
                _restartButtonText = _restartButton.GetComponentInChildren<TMP_Text>();
            }

            if (_helpResetButton == null)
            {
                Transform t = actionsRoot.Find("Btn_HelpReset");
                if (t != null) _helpResetButton = t.GetComponent<Button>();
            }
            if (_helpResetButtonText == null && _helpResetButton != null)
            {
                _helpResetButtonText = _helpResetButton.GetComponentInChildren<TMP_Text>();
            }
        }

        // 3. Language selector references
        Transform langRoot = transform.Find("Container/LanguageSelector");
        if (langRoot == null && actionsRoot != null) langRoot = actionsRoot.Find("LanguageSelector");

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

        // 4. Save Slots (optional/backwards-compatible)
        Transform slotsRoot = transform.Find("Container/RightColumn_Slots");
        if (slotsRoot != null)
        {
            if (_slots == null || _slots.Length != 3)
            {
                _slots = new SaveSlotEntry[3];
            }

            for (int i = 0; i < 3; i++)
            {
                int slotNum = i + 1;
                if (_slots[i] == null) _slots[i] = new SaveSlotEntry { slotIndex = slotNum };
                _slots[i].slotIndex = slotNum;

                Transform slotTrans = slotsRoot.Find($"Slot_{slotNum}");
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
    }

    private void SetupListeners()
    {
        if (_resumeButton != null)
        {
            // Clear any persistent Inspector listeners (e.g. broken prefab reference in Temp Classroom)
            // so our runtime listener is the sole, guaranteed handler.
            _resumeButton.onClick = new Button.ButtonClickedEvent();
            _resumeButton.onClick.AddListener(OnResumeClicked);
        }

        if (_saveButton != null)
        {
            _saveButton.onClick = new Button.ButtonClickedEvent();
            _saveButton.onClick.AddListener(OnSaveCurrentGameClicked);
        }

        if (_loadButton != null)
        {
            _loadButton.onClick = new Button.ButtonClickedEvent();
            _loadButton.onClick.AddListener(OnLoadCurrentGameClicked);
        }

        if (_mainMenuButton != null)
        {
            _mainMenuButton.onClick = new Button.ButtonClickedEvent();
            _mainMenuButton.onClick.AddListener(OnMainMenuClicked);
        }

        if (_restartButton != null)
        {
            _restartButton.onClick = new Button.ButtonClickedEvent();
            _restartButton.onClick.AddListener(OnRestartClicked);
        }

        if (_helpResetButton != null)
        {
            _helpResetButton.onClick = new Button.ButtonClickedEvent();
            _helpResetButton.onClick.AddListener(OnHelpResetClicked);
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
                if (_slots[i] == null) continue;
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

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (!Application.isPlaying)
        {
            AutoFindReferences();
        }
    }
#endif

    #endregion

    #region Language Switching Logic

    private IEnumerator InitializeLanguageRoutine()
    {
        if (!LocalizationSettings.InitializationOperation.IsDone)
        {
            yield return LocalizationSettings.InitializationOperation;
        }

        if (PlayerPrefs.HasKey(PREF_KEY_LOCALE))
        {
            string savedCode = PlayerPrefs.GetString(PREF_KEY_LOCALE);
            if (!string.IsNullOrEmpty(savedCode))
            {
                Locale savedLocale = DialogController.ResolveMatchingLocale(savedCode);
                if (savedLocale != null && LocalizationSettings.SelectedLocale != savedLocale)
                {
                    LocalizationSettings.SelectedLocale = savedLocale;
                }
            }
        }

        var tableOp = LocalizationSettings.StringDatabase.GetTableAsync(_uiTableName);
        if (tableOp.IsValid() && !tableOp.IsDone)
        {
            yield return tableOp;
        }

        PopulateDropdownIfPresent();
        UpdateLanguageDisplay(LocalizationSettings.SelectedLocale);
        UpdateMenuTextsForLocale(LocalizationSettings.SelectedLocale);
        RefreshPauseMenu();
        RefreshAllSlots();
    }

    private void OnSelectedLocaleChanged(Locale newLocale)
    {
        if (!isActiveAndEnabled) return;
        StartCoroutine(RefreshAfterLocaleChangeRoutine(newLocale));
    }

    private IEnumerator RefreshAfterLocaleChangeRoutine(Locale newLocale)
    {
        var tableOp = LocalizationSettings.StringDatabase.GetTableAsync(_uiTableName, newLocale);
        if (tableOp.IsValid() && !tableOp.IsDone)
        {
            yield return tableOp;
        }

        UpdateLanguageDisplay(newLocale);
        UpdateMenuTextsForLocale(newLocale);
        RefreshPauseMenu();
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

        var tableOp = LocalizationSettings.StringDatabase.GetTableAsync(_uiTableName, locale);
        if (tableOp.IsValid() && !tableOp.IsDone)
        {
            yield return tableOp;
        }

        var dialogsOp = LocalizationSettings.StringDatabase.GetTableAsync("Dialogs", locale);
        if (dialogsOp.IsValid() && !dialogsOp.IsDone)
        {
            yield return dialogsOp;
        }

        UpdateLanguageDisplay(locale);
        UpdateMenuTextsForLocale(locale);
        RefreshPauseMenu();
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

        // Static labels (Title, Resume, Save Game, Load Game, Main Menu, Language Header)
        // are handled automatically and natively by the LocalizeStringEvent component on their GameObjects.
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
                    if (txt != null) txt.text = saveLabel;
                }

                if (slot.loadButton != null)
                {
                    TMP_Text txt = slot.loadButton.GetComponentInChildren<TMP_Text>();
                    if (txt != null) txt.text = loadLabel;
                }
            }
        }
    }

    #endregion

    #region UI Refresh

    public void RefreshPauseMenu()
    {
        int activeSlot = SaveManager.Instance != null ? SaveManager.Instance.CurrentActiveSlot : 1;
        bool hasData = SaveManager.Instance != null && SaveManager.Instance.HasSaveData(activeSlot);

        if (_loadButton != null)
        {
            _loadButton.interactable = hasData;
        }

        if (_activeSlotInfoText != null)
        {
            string slotPattern = GetUIText("ui.pause.active_slot", "Active Slot: {0}");
            string formattedSlot = string.Format(slotPattern, activeSlot);
            Scene cur = SceneManager.GetActiveScene();
            _activeSlotInfoText.text = $"{formattedSlot}  |  {cur.name}";
        }
    }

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

    public void OnSaveCurrentGameClicked()
    {
        if (SaveManager.Instance == null) return;

        int activeSlot = SaveManager.Instance.CurrentActiveSlot;
        SaveManager.Instance.SaveGame(activeSlot);

        if (_saveButton != null)
        {
            _saveButton.transform.DOKill();
            _saveButton.transform.localScale = Vector3.one;
            _saveButton.transform.DOPunchScale(new Vector3(0.12f, 0.12f, 0f), 0.25f, 10, 1f);
        }

        ShowSaveFeedback();
        RefreshPauseMenu();
        RefreshAllSlots();
    }

    private void ShowSaveFeedback()
    {
        if (_saveFeedbackText == null) return;

        if (_feedbackCoroutine != null)
        {
            StopCoroutine(_feedbackCoroutine);
        }

        _feedbackCoroutine = StartCoroutine(SaveFeedbackRoutine());
    }

    private IEnumerator SaveFeedbackRoutine()
    {
        string msg = GetUIText("ui.pause.saved_feedback", "Game Saved!");
        _saveFeedbackText.text = msg;
        _saveFeedbackText.gameObject.SetActive(true);
        _saveFeedbackText.alpha = 1f;

        yield return new WaitForSecondsRealtime(2f);

        _saveFeedbackText.DOFade(0f, 0.5f).SetUpdate(true);
        yield return new WaitForSecondsRealtime(0.5f);
        _saveFeedbackText.gameObject.SetActive(false);
        _feedbackCoroutine = null;
    }

    public void OnLoadCurrentGameClicked()
    {
        if (SaveManager.Instance == null) return;

        int activeSlot = SaveManager.Instance.CurrentActiveSlot;
        if (!SaveManager.Instance.HasSaveData(activeSlot)) return;

        if (UIManager.Instance != null)
        {
            UIManager.Instance.CloseEscapeMenu();
        }

        SaveManager.Instance.LoadGame(activeSlot);
    }

    public void OnMainMenuClicked()
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.CloseEscapeMenu();
        }

        CursorHelper.UnlockCursor();

        // Return to main menu scene
        if (Fader.Instance != null && !Fader.Instance.IsChangingScene)
        {
            if (!string.IsNullOrEmpty(_mainMenuSceneName))
            {
                Fader.Instance.FadeAndChangeScene(_mainMenuSceneName);
            }
            else
            {
                Fader.Instance.FadeAndChangeScene(_mainMenuBuildIndex);
            }
        }
        else
        {
            if (!string.IsNullOrEmpty(_mainMenuSceneName))
            {
                SceneManager.LoadScene(_mainMenuSceneName);
            }
            else
            {
                SceneManager.LoadScene(_mainMenuBuildIndex);
            }
        }
    }

    private void OnRestartClicked()
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.CloseEscapeMenu();
        }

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

    public void OnHelpResetClicked()
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.CloseEscapeMenu();
        }
        else
        {
            gameObject.SetActive(false);
        }

        if (PlayerController.Instance != null)
        {
            PlayerController.Instance.TriggerHelpOverviewAndReset();
        }
    }

    private void OnSaveSlotClicked(int slotIndex)
    {
        if (SaveManager.Instance == null) return;

        SaveManager.Instance.SaveGame(slotIndex);

        SaveSlotEntry slot = System.Array.Find(_slots, s => s != null && s.slotIndex == slotIndex);
        if (slot != null && slot.saveButton != null)
        {
            slot.saveButton.transform.DOPunchScale(new Vector3(0.12f, 0.12f, 0f), 0.25f, 10, 1f);
        }

        RefreshPauseMenu();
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

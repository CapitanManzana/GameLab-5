using System;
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
 * MAIN MENU CONTROLLER
 * =========================================================================================================
 * Manages the main menu screen:
 * - Starting a new game / continuing saved progress.
 * - Save slots management (view slot details, load slot, start on slot, delete slot).
 * - Real-time language switching via Unity Localization ("UI" table).
 * - Smooth scene fading via Fader.
 * =========================================================================================================
 */
public class MainMenuController : MonoBehaviour
{
    [System.Serializable]
    public class MainMenuSlotUI
    {
        public int slotIndex;
        public TMP_Text titleText;
        public TMP_Text statusText;
        public Button loadButton;
        public Button newGameButton;
        public Button deleteButton;
    }

    [Header("Main Menu UI References")]
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private Button _quickStartButton;
    [SerializeField] private TMP_Text _quickStartButtonText;
    [SerializeField] private Button _settingsButton;
    [SerializeField] private Button _saveLoadButton;
    [SerializeField] private Button _quitButton;
    [SerializeField] private TMP_Text _quitButtonText;

    [Header("Right Page Panels")]
    [SerializeField] private GameObject _levelSelectPanel;
    [SerializeField] private GameObject _settingsPanel;
    [SerializeField] private GameObject _saveLoadPanel;

    [Header("Level Selector")]
    [SerializeField] private Button _dormitoryButton;
    [SerializeField] private Button _classroomButton;
    [SerializeField] private string _dormitorySceneName = "DormitoryV2";
    [SerializeField] private string _classroomSceneName = "ClassroomV2";

    [Header("Language Selector")]
    [SerializeField] private TMP_Text _languageHeaderLabel;
    [SerializeField] private TMP_Text _currentLanguageText;
    [SerializeField] private Button _prevLanguageButton;
    [SerializeField] private Button _nextLanguageButton;
    [SerializeField] private Button _cycleLanguageButton;

    [Header("Save Slots Configuration")]
    [SerializeField] private TMP_Text _slotsSectionTitle;
    [SerializeField] private MainMenuSlotUI[] _slots = new MainMenuSlotUI[3];

    [Header("Scene Transition Settings")]
    [Tooltip("Reference to the Fader instance (from Fader.prefab). If not assigned, will find dynamically.")]
    [SerializeField] private Fader _fader;

    [Tooltip("Build index of the first playable level (2 = DormitoryV2).")]
    [SerializeField] private int _firstLevelBuildIndex = 2;

    [Tooltip("Fallback scene name for the first playable level.")]
    [SerializeField] private string _firstLevelSceneName = "DormitoryV2";

    [Header("Localization Settings")]
    [SerializeField] private string _uiTableName = "UI";

    private const string PREF_KEY_LOCALE = "SelectedLocale_Code";
    private bool _isChangingLocale = false;
    private bool _isStartingGame = false;

    #region Unity Lifecycle

    private void Awake()
    {
        AutoFindReferences();
        DisableNonInteractiveRaycasts();
        AttachButtonFeedback();
        SetupListeners();
        HideAllRightPanels();
        RefreshAllSlots();
    }

    private void AttachButtonFeedback()
    {
        Button[] allButtons = GetComponentsInChildren<Button>(true);
        if (allButtons == null) return;

        for (int i = 0; i < allButtons.Length; i++)
        {
            if (allButtons[i] != null && allButtons[i].GetComponent<MenuButtonFeedback>() == null)
            {
                allButtons[i].gameObject.AddComponent<MenuButtonFeedback>();
            }
        }
    }

    private void DisableNonInteractiveRaycasts()
    {
        TMP_Text[] allTexts = GetComponentsInChildren<TMP_Text>(true);
        if (allTexts != null)
        {
            for (int i = 0; i < allTexts.Length; i++)
            {
                if (allTexts[i] != null && allTexts[i].GetComponent<Button>() == null)
                {
                    allTexts[i].raycastTarget = false;
                }
            }
        }
    }

    private void Start()
    {
        // Ensure cursor is always visible and unlocked in the main menu
        CursorHelper.UnlockCursor();

        // Reset session state when at main menu so starting fresh is completely clean
        if (SaveManager.Instance != null && !SaveManager.Instance.HasPendingSlotLoad)
        {
            SaveManager.Instance.ClearRuntimeSession();
            SaveManager.Instance.CurrentActiveSlot = SaveManager.DEFAULT_SLOT;
        }

        LocalizationSettings.SelectedLocaleChanged -= OnSelectedLocaleChanged;
        LocalizationSettings.SelectedLocaleChanged += OnSelectedLocaleChanged;

        RefreshAllSlots();
        StartCoroutine(InitializeRoutine());
    }

    private void OnDestroy()
    {
        LocalizationSettings.SelectedLocaleChanged -= OnSelectedLocaleChanged;
        if (_levelSelectPanel != null) _levelSelectPanel.transform.DOKill();
        if (_settingsPanel != null) _settingsPanel.transform.DOKill();
        if (_saveLoadPanel != null) _saveLoadPanel.transform.DOKill();
        if (_cycleLanguageButton != null) _cycleLanguageButton.transform.DOKill();
    }

    #endregion

    #region Initialization

    private IEnumerator InitializeRoutine()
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

        UpdateLanguageDisplay(LocalizationSettings.SelectedLocale);
        UpdateMenuTextsForLocale(LocalizationSettings.SelectedLocale);
        RefreshAllSlots();
    }

    private void AutoFindReferences()
    {
        if (_titleText == null)
        {
            Transform t = transform.Find("Container/Txt_Title");
            if (t != null) _titleText = t.GetComponent<TMP_Text>();
        }

        if (_quickStartButton == null)
        {
            Transform t = transform.Find("Image/Panel/Btn_StartGame");
            if (t == null) t = transform.Find("Container/LeftColumn/Btn_StartGame");
            if (t != null) _quickStartButton = t.GetComponent<Button>();
        }
        if (_quickStartButtonText == null && _quickStartButton != null)
        {
            _quickStartButtonText = _quickStartButton.GetComponentInChildren<TMP_Text>();
        }

        if (_settingsButton == null)
        {
            Transform t = transform.Find("Image/Panel/Btn_Settings");
            if (t != null) _settingsButton = t.GetComponent<Button>();
        }

        if (_saveLoadButton == null)
        {
            Transform t = transform.Find("Image/Panel/Btn_Load/Save");
            if (t != null) _saveLoadButton = t.GetComponent<Button>();
        }

        if (_quitButton == null)
        {
            Transform t = transform.Find("Image/Panel/Btn_Quit");
            if (t == null) t = transform.Find("Container/LeftColumn/Btn_Quit");
            if (t != null) _quitButton = t.GetComponent<Button>();
        }
        if (_quitButtonText == null && _quitButton != null)
        {
            _quitButtonText = _quitButton.GetComponentInChildren<TMP_Text>();
        }

        // Right Page Panels
        Transform rightPage = transform.Find("Image/RightPage");
        if (rightPage != null)
        {
            if (_levelSelectPanel == null)
            {
                Transform t = rightPage.Find("Panel_LevelSelect");
                if (t != null) _levelSelectPanel = t.gameObject;
            }
            if (_settingsPanel == null)
            {
                Transform t = rightPage.Find("Panel_Settings");
                if (t != null) _settingsPanel = t.gameObject;
            }
            if (_saveLoadPanel == null)
            {
                Transform t = rightPage.Find("Panel_SaveLoad");
                if (t != null) _saveLoadPanel = t.gameObject;
            }
        }

        // Level Select buttons
        if (_levelSelectPanel != null)
        {
            if (_dormitoryButton == null)
            {
                Transform t = _levelSelectPanel.transform.Find("Btn_Level_Dormitory");
                if (t != null) _dormitoryButton = t.GetComponent<Button>();
            }
            if (_classroomButton == null)
            {
                Transform t = _levelSelectPanel.transform.Find("Btn_Level_Classroom");
                if (t != null) _classroomButton = t.GetComponent<Button>();
            }
        }

        // Language
        Transform langRoot = _settingsPanel != null
            ? _settingsPanel.transform.Find("LanguageSelector")
            : null;
        if (langRoot == null) langRoot = transform.Find("Container/LeftColumn/LanguageSelector");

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
            if (_currentLanguageText == null && _cycleLanguageButton != null)
            {
                _currentLanguageText = _cycleLanguageButton.GetComponentInChildren<TMP_Text>();
            }
        }

        // Slots
        Transform slotsRoot = _saveLoadPanel != null
            ? _saveLoadPanel.transform
            : transform.Find("Container/RightColumn_Slots");

        if (_slotsSectionTitle == null && slotsRoot != null)
        {
            Transform t = slotsRoot.Find("Txt_SlotsHeader");
            if (t != null) _slotsSectionTitle = t.GetComponent<TMP_Text>();
        }

        // Fader (prefer child or in scene)
        if (_fader == null)
        {
            _fader = GetComponentInChildren<Fader>(true);
            if (_fader == null) _fader = FindAnyObjectByType<Fader>(FindObjectsInactive.Include);
        }

        if (_slots == null || _slots.Length != 3)
        {
            _slots = new MainMenuSlotUI[3];
        }

        for (int i = 0; i < 3; i++)
        {
            int slotNum = i + 1;
            if (_slots[i] == null) _slots[i] = new MainMenuSlotUI { slotIndex = slotNum };
            _slots[i].slotIndex = slotNum;

            Transform slotTrans = slotsRoot != null ? slotsRoot.Find($"Slot_{slotNum}") : null;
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
                if (_slots[i].loadButton == null)
                {
                    Transform t = slotTrans.Find($"Actions/Btn_Load_Slot{slotNum}");
                    if (t == null) t = slotTrans.Find($"Btn_Load_Slot{slotNum}");
                    if (t != null) _slots[i].loadButton = t.GetComponent<Button>();
                }
                if (_slots[i].newGameButton == null)
                {
                    Transform t = slotTrans.Find($"Actions/Btn_New_Slot{slotNum}");
                    if (t == null) t = slotTrans.Find($"Btn_New_Slot{slotNum}");
                    if (t != null) _slots[i].newGameButton = t.GetComponent<Button>();
                }
                if (_slots[i].deleteButton == null)
                {
                    Transform t = slotTrans.Find($"Actions/Btn_Del_Slot{slotNum}");
                    if (t == null) t = slotTrans.Find($"Btn_Del_Slot{slotNum}");
                    if (t != null) _slots[i].deleteButton = t.GetComponent<Button>();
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

    private void SetupListeners()
    {
        if (_quickStartButton != null)
        {
            _quickStartButton.onClick.RemoveAllListeners();
            _quickStartButton.onClick.AddListener(ShowLevelSelectPanel);
        }

        if (_settingsButton != null)
        {
            _settingsButton.onClick.RemoveAllListeners();
            _settingsButton.onClick.AddListener(ShowSettingsPanel);
        }

        if (_saveLoadButton != null)
        {
            _saveLoadButton.onClick.RemoveAllListeners();
            _saveLoadButton.onClick.AddListener(ShowSaveLoadPanel);
        }

        if (_dormitoryButton != null)
        {
            _dormitoryButton.onClick.RemoveAllListeners();
            _dormitoryButton.onClick.AddListener(StartDormitory);
        }

        if (_classroomButton != null)
        {
            _classroomButton.onClick.RemoveAllListeners();
            _classroomButton.onClick.AddListener(StartClassroom);
        }

        if (_quitButton != null)
        {
            _quitButton.onClick.RemoveAllListeners();
            _quitButton.onClick.AddListener(QuitGame);
        }

        if (_prevLanguageButton != null)
        {
            _prevLanguageButton.onClick.RemoveAllListeners();
            _prevLanguageButton.onClick.AddListener(() => ChangeLanguageRelative(-1));
        }

        if (_nextLanguageButton != null)
        {
            _nextLanguageButton.onClick.RemoveAllListeners();
            _nextLanguageButton.onClick.AddListener(() => ChangeLanguageRelative(1));
        }

        if (_cycleLanguageButton != null)
        {
            _cycleLanguageButton.onClick.RemoveAllListeners();
            _cycleLanguageButton.onClick.AddListener(() => ChangeLanguageRelative(1));
        }

        if (_slots != null)
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                int slotIndex = _slots[i].slotIndex > 0 ? _slots[i].slotIndex : (i + 1);
                _slots[i].slotIndex = slotIndex;
                Button loadBtn = _slots[i].loadButton;
                Button newBtn = _slots[i].newGameButton;
                Button delBtn = _slots[i].deleteButton;

                if (loadBtn != null)
                {
                    loadBtn.onClick = new Button.ButtonClickedEvent();
                    loadBtn.onClick.AddListener(() => OnLoadSlotClicked(slotIndex));
                }

                if (newBtn != null)
                {
                    newBtn.onClick = new Button.ButtonClickedEvent();
                    newBtn.onClick.AddListener(() => StartNewGame(slotIndex));
                }

                if (delBtn != null)
                {
                    delBtn.onClick = new Button.ButtonClickedEvent();
                    delBtn.onClick.AddListener(() => OnDeleteSlotClicked(slotIndex));
                }
            }
        }
    }

    #endregion

    #region Localization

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
        RefreshAllSlots();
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

        StartCoroutine(SetLanguageRoutine(locales[newIndex]));

        if (_cycleLanguageButton != null)
        {
            _cycleLanguageButton.transform.DOKill();
            _cycleLanguageButton.transform.localScale = Vector3.one;
            _cycleLanguageButton.transform.DOPunchScale(new Vector3(0.08f, 0.08f, 0f), 0.2f, 10, 1f);
        }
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
        RefreshAllSlots();

        _isChangingLocale = false;
    }

    private void UpdateLanguageDisplay(Locale locale)
    {
        if (locale == null || _currentLanguageText == null) return;
        _currentLanguageText.text = EscapeMenuController.GetFriendlyLocaleName(locale);
    }

    private void UpdateMenuTextsForLocale(Locale locale)
    {
        if (locale == null) return;

        // Static labels (Title, Start Game, Quit Game, Language Header, Slots Title, Slot Button Labels)
        // are handled automatically and natively by the LocalizeStringEvent component on their GameObjects.
        string slotPrefix = GetUIText("ui.pause.slot", "SLOT");

        if (_slots != null)
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                var slot = _slots[i];
                if (slot != null && slot.titleText != null)
                {
                    slot.titleText.text = $"{slotPrefix} {slot.slotIndex}";
                }
            }
        }

        RefreshLevelSelectorState();
    }

    #endregion

    #region Save Slots Refresh

    public void RefreshAllSlots()
    {
        if (_slots == null) return;

        for (int i = 0; i < _slots.Length; i++)
        {
            RefreshSlot(_slots[i]);
        }
    }

    private void RefreshSlot(MainMenuSlotUI slot)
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
                string emptyText = GetUIText("ui.menu.empty_slot", "Empty Slot");
                slot.statusText.text = $"<color=#777777>{emptyText}</color>";
            }
        }

        if (slot.newGameButton != null)
        {
            slot.newGameButton.gameObject.SetActive(!hasData);
            slot.newGameButton.interactable = !hasData;
        }

        if (slot.loadButton != null)
        {
            slot.loadButton.gameObject.SetActive(hasData);
            slot.loadButton.interactable = hasData;
        }

        if (slot.deleteButton != null)
        {
            slot.deleteButton.gameObject.SetActive(hasData);
            slot.deleteButton.interactable = hasData;
        }
    }

    #endregion

    #region Right Page Panels

    public void HideAllRightPanels()
    {
        ShowRightPanel(null);
    }

    public void ShowLevelSelectPanel()
    {
        RefreshLevelSelectorState();
        ShowRightPanel(_levelSelectPanel);
    }

    public void RefreshLevelSelectorState()
    {
        if (_classroomButton == null) return;

        bool isUnlocked = SaveManager.Instance != null && SaveManager.Instance.IsClassroomUnlocked;
        _classroomButton.interactable = isUnlocked;

        var lse = _classroomButton.GetComponentInChildren<UnityEngine.Localization.Components.LocalizeStringEvent>(true);
        if (lse != null)
        {
            lse.enabled = isUnlocked;
        }

        var txt = _classroomButton.GetComponentInChildren<TMP_Text>(true);
        if (txt != null)
        {
            string classLabel = GetUIText("ui.menu.level_classroom", "CLASSROOM");
            if (isUnlocked)
            {
                txt.text = classLabel;
                txt.alpha = 1f;
            }
            else
            {
                string lockedLabel = GetUIText("ui.menu.locked", "LOCKED");
                txt.text = $"{classLabel}\n<size=65%>({lockedLabel})</size>";
                txt.alpha = 0.45f;
            }
        }
    }

    public void ShowSettingsPanel()
    {
        ShowRightPanel(_settingsPanel);
    }

    public void ShowSaveLoadPanel()
    {
        ShowRightPanel(_saveLoadPanel);
        RefreshAllSlots();
    }

    private void ShowRightPanel(GameObject targetPanel)
    {
        if (_levelSelectPanel != null) _levelSelectPanel.SetActive(targetPanel == _levelSelectPanel);
        if (_settingsPanel != null) _settingsPanel.SetActive(targetPanel == _settingsPanel);
        if (_saveLoadPanel != null) _saveLoadPanel.SetActive(targetPanel == _saveLoadPanel);

        SetTabSelected(_quickStartButton, targetPanel != null && targetPanel == _levelSelectPanel);
        SetTabSelected(_settingsButton, targetPanel != null && targetPanel == _settingsPanel);
        SetTabSelected(_saveLoadButton, targetPanel != null && targetPanel == _saveLoadPanel);

        if (targetPanel != null)
        {
            targetPanel.transform.DOKill();
            targetPanel.transform.localScale = new Vector3(0.96f, 0.96f, 1f);
            targetPanel.transform.DOScale(1f, 0.16f).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(targetPanel);
        }
    }

    private static void SetTabSelected(Button button, bool selected)
    {
        if (button == null) return;
        var feedback = button.GetComponent<MenuButtonFeedback>();
        if (feedback != null)
        {
            feedback.SetSelected(selected);
        }
    }

    public void StartDormitory()
    {
        StartGame(_dormitorySceneName);
    }

    public void StartClassroom()
    {
        if (SaveManager.Instance == null || !SaveManager.Instance.IsClassroomUnlocked) return;
        StartGame(_classroomSceneName);
    }

    #endregion

    #region Game Actions

    /// <summary>
    /// Starts a new game from the beginning (playing the intro cutscene first).
    /// Selects the first empty save slot if available, or resets the default slot.
    /// Parameterless signature ready for UnityEvent configuration directly in the Inspector.
    /// </summary>
    public void StartGame()
    {
        int targetSlot = SaveManager.DEFAULT_SLOT;

        if (SaveManager.Instance != null)
        {
            for (int i = 1; i <= SaveManager.MAX_SLOTS; i++)
            {
                if (!SaveManager.Instance.HasSaveData(i))
                {
                    targetSlot = i;
                    break;
                }
            }
        }

        StartNewGame(targetSlot);
    }

    /// <summary>
    /// Starts the game on a specified scene using the Fader prefab.
    /// Ready for UnityEvent configuration in the Inspector with a string parameter.
    /// </summary>
    public void StartGame(string sceneName)
    {
        if (!string.IsNullOrEmpty(sceneName))
        {
            _firstLevelSceneName = sceneName;
        }
        StartGame();
    }

    public void StartNewGame(int slotIndex = 1)
    {
        if (_isStartingGame) return;

        _isStartingGame = true;

        if (SaveManager.Instance != null)
        {
            if (SaveManager.Instance.HasSaveData(slotIndex))
            {
                SaveManager.Instance.DeleteSaveData(slotIndex);
            }
            SaveManager.Instance.CurrentActiveSlot = slotIndex;
            SaveManager.Instance.ClearRuntimeSession();
        }

        tutorialScript.ResetTutorialStatus();

        // Transition to first playable scene using Fader prefab
        Fader faderToUse = Fader.Instance != null ? Fader.Instance : _fader;
        if (faderToUse == null) faderToUse = FindAnyObjectByType<Fader>(FindObjectsInactive.Include);

        if (faderToUse != null && !faderToUse.IsChangingScene)
        {
            if (!string.IsNullOrEmpty(_firstLevelSceneName))
            {
                faderToUse.FadeAndChangeScene(_firstLevelSceneName);
            }
            else
            {
                faderToUse.FadeAndChangeScene(_firstLevelBuildIndex);
            }
        }
        else
        {
            if (!string.IsNullOrEmpty(_firstLevelSceneName))
            {
                SceneManager.LoadScene(_firstLevelSceneName);
            }
            else
            {
                SceneManager.LoadScene(_firstLevelBuildIndex);
            }
        }
    }

    public void LoadSlot1() => OnLoadSlotClicked(1);
    public void LoadSlot2() => OnLoadSlotClicked(2);
    public void LoadSlot3() => OnLoadSlotClicked(3);

    public void StartNewGameSlot1() => StartNewGame(1);
    public void StartNewGameSlot2() => StartNewGame(2);
    public void StartNewGameSlot3() => StartNewGame(3);

    public void DeleteSlot1() => OnDeleteSlotClicked(1);
    public void DeleteSlot2() => OnDeleteSlotClicked(2);
    public void DeleteSlot3() => OnDeleteSlotClicked(3);

    public void OnLoadSlotClicked(int slotIndex)
    {
        if (_isStartingGame) return;

        if (SaveManager.Instance == null || !SaveManager.Instance.HasSaveData(slotIndex)) return;

        _isStartingGame = true;
        SaveManager.Instance.LoadGame(slotIndex);
    }

    public void OnDeleteSlotClicked(int slotIndex)
    {
        if (SaveManager.Instance == null) return;

        SaveManager.Instance.DeleteSaveData(slotIndex);

        MainMenuSlotUI slot = System.Array.Find(_slots, s => s.slotIndex == slotIndex);
        if (slot != null && slot.deleteButton != null)
        {
            slot.deleteButton.transform.DOPunchScale(new Vector3(-0.1f, -0.1f, 0f), 0.2f, 10, 1f);
        }

        RefreshAllSlots();
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    #endregion
}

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
    [SerializeField] private Button _quitButton;
    [SerializeField] private TMP_Text _quitButtonText;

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

    [Tooltip("Build index of the first playable level (e.g. 1 for DormitoryV2).")]
    [SerializeField] private int _firstLevelBuildIndex = 1;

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
        SetupListeners();
        RefreshAllSlots();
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
            Transform t = transform.Find("Container/LeftColumn/Btn_StartGame");
            if (t != null) _quickStartButton = t.GetComponent<Button>();
        }
        if (_quickStartButtonText == null && _quickStartButton != null)
        {
            _quickStartButtonText = _quickStartButton.GetComponentInChildren<TMP_Text>();
        }

        if (_quitButton == null)
        {
            Transform t = transform.Find("Container/LeftColumn/Btn_Quit");
            if (t != null) _quitButton = t.GetComponent<Button>();
        }
        if (_quitButtonText == null && _quitButton != null)
        {
            _quitButtonText = _quitButton.GetComponentInChildren<TMP_Text>();
        }

        // Language
        Transform langRoot = transform.Find("Container/LeftColumn/LanguageSelector");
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
        if (_slotsSectionTitle == null)
        {
            Transform t = transform.Find("Container/RightColumn_Slots/Txt_SlotsHeader");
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
            // Do NOT call RemoveAllListeners() so UnityEvents configured in the Inspector are preserved!
            // Only add a runtime fallback listener if no persistent Inspector events are configured.
            if (_quickStartButton.onClick.GetPersistentEventCount() == 0)
            {
                _quickStartButton.onClick.AddListener(StartGame);
            }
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

    #region Game Actions

    /// <summary>
    /// Starts the game on the default save slot using the Fader prefab.
    /// Parameterless signature ready for UnityEvent configuration directly in the Inspector.
    /// </summary>
    public void StartGame()
    {
        if (SaveManager.Instance != null)
        {
            int activeSlot = SaveManager.Instance.CurrentActiveSlot;
            if (SaveManager.Instance.HasSaveData(activeSlot))
            {
                OnLoadSlotClicked(activeSlot);
                return;
            }

            for (int i = 1; i <= SaveManager.MAX_SLOTS; i++)
            {
                if (SaveManager.Instance.HasSaveData(i))
                {
                    OnLoadSlotClicked(i);
                    return;
                }
            }
        }

        StartNewGame(SaveManager.DEFAULT_SLOT);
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
        StartNewGame(SaveManager.DEFAULT_SLOT);
    }

    public void StartNewGame(int slotIndex = 1)
    {
        if (_isStartingGame) return;

        if (SaveManager.Instance != null && SaveManager.Instance.HasSaveData(slotIndex))
        {
            OnLoadSlotClicked(slotIndex);
            return;
        }

        _isStartingGame = true;

        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.CurrentActiveSlot = slotIndex;
            SaveManager.Instance.ClearRuntimeSession();
        }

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

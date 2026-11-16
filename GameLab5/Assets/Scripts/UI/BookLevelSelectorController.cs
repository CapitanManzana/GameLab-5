using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using TMPro;

/* =========================================================================================================
 * BOOK LEVEL SELECTOR CONTROLLER
 * =========================================================================================================
 * Manages the standalone Book Level Selector scene shown when transitioning between Dormitory and Classroom:
 * - Left page: Dormitory button (localized via "UI" table: ui.menu.level_dormitory).
 * - Right page: Classroom button (localized via "UI" table: ui.menu.level_classroom).
 * - Respects Classroom unlock state and transitions smoothly using Fader.
 * =========================================================================================================
 */
public class BookLevelSelectorController : MonoBehaviour
{
    [Header("Book Page Buttons")]
    [SerializeField] private Button _dormitoryButton;
    [SerializeField] private Button _classroomButton;

    [Header("Scene Destination Settings")]
    [SerializeField] private string _dormitorySceneName = "DormitoryV2";
    [SerializeField] private int _dormitoryBuildIndex = 2;
    [SerializeField] private string _classroomSceneName = "ClassroomV2";
    [SerializeField] private int _classroomBuildIndex = 4;

    [Header("References")]
    [SerializeField] private Fader _fader;
    [SerializeField] private string _uiTableName = "UI";

    private bool _isTransitioning = false;

    private void Awake()
    {
        AutoFindReferences();
        DisableNonInteractiveRaycasts();
        AttachButtonFeedback();
        SetupListeners();
    }

    private void Start()
    {
        CursorHelper.UnlockCursor();
        LocalizationSettings.SelectedLocaleChanged -= OnSelectedLocaleChanged;
        LocalizationSettings.SelectedLocaleChanged += OnSelectedLocaleChanged;
        StartCoroutine(InitializeRoutine());
    }

    private void OnDestroy()
    {
        LocalizationSettings.SelectedLocaleChanged -= OnSelectedLocaleChanged;
    }

    private void AutoFindReferences()
    {
        if (_dormitoryButton == null)
        {
            Transform t = transform.Find("Image/LeftPage/Btn_Level_Dormitory");
            if (t == null) t = transform.Find("Image/Panel/Btn_Level_Dormitory");
            if (t != null) _dormitoryButton = t.GetComponent<Button>();
        }

        if (_classroomButton == null)
        {
            Transform t = transform.Find("Image/RightPage/Btn_Level_Classroom");
            if (t != null) _classroomButton = t.GetComponent<Button>();
        }

        if (_fader == null)
        {
            _fader = GetComponentInChildren<Fader>(true);
            if (_fader == null) _fader = FindAnyObjectByType<Fader>(FindObjectsInactive.Include);
        }
    }

    private void DisableNonInteractiveRaycasts()
    {
        TMP_Text[] allTexts = GetComponentsInChildren<TMP_Text>(true);
        if (allTexts == null) return;

        for (int i = 0; i < allTexts.Length; i++)
        {
            if (allTexts[i] != null && allTexts[i].GetComponent<Button>() == null)
            {
                allTexts[i].raycastTarget = false;
            }
        }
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

    private void SetupListeners()
    {
        if (_dormitoryButton != null)
        {
            _dormitoryButton.onClick.RemoveAllListeners();
            _dormitoryButton.onClick.AddListener(SelectDormitory);
        }

        if (_classroomButton != null)
        {
            _classroomButton.onClick.RemoveAllListeners();
            _classroomButton.onClick.AddListener(SelectClassroom);
        }
    }

    private IEnumerator InitializeRoutine()
    {
        if (!LocalizationSettings.InitializationOperation.IsDone)
        {
            yield return LocalizationSettings.InitializationOperation;
        }

        var tableOp = LocalizationSettings.StringDatabase.GetTableAsync(_uiTableName);
        if (tableOp.IsValid() && !tableOp.IsDone)
        {
            yield return tableOp;
        }

        RefreshClassroomState();
    }

    private void OnSelectedLocaleChanged(Locale newLocale)
    {
        if (!isActiveAndEnabled) return;
        RefreshClassroomState();
    }

    public string GetUIText(string key, string fallback = "")
    {
        try
        {
            if (!LocalizationSettings.InitializationOperation.IsDone) return fallback;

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

    public void RefreshClassroomState()
    {
        if (_classroomButton == null) return;

        bool isUnlocked = SaveManager.Instance == null || SaveManager.Instance.IsClassroomUnlocked;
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

    public void SelectDormitory()
    {
        LoadTargetScene(_dormitorySceneName, _dormitoryBuildIndex);
    }

    public void SelectClassroom()
    {
        if (SaveManager.Instance != null && !SaveManager.Instance.IsClassroomUnlocked) return;
        LoadTargetScene(_classroomSceneName, _classroomBuildIndex);
    }

    private void LoadTargetScene(string sceneName, int fallbackBuildIndex)
    {
        if (_isTransitioning) return;
        _isTransitioning = true;

        Fader faderToUse = Fader.Instance != null ? Fader.Instance : _fader;
        if (faderToUse == null) faderToUse = FindAnyObjectByType<Fader>(FindObjectsInactive.Include);

        if (faderToUse != null && !faderToUse.IsChangingScene)
        {
            if (!string.IsNullOrEmpty(sceneName))
            {
                faderToUse.FadeAndChangeScene(sceneName);
            }
            else
            {
                faderToUse.FadeAndChangeScene(fallbackBuildIndex);
            }
        }
        else
        {
            if (!string.IsNullOrEmpty(sceneName))
            {
                SceneManager.LoadScene(sceneName);
            }
            else
            {
                SceneManager.LoadScene(fallbackBuildIndex);
            }
        }
    }
}

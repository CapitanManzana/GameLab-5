using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using DG.Tweening;

/* =========================================================================================================
 * ESCAPE MENU CONTROLLER
 * =========================================================================================================
 * Controls the pause / escape menu with slot-based saving and loading.
 * Automatically discovers slot buttons and texts if not wired in the Inspector.
 * =========================================================================================================
 */
public class EscapeMenuController : MonoBehaviour
{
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

    [Header("Save Slots Configuration")]
    [SerializeField] private SaveSlotEntry[] _slots = new SaveSlotEntry[3];

    private void Awake()
    {
        AutoFindReferences();
        SetupListeners();
    }

    private void OnEnable()
    {
        RefreshAllSlots();
    }

    #region Setup & Auto-Discovery

    private void AutoFindReferences()
    {
        // 1. Action buttons
        if (_resumeButton == null)
        {
            Transform t = transform.Find("Container/LeftColumn_Actions/Btn_Resume");
            if (t != null) _resumeButton = t.GetComponent<Button>();
        }

        if (_restartButton == null)
        {
            Transform t = transform.Find("Container/LeftColumn_Actions/Btn_RestartNoSave");
            if (t != null) _restartButton = t.GetComponent<Button>();
        }

        // 2. Slots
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

        bool hasData = SaveManager.Instance.HasSaveData(slot.slotIndex);

        if (slot.titleText != null)
        {
            slot.titleText.text = $"SLOT {slot.slotIndex}";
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

                    slot.statusText.text = $"{scene}  |  {date}\nPuzzles: {solved}/{total}  |  Items: {objectsCount}";
                }
                else
                {
                    slot.statusText.text = "Saved Game";
                }
            }
            else
            {
                slot.statusText.text = "<color=#777777>Empty Slot</color>";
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

        // Reset runtime collected items so restarted level is completely fresh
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
        if (!SaveManager.Instance.HasSaveData(slotIndex)) return;

        if (UIManager.Instance != null)
        {
            UIManager.Instance.CloseEscapeMenu();
        }

        SaveManager.Instance.LoadGame(slotIndex);
    }

    #endregion
}

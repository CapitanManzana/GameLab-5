using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/* =========================================================================================================
 * SAVE MANAGER
 * =========================================================================================================
 * Central controller for saving and loading game progress using JSON serialization and slot management.
 * Fully optimized for WebGL (uses PlayerPrefs backed by IndexedDB and zero-reflection ISaveable contracts).
 * 
 * FEATURES:
 * - Multi-slot system (Slot 1, Slot 2, Slot 3, etc.) for pause menu and save stations.
 * - Saves player position, rotation, and camera pitch.
 * - Saves active scene build index and name; restores scenes on load.
 * - Saves all collected puzzle items and world objects so they stay collected.
 * - Saves puzzle completion state and gathered pieces.
 * - Survives scene transitions (DontDestroyOnLoad).
 * =========================================================================================================
 */
public class SaveManager : MonoBehaviour
{
    private static SaveManager _instance;
    public static SaveManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<SaveManager>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("SaveManager");
                    _instance = go.AddComponent<SaveManager>();
                }
            }
            return _instance;
        }
        private set => _instance = value;
    }

    public const string SAVE_PREF_KEY = "GameLab5_SaveData_JSON";
    public const int DEFAULT_SLOT = 1;
    public const int MAX_SLOTS = 3;

    [Header("Persistence Settings")]
    [Tooltip("If true, this GameObject persists across scene changes.")]
    [SerializeField] private bool _dontDestroyOnLoad = true;

    [Tooltip("If true, automatically loads saved data when a scene starts (if a save file exists in the active slot).")]
    [SerializeField] private bool _autoLoadOnStart = false;

    [Header("Active Slot")]
    [Tooltip("Default slot used when no slot index is explicitly passed.")]
    [SerializeField] private int _currentActiveSlot = DEFAULT_SLOT;

    [Header("Debug Controls")]
    [Tooltip("Enables F5 (Save), F9 (Load), and F10 (Delete Save) keyboard shortcuts for testing.")]
    [SerializeField] private bool _enableDebugHotkeys = true;

    [Header("Events")]
    public UnityEvent<int, GameSaveData> OnSlotSaved;
    public UnityEvent<int, GameSaveData> OnSlotLoaded;

    // Runtime tracking of collected objects across the current session
    private readonly HashSet<string> _collectedObjectIds = new HashSet<string>();
    private GameSaveData _pendingLoadData = null;
    private int _pendingLoadSlot = DEFAULT_SLOT;
    private bool _isApplyingData = false;

    public int CurrentActiveSlot
    {
        get => _currentActiveSlot;
        set => _currentActiveSlot = Mathf.Max(1, value);
    }

    public static string GetSlotKey(int slot) => $"GameLab5_SaveData_Slot_{slot}";

    #region Unity Lifecycle
    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;

        if (_dontDestroyOnLoad)
        {
            DontDestroyOnLoad(gameObject);
        }

        // Preload collected objects list from active slot if existing
        if (HasSaveData(_currentActiveSlot))
        {
            GameSaveData data = GetSaveDataForSlot(_currentActiveSlot);
            if (data != null && data.collectedObjectIds != null)
            {
                foreach (string id in data.collectedObjectIds)
                {
                    if (!string.IsNullOrEmpty(id)) _collectedObjectIds.Add(id);
                }
            }
        }
    }

    private void Start()
    {
        if (_autoLoadOnStart && HasSaveData(_currentActiveSlot))
        {
            LoadGame(_currentActiveSlot);
        }
    }

    private void Update()
    {
        if (!_enableDebugHotkeys) return;

#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.f5Key.wasPressedThisFrame) SaveGame(_currentActiveSlot);
            if (kb.f9Key.wasPressedThisFrame) LoadGame(_currentActiveSlot);
            if (kb.f10Key.wasPressedThisFrame) DeleteSaveData(_currentActiveSlot);
        }
#else
        if (Input.GetKeyDown(KeyCode.F5)) SaveGame(_currentActiveSlot);
        if (Input.GetKeyDown(KeyCode.F9)) LoadGame(_currentActiveSlot);
        if (Input.GetKeyDown(KeyCode.F10)) DeleteSaveData(_currentActiveSlot);
#endif
    }
    #endregion

    #region Public Slot Save & Load API

    /// <summary>
    /// Checks whether a valid save exists in the specified slot.
    /// </summary>
    public bool HasSaveData(int slot = DEFAULT_SLOT)
    {
        string key = GetSlotKey(slot);
        if (PlayerPrefs.HasKey(key) && !string.IsNullOrEmpty(PlayerPrefs.GetString(key)))
        {
            return true;
        }

        // Backwards compatibility for slot 1 with legacy key
        if (slot == DEFAULT_SLOT && PlayerPrefs.HasKey(SAVE_PREF_KEY) && !string.IsNullOrEmpty(PlayerPrefs.GetString(SAVE_PREF_KEY)))
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Reads and deserializes the GameSaveData stored in the given slot, or null if none exists.
    /// </summary>
    public GameSaveData GetSaveDataForSlot(int slot = DEFAULT_SLOT)
    {
        string key = GetSlotKey(slot);
        string json = PlayerPrefs.GetString(key, string.Empty);

        if (string.IsNullOrEmpty(json) && slot == DEFAULT_SLOT)
        {
            json = PlayerPrefs.GetString(SAVE_PREF_KEY, string.Empty);
        }

        if (string.IsNullOrEmpty(json)) return null;

        try
        {
            return JsonUtility.FromJson<GameSaveData>(json);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SaveManager] Failed to parse save JSON for slot {slot}: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Generates a human-readable summary of the slot state (scene, date/time, puzzle progress).
    /// </summary>
    public string GetSlotSummaryText(int slot = DEFAULT_SLOT)
    {
        if (!HasSaveData(slot))
        {
            return "Empty Slot";
        }

        GameSaveData data = GetSaveDataForSlot(slot);
        if (data == null) return "No Data Available";

        string scene = string.IsNullOrEmpty(data.sceneName) ? $"Level {data.sceneBuildIndex}" : data.sceneName;
        string date = string.IsNullOrEmpty(data.saveTimestamp) ? "" : data.saveTimestamp;
        int solved = data.puzzles != null ? data.puzzles.Count(p => p.isSolved) : 0;
        int total = data.puzzles != null ? data.puzzles.Count : 0;

        return $"{scene}  |  {date}\nPuzzles: {solved}/{total}  |  Items: {data.collectedObjectIds.Count}";
    }

    /// <summary>
    /// Collects state from all ISaveable components in the scene and writes them to the specified slot.
    /// </summary>
    public void SaveGame(int slot = DEFAULT_SLOT)
    {
        _currentActiveSlot = slot;
        GameSaveData data = new GameSaveData();

        // 1. Scene info
        Scene currentScene = SceneManager.GetActiveScene();
        data.sceneBuildIndex = currentScene.buildIndex;
        data.sceneName = currentScene.name;
        data.saveTimestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        // 2. Add all items collected so far in this session
        data.collectedObjectIds = new List<string>(_collectedObjectIds);

        // 3. Collect data from all active and inactive ISaveable MonoBehaviours in current scene
        var saveables = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include).OfType<ISaveable>();
        foreach (var saveable in saveables)
        {
            try
            {
                saveable.SaveData(data);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Error saving state from {saveable.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
            }
        }

        // 4. Serialize to JSON
        string json = JsonUtility.ToJson(data, prettyPrint: true);

        // 5. Store in PlayerPrefs (safe and synchronous in WebGL / IndexedDB)
        string slotKey = GetSlotKey(slot);
        PlayerPrefs.SetString(slotKey, json);
        if (slot == DEFAULT_SLOT)
        {
            PlayerPrefs.SetString(SAVE_PREF_KEY, json); // Mirror legacy key
        }
        PlayerPrefs.Save();

        Debug.Log($"[SaveManager] Game saved successfully to Slot {slot} for scene '{data.sceneName}'!");
        OnSlotSaved?.Invoke(slot, data);
    }

    /// <summary>
    /// Reads JSON storage for the specified slot, switches scenes if necessary, and restores game state.
    /// </summary>
    public void LoadGame(int slot = DEFAULT_SLOT)
    {
        _currentActiveSlot = slot;

        if (!HasSaveData(slot))
        {
            Debug.LogWarning($"[SaveManager] No saved game data found in slot {slot} to load.");
            return;
        }

        GameSaveData data = GetSaveDataForSlot(slot);
        if (data == null)
        {
            Debug.LogError($"[SaveManager] Failed to load save data for slot {slot}.");
            return;
        }

        // Restore runtime collected set
        _collectedObjectIds.Clear();
        if (data.collectedObjectIds != null)
        {
            foreach (var id in data.collectedObjectIds)
            {
                if (!string.IsNullOrEmpty(id)) _collectedObjectIds.Add(id);
            }
        }

        Scene currentScene = SceneManager.GetActiveScene();
        bool isDifferentScene = (data.sceneBuildIndex >= 0 && data.sceneBuildIndex < SceneManager.sceneCountInBuildSettings && currentScene.buildIndex != data.sceneBuildIndex);

        if (isDifferentScene)
        {
            Debug.Log($"[SaveManager] Loading target scene '{data.sceneName}' (index {data.sceneBuildIndex}) for Slot {slot}...");
            _pendingLoadData = data;
            _pendingLoadSlot = slot;
            SceneManager.sceneLoaded += HandleSceneLoadedAfterLoad;

            if (Fader.Instance != null)
            {
                Fader.Instance.FadeAndChangeScene(data.sceneBuildIndex);
            }
            else
            {
                SceneManager.LoadScene(data.sceneBuildIndex);
            }
        }
        else
        {
            // Already in correct scene, apply immediately
            StartCoroutine(ApplySaveDataRoutine(data, slot));
        }
    }

    /// <summary>
    /// Clears save data for the specified slot from PlayerPrefs.
    /// </summary>
    public void DeleteSaveData(int slot = DEFAULT_SLOT)
    {
        string key = GetSlotKey(slot);
        PlayerPrefs.DeleteKey(key);
        if (slot == DEFAULT_SLOT)
        {
            PlayerPrefs.DeleteKey(SAVE_PREF_KEY);
        }
        PlayerPrefs.Save();

        if (slot == _currentActiveSlot)
        {
            _collectedObjectIds.Clear();
        }

        Debug.Log($"[SaveManager] Slot {slot} data deleted.");
    }

    /// <summary>
    /// Registers an object as collected so it will not respawn and is included in future saves.
    /// </summary>
    public void RegisterCollectedObject(string uniqueId)
    {
        if (!string.IsNullOrEmpty(uniqueId))
        {
            _collectedObjectIds.Add(uniqueId);
        }
    }

    /// <summary>
    /// Checks whether an object with the specified ID was already collected.
    /// </summary>
    public bool IsObjectCollected(string uniqueId)
    {
        return !string.IsNullOrEmpty(uniqueId) && _collectedObjectIds.Contains(uniqueId);
    }

    /// <summary>
    /// Returns the raw JSON string currently saved in a slot, or empty string if none.
    /// </summary>
    public string GetRawSaveJson(int slot = DEFAULT_SLOT)
    {
        string key = GetSlotKey(slot);
        string json = PlayerPrefs.GetString(key, string.Empty);
        if (string.IsNullOrEmpty(json) && slot == DEFAULT_SLOT)
        {
            json = PlayerPrefs.GetString(SAVE_PREF_KEY, string.Empty);
        }
        return json;
    }

    #endregion

    #region Scene Transition & Application Handlers

    private void HandleSceneLoadedAfterLoad(Scene scene, LoadSceneMode mode)
    {
        SceneManager.sceneLoaded -= HandleSceneLoadedAfterLoad;

        if (_pendingLoadData != null)
        {
            StartCoroutine(ApplySaveDataRoutine(_pendingLoadData, _pendingLoadSlot));
            _pendingLoadData = null;
        }
    }

    private IEnumerator ApplySaveDataRoutine(GameSaveData data, int slot)
    {
        if (_isApplyingData) yield break;
        _isApplyingData = true;

        // Wait 1 frame so Awake and Start have completed on all objects in the scene
        yield return null;

        Debug.Log($"[SaveManager] Applying saved data (Slot {slot}) to scene '{SceneManager.GetActiveScene().name}'...");

        var saveables = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include).OfType<ISaveable>();
        foreach (var saveable in saveables)
        {
            try
            {
                saveable.LoadData(data);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Error loading state into {saveable.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
            }
        }

        _isApplyingData = false;
        Debug.Log($"[SaveManager] Slot {slot} game state restored successfully!");
        OnSlotLoaded?.Invoke(slot, data);
    }

    #endregion
}

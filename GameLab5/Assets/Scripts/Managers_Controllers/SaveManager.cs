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
                _instance = FindAnyObjectByType<SaveManager>(FindObjectsInactive.Include);
                if (_instance == null)
                {
                    GameObject go = new GameObject("SaveManager");
                    _instance = go.AddComponent<SaveManager>();
                }
                else if (!_instance.gameObject.activeSelf)
                {
                    _instance.gameObject.SetActive(true);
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

    // Runtime tracking of collected objects, puzzles, and custom objects across the current session
    private readonly HashSet<string> _collectedObjectIds = new HashSet<string>();
    private readonly Dictionary<string, PuzzleSaveData> _sessionPuzzles = new Dictionary<string, PuzzleSaveData>();
    private readonly Dictionary<string, CustomObjectSaveData> _sessionCustomObjects = new Dictionary<string, CustomObjectSaveData>();
    private readonly HashSet<string> _readDialogTriggerIds = new HashSet<string>();
    private bool _sessionClassroomUnlocked = false;
    private bool _sessionDormToClassCutscenePlayed = false;
    private bool _hasLoadedFromDiskInSession = false;

    private GameSaveData _pendingLoadData = null;

    public bool IsClassroomUnlocked => _sessionClassroomUnlocked;
    public bool HasDormToClassCutscenePlayed => _sessionDormToClassCutscenePlayed;

    public void UnlockClassroom()
    {
        _sessionClassroomUnlocked = true;
    }

    public void MarkDormToClassCutscenePlayed()
    {
        _sessionDormToClassCutscenePlayed = true;
    }

    public static bool IsNonGameplayScene(string sceneName, int buildIndex = -1)
    {
        if (!string.IsNullOrEmpty(sceneName))
        {
            string trimmed = sceneName.Trim();
            if (string.Equals(trimmed, "MainMenu", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trimmed, "CutSceneIntroDemo", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trimmed, "GrandmaAptV3", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trimmed, "BookLevelSelector", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trimmed, "DormToClass", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trimmed, "EndScene", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trimmed, "EndingScene", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return buildIndex >= 0 && buildIndex < 2;
    }
    private int _pendingLoadSlot = DEFAULT_SLOT;
    private Coroutine _applyDataCoroutine = null;

    public bool HasPendingSlotLoad => _pendingLoadData != null;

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

        ClearRuntimeSession();

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            _instance = null;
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

        int dialogs = data.readDialogTriggerIds != null ? data.readDialogTriggerIds.Count : 0;
        return $"{scene}  |  {date}\nPuzzles: {solved}/{total}  |  Items: {data.collectedObjectIds.Count}  |  Dialogs: {dialogs}";
    }

    /// <summary>
    /// Captures all non-player ISaveable states from the currently loaded scene into the active runtime session,
    /// so transitioning between scenes or saving preserves progress across all scenes.
    /// </summary>
    public void CaptureCurrentSceneStateIntoSession()
    {
        GameSaveData temp = BuildSessionSaveData();

        var saveables = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include).OfType<ISaveable>();
        foreach (var saveable in saveables)
        {
            if (saveable is PlayerController) continue;

            try
            {
                saveable.SaveData(temp);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Error capturing session state from {saveable.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
            }
        }

        SyncSessionFromSaveData(temp);
    }

    private GameSaveData BuildSessionSaveData()
    {
        GameSaveData data = new GameSaveData
        {
            collectedObjectIds = new List<string>(_collectedObjectIds),
            puzzles = _sessionPuzzles.Values.Select(ClonePuzzleData).ToList(),
            customObjects = _sessionCustomObjects.Values.Select(CloneCustomObjectData).ToList(),
            readDialogTriggerIds = new List<string>(_readDialogTriggerIds),
            classroomUnlocked = _sessionClassroomUnlocked,
            dormToClassCutscenePlayed = _sessionDormToClassCutscenePlayed
        };

        // Merge saved progress from disk only when an explicit save slot was loaded into this session,
        // so starting a fresh playthrough never pulls stale PlayerPrefs state from older playtests.
        if (_hasLoadedFromDiskInSession && HasSaveData(_currentActiveSlot))
        {
            GameSaveData diskData = GetSaveDataForSlot(_currentActiveSlot);
            if (diskData != null)
            {
                if (diskData.collectedObjectIds != null)
                {
                    foreach (var id in diskData.collectedObjectIds)
                    {
                        if (!string.IsNullOrEmpty(id) && !data.collectedObjectIds.Contains(id))
                        {
                            data.collectedObjectIds.Add(id);
                            _collectedObjectIds.Add(id);
                        }
                    }
                }

                if (diskData.puzzles != null)
                {
                    foreach (var p in diskData.puzzles)
                    {
                        if (p == null || string.IsNullOrEmpty(p.puzzleId)) continue;
                        var existing = data.puzzles.Find(x => x.puzzleId == p.puzzleId);
                        if (existing == null)
                        {
                            data.puzzles.Add(ClonePuzzleData(p));
                            _sessionPuzzles[p.puzzleId] = ClonePuzzleData(p);
                        }
                        else if (p.isSolved)
                        {
                            existing.isSolved = true;
                            if (_sessionPuzzles.ContainsKey(p.puzzleId))
                            {
                                _sessionPuzzles[p.puzzleId].isSolved = true;
                            }
                        }
                    }
                }

                if (diskData.readDialogTriggerIds != null)
                {
                    foreach (var id in diskData.readDialogTriggerIds)
                    {
                        if (!string.IsNullOrEmpty(id) && !data.readDialogTriggerIds.Contains(id))
                        {
                            data.readDialogTriggerIds.Add(id);
                            _readDialogTriggerIds.Add(id);
                        }
                    }
                }

                if (diskData.classroomUnlocked)
                {
                    data.classroomUnlocked = true;
                    _sessionClassroomUnlocked = true;
                }

                if (diskData.dormToClassCutscenePlayed)
                {
                    data.dormToClassCutscenePlayed = true;
                    _sessionDormToClassCutscenePlayed = true;
                }
            }
        }

        return data;
    }

    private void SyncSessionFromSaveData(GameSaveData data)
    {
        _collectedObjectIds.Clear();
        _sessionPuzzles.Clear();
        _sessionCustomObjects.Clear();
        _readDialogTriggerIds.Clear();
        _sessionClassroomUnlocked = false;
        _sessionDormToClassCutscenePlayed = false;

        if (data == null) return;

        _sessionClassroomUnlocked = data.classroomUnlocked ||
            (!string.IsNullOrEmpty(data.sceneName) && data.sceneName.IndexOf("Classroom", StringComparison.OrdinalIgnoreCase) >= 0);
        _sessionDormToClassCutscenePlayed = data.dormToClassCutscenePlayed ||
            (!string.IsNullOrEmpty(data.sceneName) && data.sceneName.IndexOf("Classroom", StringComparison.OrdinalIgnoreCase) >= 0);

        if (data.collectedObjectIds != null)
        {
            foreach (var id in data.collectedObjectIds)
            {
                if (!string.IsNullOrEmpty(id))
                {
                    _collectedObjectIds.Add(id);
                }
            }
        }

        if (data.puzzles != null)
        {
            foreach (var p in data.puzzles)
            {
                if (p != null && !string.IsNullOrEmpty(p.puzzleId))
                {
                    _sessionPuzzles[p.puzzleId] = ClonePuzzleData(p);
                }
            }
        }

        if (data.customObjects != null)
        {
            foreach (var c in data.customObjects)
            {
                if (c != null && !string.IsNullOrEmpty(c.objectId))
                {
                    _sessionCustomObjects[c.objectId] = CloneCustomObjectData(c);
                }
            }
        }

        if (data.readDialogTriggerIds != null)
        {
            foreach (var id in data.readDialogTriggerIds)
            {
                if (!string.IsNullOrEmpty(id))
                {
                    _readDialogTriggerIds.Add(id);
                }
            }
        }
    }

    private static PuzzleSaveData ClonePuzzleData(PuzzleSaveData src)
    {
        if (src == null) return null;
        return new PuzzleSaveData
        {
            puzzleId = src.puzzleId,
            isSolved = src.isSolved,
            collectedPieces = src.collectedPieces,
            totalPieces = src.totalPieces
        };
    }

    private static CustomObjectSaveData CloneCustomObjectData(CustomObjectSaveData src)
    {
        if (src == null) return null;
        return new CustomObjectSaveData
        {
            objectId = src.objectId,
            isActive = src.isActive,
            extraState = src.extraState
        };
    }

    /// <summary>
    /// Collects state from all ISaveable components in the scene and writes them to the specified slot.
    /// </summary>
    public void SaveGame(int slot = DEFAULT_SLOT)
    {
        Scene currentScene = SceneManager.GetActiveScene();
        if (IsNonGameplayScene(currentScene.name, currentScene.buildIndex))
        {
            Debug.LogWarning($"[SaveManager] Ignoring SaveGame request in non-gameplay scene '{currentScene.name}' (buildIndex {currentScene.buildIndex}).");
            return;
        }

        _currentActiveSlot = slot;

        // 1. Update runtime session with current scene state
        CaptureCurrentSceneStateIntoSession();

        // 2. Build complete save data from session + current scene info + player transform
        GameSaveData data = BuildSessionSaveData();
        data.sceneBuildIndex = currentScene.buildIndex;
        data.sceneName = currentScene.name;
        data.saveTimestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        if (PlayerController.Instance != null)
        {
            PlayerController.Instance.SaveData(data);
        }

        // 3. Serialize to JSON
        string json = JsonUtility.ToJson(data, prettyPrint: true);

        // 4. Store in PlayerPrefs (safe and synchronous in WebGL / IndexedDB)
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
    /// Resets all in-memory tracking of collected items, puzzles, and custom objects.
    /// Call when starting a new game or restarting without saving.
    /// </summary>
    public void ClearRuntimeSession()
    {
        _collectedObjectIds.Clear();
        _sessionPuzzles.Clear();
        _sessionCustomObjects.Clear();
        _readDialogTriggerIds.Clear();
        _sessionClassroomUnlocked = false;
        _sessionDormToClassCutscenePlayed = false;
        _hasLoadedFromDiskInSession = false;
        _pendingLoadData = null;

        if (_applyDataCoroutine != null)
        {
            StopCoroutine(_applyDataCoroutine);
            _applyDataCoroutine = null;
        }

        Debug.Log("[SaveManager] Runtime session cleared.");
    }

    /// <summary>
    /// Reads JSON storage for the specified slot, reloads the scene cleanly, and restores game state.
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

        if (_applyDataCoroutine != null)
        {
            StopCoroutine(_applyDataCoroutine);
            _applyDataCoroutine = null;
        }

        // Replace runtime session strictly with the loaded save slot data
        SyncSessionFromSaveData(data);
        _hasLoadedFromDiskInSession = true;

        Debug.Log($"[SaveManager] Loading saved game (Slot {slot}, scene '{data.sceneName}' index {data.sceneBuildIndex})...");
        _pendingLoadData = data;
        _pendingLoadSlot = slot;

        // Prefer scene name to resolve current build index in case build settings were reordered
        int targetIndex = ResolvePlayableSceneBuildIndex(data.sceneName, data.sceneBuildIndex);

        Fader activeFader = Fader.Instance;
        if (activeFader == null)
        {
            activeFader = FindAnyObjectByType<Fader>(FindObjectsInactive.Include);
        }

        if (activeFader != null && !activeFader.IsChangingScene)
        {
            activeFader.FadeAndChangeScene(targetIndex);
        }
        else
        {
            SceneManager.LoadScene(targetIndex);
        }
    }

    /// <summary>
    /// Resolves the build index for a saved scene, ensuring it never resolves to MainMenu (0) or CutSceneIntroDemo (1).
    /// </summary>
    private static int ResolvePlayableSceneBuildIndex(string savedSceneName, int savedBuildIndex)
    {
        if (!string.IsNullOrEmpty(savedSceneName))
        {
            string trimmed = savedSceneName.Trim();
            if (!IsNonGameplayScene(trimmed))
            {
                for (int i = 2; i < SceneManager.sceneCountInBuildSettings; i++)
                {
                    string scenePath = SceneUtility.GetScenePathByBuildIndex(i);
                    if (string.IsNullOrEmpty(scenePath)) continue;

                    string sceneName = System.IO.Path.GetFileNameWithoutExtension(scenePath);
                    if (string.Equals(sceneName, trimmed, StringComparison.OrdinalIgnoreCase) ||
                        scenePath.EndsWith("/" + trimmed + ".unity", StringComparison.OrdinalIgnoreCase) ||
                        scenePath.EndsWith("\\" + trimmed + ".unity", StringComparison.OrdinalIgnoreCase))
                    {
                        return i;
                    }
                }

                // Explicit WebGL-safe name fallbacks matching EditorBuildSettings order
                if (trimmed.IndexOf("Classroom", StringComparison.OrdinalIgnoreCase) >= 0 && SceneManager.sceneCountInBuildSettings > 5)
                {
                    return 5;
                }
                if (trimmed.IndexOf("Punishment", StringComparison.OrdinalIgnoreCase) >= 0 && SceneManager.sceneCountInBuildSettings > 3)
                {
                    return 3;
                }
                if (trimmed.IndexOf("Dormitory", StringComparison.OrdinalIgnoreCase) >= 0 && SceneManager.sceneCountInBuildSettings > 2)
                {
                    return 2;
                }
            }
        }

        // Never load MainMenu (0) or CutSceneIntroDemo (1) when restoring a saved game
        if (savedBuildIndex >= 2 && savedBuildIndex < SceneManager.sceneCountInBuildSettings)
        {
            return savedBuildIndex;
        }

        // Default to first playable gameplay scene: DormitoryV2 (index 2)
        return SceneManager.sceneCountInBuildSettings > 2 ? 2 : Mathf.Clamp(savedBuildIndex, 0, Mathf.Max(0, SceneManager.sceneCountInBuildSettings - 1));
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
            ClearRuntimeSession();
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
    /// Registers a puzzle as solved immediately in the runtime session and disk save.
    /// </summary>
    public void RegisterPuzzleSolved(string puzzleId, int collectedPieces = -1, int totalPieces = -1)
    {
        if (string.IsNullOrEmpty(puzzleId)) return;

        if (!_sessionPuzzles.TryGetValue(puzzleId, out PuzzleSaveData pData))
        {
            pData = new PuzzleSaveData { puzzleId = puzzleId };
            _sessionPuzzles[puzzleId] = pData;
        }

        pData.isSolved = true;
        if (collectedPieces >= 0) pData.collectedPieces = collectedPieces;
        if (totalPieces >= 0) pData.totalPieces = totalPieces;
    }

    /// <summary>
    /// Registers a dialogue trigger as read/played so it is preserved across scene changes and saves.
    /// </summary>
    public void RegisterDialogTriggerRead(string uniqueId)
    {
        if (!string.IsNullOrEmpty(uniqueId))
        {
            _readDialogTriggerIds.Add(uniqueId);
        }
    }

    /// <summary>
    /// Unregisters a dialogue trigger from read status.
    /// </summary>
    public void UnregisterDialogTriggerRead(string uniqueId)
    {
        if (!string.IsNullOrEmpty(uniqueId))
        {
            _readDialogTriggerIds.Remove(uniqueId);
        }
    }

    /// <summary>
    /// Checks whether a dialogue trigger with the specified ID has already been read/played.
    /// </summary>
    public bool IsDialogTriggerRead(string uniqueId)
    {
        return !string.IsNullOrEmpty(uniqueId) && _readDialogTriggerIds.Contains(uniqueId);
    }

    /// <summary>
    /// Checks whether the transition is between playable gameplay scenes,
    /// and saves progress into persistent storage.
    /// </summary>
    public static void SaveOnSceneTransition(int targetBuildIndex, string targetSceneName = null)
    {
        if (Instance == null) return;

        Scene currentScene = SceneManager.GetActiveScene();
        if (!currentScene.IsValid()) return;

        // Never auto-save if outgoing scene is a non-gameplay scene
        if (IsNonGameplayScene(currentScene.name, currentScene.buildIndex))
        {
            return;
        }

        // Never auto-save if returning to MainMenu or CutSceneIntroDemo
        if ((targetBuildIndex >= 0 && targetBuildIndex < 2) ||
            (!string.IsNullOrEmpty(targetSceneName) && string.Equals(targetSceneName, "MainMenu", StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        Instance.SaveGame(Instance.CurrentActiveSlot);
        Debug.Log($"[SaveManager] Saved scene progress for '{currentScene.name}' before transitioning to target scene (index {targetBuildIndex}, '{targetSceneName}').");
    }

    /// <summary>
    /// Checks whether the transition is leaving the Dormitory scene for the School/Classroom scene,
    /// and saves the Dormitory progress into persistent storage.
    /// </summary>
    public static void SaveIfTransitioningFromDormitoryToSchool(int targetBuildIndex, string targetSceneName = null)
    {
        SaveOnSceneTransition(targetBuildIndex, targetSceneName);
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

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Do not consume pending save data if an intermediate non-gameplay scene (MainMenu, CutSceneIntroDemo, BookLevelSelector) loaded
        if (IsNonGameplayScene(scene.name, scene.buildIndex))
        {
            return;
        }

        if (_applyDataCoroutine != null)
        {
            StopCoroutine(_applyDataCoroutine);
            _applyDataCoroutine = null;
        }

        if (_pendingLoadData != null)
        {
            GameSaveData loadData = _pendingLoadData;
            int loadSlot = _pendingLoadSlot;
            _pendingLoadData = null;
            _applyDataCoroutine = StartCoroutine(ApplySaveDataRoutine(loadData, loadSlot, restorePlayerTransform: true));
        }
        else if (_collectedObjectIds.Count > 0 || _sessionPuzzles.Count > 0 || _sessionCustomObjects.Count > 0 || _readDialogTriggerIds.Count > 0 || _sessionClassroomUnlocked || _sessionDormToClassCutscenePlayed)
        {
            // Normal scene transition during an active session (e.g. walking through a door/teleporter between Classroom and Dormitory).
            // Restore collected items, Book UI pieces, and puzzle progress for this scene without overriding the player's door spawn position.
            GameSaveData sessionData = BuildSessionSaveData();
            _applyDataCoroutine = StartCoroutine(ApplySaveDataRoutine(sessionData, _currentActiveSlot, restorePlayerTransform: false));
        }
        else if (_autoLoadOnStart && HasSaveData(_currentActiveSlot))
        {
            // Only auto-restore from active save slot when explicitly configured to auto-load on start
            GameSaveData savedData = GetSaveDataForSlot(_currentActiveSlot);
            if (savedData != null)
            {
                SyncSessionFromSaveData(savedData);
                _hasLoadedFromDiskInSession = true;
                _applyDataCoroutine = StartCoroutine(ApplySaveDataRoutine(savedData, _currentActiveSlot, restorePlayerTransform: false));
            }
        }
    }

    private IEnumerator ApplySaveDataRoutine(GameSaveData data, int slot, bool restorePlayerTransform)
    {
        // Wait 1 frame so Awake and Start have completed on all objects in the scene
        yield return null;

        Debug.Log($"[SaveManager] Applying {(restorePlayerTransform ? $"saved data (Slot {slot})" : "active session state")} to scene '{SceneManager.GetActiveScene().name}'...");

        var saveables = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include).OfType<ISaveable>().ToList();

        // Pass 1: Restore all pickups and generic world objects FIRST (so Book UI pieces and pickup flags are settled before puzzles check them)
        foreach (var saveable in saveables)
        {
            if (saveable is Puzzle || saveable is MissingLettersPuzzle || saveable is PlayerController) continue;

            try
            {
                saveable.LoadData(data);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Error loading state into {saveable.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
            }
        }

        // Pass 2: Restore all puzzles SECOND (so StitchesPuzzle / MissingLettersPuzzle can accurately reconcile piece counts)
        foreach (var saveable in saveables)
        {
            if (!(saveable is Puzzle) && !(saveable is MissingLettersPuzzle)) continue;

            try
            {
                saveable.LoadData(data);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Error loading puzzle state into {saveable.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
            }
        }

        // Pass 3: Restore PlayerController position & rotation ONLY when explicitly loading a saved slot
        if (restorePlayerTransform)
        {
            foreach (var saveable in saveables)
            {
                if (!(saveable is PlayerController)) continue;

                try
                {
                    saveable.LoadData(data);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[SaveManager] Error loading player state: {ex.Message}\n{ex.StackTrace}");
                }
            }
        }

        // Capture reconciled puzzle states back into the runtime session
        CaptureCurrentSceneStateIntoSession();

        _applyDataCoroutine = null;

        if (restorePlayerTransform)
        {
            Debug.Log($"[SaveManager] Slot {slot} game state restored successfully!");
            OnSlotLoaded?.Invoke(slot, data);
        }
    }

    #endregion
}

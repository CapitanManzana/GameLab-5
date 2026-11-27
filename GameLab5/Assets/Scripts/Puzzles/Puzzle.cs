using UnityEngine;
using UnityEngine.Events;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/* =========================================================================================================
 * PUZZLE (BASE ABSTRACT CLASS)
 * =========================================================================================================
 * Serves as the base class for all environmental and minigame puzzles in the game.
 * Implements IInteractable so the player can interact with the puzzle station in first-person.
 * 
 * PURPOSE:
 * - Provides core lifecycle methods (StartPuzzle, ExitPuzzle, CompletePuzzle).
 * - Manages input switching between exploration and puzzle UI.
 * - Allows derived classes (like StitchesPuzzle) to implement specific puzzle rules easily.
 * =========================================================================================================
 */
/// <summary>
/// Abstract foundational base class for all environmental and minigame puzzles, implementing <see cref="IInteractable"/> and <see cref="ISaveable"/>.
/// </summary>
public abstract class Puzzle : MonoBehaviour, IInteractable, ISaveable
{
    [Header("Save System")]
    [Tooltip("Unique ID for this puzzle. If left empty, one will be generated automatically based on scene and name.")]
    [SerializeField] private string _puzzleId;

    [Header("Puzzle Settings")]
    [Tooltip("Prompt displayed when aiming at this puzzle before it is solved.")]
    [SerializeField] private string _promptMessage = "Interact with Puzzle";

    [Tooltip("Prompt displayed after the puzzle has been solved.")]
    [SerializeField] private string _solvedPromptMessage = "Puzzle Solved";

    [Tooltip("If true, interacting freezes player movement and unlocks the mouse cursor.")]
    [SerializeField] private bool _freezePlayer = true;

    [Header("Puzzle Events")]
    [Tooltip("Fired when the puzzle is successfully completed.")]
    public UnityEvent OnPuzzleCompleted;

    // Runtime state
    private bool _isSolved = false;
    protected int _interactionStartFrame = -1;

    /// <summary>
    /// Currently active freezing puzzle (if any), used to prevent cursor re-locking and orphaned exit states.
    /// </summary>
    public static Puzzle ActivePuzzle { get; private set; }
    public static bool IsAnyPuzzleActive => ActivePuzzle != null && ActivePuzzle.CurrentPlayer != null;

    #region Public Properties
    /// <summary>
    /// Indicates whether the puzzle has already been solved.
    /// </summary>
    public bool IsSolved => _isSolved;

    /// <summary>
    /// Reference to the player currently interacting with this puzzle.
    /// </summary>
    public PlayerController CurrentPlayer { get; private set; }

    /// <summary>
    /// Dynamic prompt message displayed on screen.
    /// </summary>
    public virtual string PromptMessage => _isSolved ? _solvedPromptMessage : _promptMessage;

    [Header("Localization Settings")]
    [SerializeField] private UnityEngine.Localization.LocalizedString _localizedPrompt;
    [SerializeField] private UnityEngine.Localization.LocalizedString _localizedSolvedPrompt;

    public virtual UnityEngine.Localization.LocalizedString LocalizedPrompt
    {
        get
        {
            if (_isSolved)
            {
                return (_localizedSolvedPrompt != null && !_localizedSolvedPrompt.IsEmpty)
                    ? _localizedSolvedPrompt
                    : new UnityEngine.Localization.LocalizedString("UI", "prompt.puzzle_solved");
            }
            return (_localizedPrompt != null && !_localizedPrompt.IsEmpty)
                ? _localizedPrompt
                : new UnityEngine.Localization.LocalizedString("UI", "prompt.puzzle_interact");
        }
    }

    /// <summary>
    /// Halts player movement and frees the cursor when interacting.
    /// Does not freeze the player if the puzzle is already solved.
    /// </summary>
    public virtual bool FreezePlayer => !_isSolved && _freezePlayer;
    #endregion

    #region IInteractable Implementation
    /// <summary>
    /// Called when the player presses the interact key ('E') on this puzzle.
    /// </summary>
    public virtual void OnInteract(PlayerController player)
    {
        if (_isSolved) return;

        CurrentPlayer = FreezePlayer ? player : null;
        if (CurrentPlayer != null)
        {
            ActivePuzzle = this;
        }
        _interactionStartFrame = Time.frameCount;

        // Switch input map to interact mode only if this puzzle freezes exploration
        if (FreezePlayer && InputManager.Instance != null)
        {
            InputManager.Instance.DisablePlayerInput();
            InputManager.Instance.EnableInteractInput();
        }

        StartPuzzle();
    }

    /// <summary>
    /// Checks for input to exit the puzzle when the player is interacting with it.
    /// </summary>
    protected virtual void Update()
    {
        if (CurrentPlayer != null && Time.frameCount != _interactionStartFrame)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && (kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
            {
                ExitInteraction();
            }
#else
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape))
            {
                ExitInteraction();
            }
#endif
        }
    }

    /// <summary>
    /// Called when the player presses the exit/cancel key (E or Escape) to leave the puzzle.
    /// </summary>
    public virtual void OnExitInteract()
    {
        // Restore exploration movement input
        if (InputManager.Instance != null)
        {
            InputManager.Instance.EnablePlayerInput();
            InputManager.Instance.DisableInteractInput();
        }

        ExitPuzzle();
        if (ActivePuzzle == this)
        {
            ActivePuzzle = null;
        }
        CurrentPlayer = null;
    }

    protected virtual void OnDisable()
    {
        if (ActivePuzzle == this)
        {
            ActivePuzzle = null;
        }
    }
    #endregion

    #region Abstract & Virtual Methods
    /// <summary>
    /// Override this in derived puzzles to open the puzzle UI or start the minigame.
    /// </summary>
    protected abstract void StartPuzzle();

    /// <summary>
    /// Override this in derived puzzles to hide the puzzle UI or cleanup.
    /// </summary>
    protected abstract void ExitPuzzle();

    /// <summary>
    /// Marks the puzzle as solved and fires completion events.
    /// </summary>
    public virtual void CompletePuzzle()
    {
        _isSolved = true;
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.RegisterPuzzleSolved(PuzzleId);
        }
        OnPuzzleCompleted?.Invoke();
    }

    /// <summary>
    /// Helper to programmatically exit the puzzle interaction (e.g. from a UI close button).
    /// </summary>
    public void ExitInteraction()
    {
        if (CurrentPlayer != null)
        {
            CurrentPlayer.ForceExitInteraction();
        }
        else
        {
            OnExitInteract();
        }
    }
    #endregion

    #region ISaveable Implementation
    public string PuzzleId
    {
        get
        {
            if (string.IsNullOrEmpty(_puzzleId))
            {
                string sceneName = gameObject.scene.IsValid() ? gameObject.scene.name : "Scene";
                _puzzleId = $"{sceneName}_{gameObject.name}";
            }
            return _puzzleId;
        }
    }

#if UNITY_EDITOR
    protected virtual void OnValidate()
    {
        if (string.IsNullOrEmpty(_puzzleId) && !Application.isPlaying && gameObject.scene.IsValid() && !UnityEditor.PrefabUtility.IsPartOfPrefabAsset(this) && !UnityEditor.AssetDatabase.IsAssetImportWorkerProcess())
        {
            _puzzleId = gameObject.name;
            UnityEditor.EditorUtility.SetDirty(this);
        }
    }
#endif

    public virtual void SaveData(GameSaveData data)
    {
        string id = PuzzleId;
        var pData = data.puzzles.Find(p => p.puzzleId == id);
        if (pData == null)
        {
            pData = new PuzzleSaveData { puzzleId = id };
            data.puzzles.Add(pData);
        }

        pData.isSolved = _isSolved || pData.isSolved;
        OnSavePuzzleData(pData);
    }

    public virtual void LoadData(GameSaveData data)
    {
        string id = PuzzleId;
        var pData = data != null && data.puzzles != null ? data.puzzles.Find(p => p.puzzleId == id) : null;
        if (pData != null)
        {
            _isSolved = pData.isSolved;
            OnLoadPuzzleData(pData);
            if (_isSolved)
            {
                OnPuzzleLoadedAsSolved();
            }
        }
        else
        {
            _isSolved = false;
            OnLoadPuzzleData(new PuzzleSaveData { puzzleId = id, isSolved = false, collectedPieces = 0 });
        }
    }

    /// <summary>
    /// Derived puzzles can override this to store additional puzzle-specific save fields.
    /// </summary>
    protected virtual void OnSavePuzzleData(PuzzleSaveData data) { }

    /// <summary>
    /// Derived puzzles can override this to restore additional puzzle-specific save fields.
    /// </summary>
    protected virtual void OnLoadPuzzleData(PuzzleSaveData data) { }

    /// <summary>
    /// Called when the puzzle was already solved in the loaded save data.
    /// Derived classes can override this to update visual props or prevent re-triggering.
    /// </summary>
    protected virtual void OnPuzzleLoadedAsSolved() { }
    #endregion
}


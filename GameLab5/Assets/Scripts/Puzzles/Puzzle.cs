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
/// Abstract foundational base class for all environmental and minigame puzzles, implementing <see cref="IInteractable"/>.
/// </summary>
public abstract class Puzzle : MonoBehaviour, IInteractable
{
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

    /// <summary>
    /// Halts player movement and frees the cursor when interacting.
    /// </summary>
    public virtual bool FreezePlayer => _freezePlayer;
    #endregion

    #region IInteractable Implementation
    /// <summary>
    /// Called when the player presses the interact key ('E') on this puzzle.
    /// </summary>
    public virtual void OnInteract(PlayerController player)
    {
        if (_isSolved) return;

        CurrentPlayer = FreezePlayer ? player : null;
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
        CurrentPlayer = null;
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
}

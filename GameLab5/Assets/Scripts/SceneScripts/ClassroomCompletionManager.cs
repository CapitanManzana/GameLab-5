using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

/// <summary>
/// Monitors all puzzles in the Classroom scene and triggers a smooth Fader scene transition
/// to the designated End Scene once every tracked puzzle has been solved.
/// </summary>
public class ClassroomCompletionManager : MonoBehaviour
{
    [Header("Tracked Puzzles")]
    [Tooltip("Explicit list of puzzles required to complete the classroom. Leave empty to automatically track every Puzzle in this scene.")]
    [SerializeField] private List<Puzzle> _requiredPuzzles = new List<Puzzle>();

    [Header("End Scene Transition")]
    [Tooltip("Name of the destination scene loaded once all classroom puzzles are solved.")]
    [SerializeField] private string _targetSceneName = "EndScene";

    [Tooltip("Fallback build index if Target Scene Name is empty.")]
    [SerializeField] private int _fallbackBuildIndex = 6;

    [Tooltip("If true, waits for any active puzzle completion dialogue to finish before fading out.")]
    [SerializeField] private bool _waitForDialogueToFinish = true;

    [Tooltip("Seconds to wait after puzzle completion (and dialogue, if enabled) before starting the fade.")]
    [Min(0f)]
    [SerializeField] private float _delayBeforeFade = 1.0f;

    [Tooltip("If true, checks completion immediately on Start (disabled by default so loading an already-completed save does not trap the player).")]
    [SerializeField] private bool _checkOnStart = false;

    [Header("Events")]
    [Tooltip("Invoked as soon as all tracked puzzles in the classroom are detected as solved.")]
    public UnityEvent OnAllPuzzlesCompleted;

    private readonly List<Puzzle> _trackedPuzzles = new List<Puzzle>();
    private bool _hasTriggered = false;
    private Coroutine _transitionCoroutine;

    /// <summary>
    /// True once all tracked puzzles have been confirmed solved and the transition sequence has started.
    /// </summary>
    public bool HasTriggered => _hasTriggered;

    /// <summary>
    /// Read-only list of puzzles currently being monitored by this manager.
    /// </summary>
    public IReadOnlyList<Puzzle> TrackedPuzzles => _trackedPuzzles;

    private void Start()
    {
        RegisterTrackedPuzzles();

        if (_checkOnStart)
        {
            CheckAllPuzzlesCompleted();
        }
    }

    private void OnDestroy()
    {
        UnregisterTrackedPuzzles();
    }

    private void RegisterTrackedPuzzles()
    {
        UnregisterTrackedPuzzles();
        _trackedPuzzles.Clear();

        if (_requiredPuzzles != null && _requiredPuzzles.Count > 0)
        {
            for (int i = 0; i < _requiredPuzzles.Count; i++)
            {
                AddTrackedPuzzle(_requiredPuzzles[i]);
            }
        }
        else
        {
            Puzzle[] scenePuzzles = FindObjectsByType<Puzzle>(FindObjectsInactive.Include);
            Scene currentScene = gameObject.scene;
            for (int i = 0; i < scenePuzzles.Length; i++)
            {
                Puzzle puzzle = scenePuzzles[i];
                if (puzzle != null && puzzle.gameObject.scene == currentScene)
                {
                    AddTrackedPuzzle(puzzle);
                }
            }
        }
    }

    private void AddTrackedPuzzle(Puzzle puzzle)
    {
        if (puzzle == null || _trackedPuzzles.Contains(puzzle))
        {
            return;
        }

        _trackedPuzzles.Add(puzzle);
        puzzle.OnPuzzleCompleted.AddListener(HandlePuzzleCompleted);
    }

    private void UnregisterTrackedPuzzles()
    {
        for (int i = 0; i < _trackedPuzzles.Count; i++)
        {
            Puzzle puzzle = _trackedPuzzles[i];
            if (puzzle != null)
            {
                puzzle.OnPuzzleCompleted.RemoveListener(HandlePuzzleCompleted);
            }
        }
    }

    private void HandlePuzzleCompleted()
    {
        CheckAllPuzzlesCompleted();
    }

    /// <summary>
    /// Returns true if at least one puzzle is tracked and every valid tracked puzzle is solved.
    /// </summary>
    public bool AreAllPuzzlesSolved()
    {
        if (_trackedPuzzles.Count == 0)
        {
            return false;
        }

        bool hasValidPuzzle = false;
        for (int i = 0; i < _trackedPuzzles.Count; i++)
        {
            Puzzle puzzle = _trackedPuzzles[i];
            if (puzzle == null)
            {
                continue;
            }

            hasValidPuzzle = true;
            if (!puzzle.IsSolved)
            {
                return false;
            }
        }

        return hasValidPuzzle;
    }

    /// <summary>
    /// Evaluates whether all classroom puzzles are finished and triggers the End Scene transition once.
    /// </summary>
    public void CheckAllPuzzlesCompleted()
    {
        if (_hasTriggered || !AreAllPuzzlesSolved())
        {
            return;
        }

        _hasTriggered = true;
        OnAllPuzzlesCompleted?.Invoke();

        if (_transitionCoroutine != null)
        {
            StopCoroutine(_transitionCoroutine);
        }
        _transitionCoroutine = StartCoroutine(TransitionToEndSceneRoutine());
    }

    private IEnumerator TransitionToEndSceneRoutine()
    {
        // Wait one frame so the completing puzzle can open its completion dialogue or finish exiting its UI.
        yield return null;

        if (_waitForDialogueToFinish)
        {
            while (IsDialogueActive())
            {
                yield return null;
            }

            // One extra frame settle check in case dialogue transitions to a queued line.
            yield return null;
            while (IsDialogueActive())
            {
                yield return null;
            }
        }

        if (_delayBeforeFade > 0f)
        {
            yield return new WaitForSecondsRealtime(_delayBeforeFade);
        }

        TriggerEndSceneTransition();
        _transitionCoroutine = null;
    }

    private static bool IsDialogueActive()
    {
        return DialogController.Instance != null &&
               (DialogController.Instance.IsTalking || DialogController.Instance.IsTyping);
    }

    private void TriggerEndSceneTransition()
    {
        PlayerController.NotifyOutgoingScene();

        Fader fader = Fader.Instance != null
            ? Fader.Instance
            : FindAnyObjectByType<Fader>(FindObjectsInactive.Include);

        if (fader != null && !fader.IsChangingScene)
        {
            if (!string.IsNullOrEmpty(_targetSceneName) && Application.CanStreamedLevelBeLoaded(_targetSceneName))
            {
                fader.FadeAndChangeScene(_targetSceneName);
                return;
            }

            int targetIndex = _fallbackBuildIndex >= 0 ? _fallbackBuildIndex : 6;
            if (targetIndex >= 0 && targetIndex < SceneManager.sceneCountInBuildSettings)
            {
                fader.FadeAndChangeScene(targetIndex);
                return;
            }
        }

        if (!string.IsNullOrEmpty(_targetSceneName) && Application.CanStreamedLevelBeLoaded(_targetSceneName))
        {
            SaveManager.SaveOnSceneTransition(-1, _targetSceneName);
            if (SaveManager.Instance != null && !SaveManager.Instance.HasPendingSlotLoad)
            {
                SaveManager.Instance.CaptureCurrentSceneStateIntoSession();
            }
            SceneManager.LoadScene(_targetSceneName);
        }
        else
        {
            int targetIndex = _fallbackBuildIndex >= 0 ? _fallbackBuildIndex : 6;
            if (targetIndex >= 0 && targetIndex < SceneManager.sceneCountInBuildSettings)
            {
                SaveManager.SaveOnSceneTransition(targetIndex);
                if (SaveManager.Instance != null && !SaveManager.Instance.HasPendingSlotLoad)
                {
                    SaveManager.Instance.CaptureCurrentSceneStateIntoSession();
                }
                SceneManager.LoadScene(targetIndex);
            }
            else
            {
                Debug.LogWarning("[ClassroomCompletionManager] No valid target scene name or build index configured for End Scene transition.");
            }
        }
    }
}

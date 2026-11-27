using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Controls the End Scene cutscene flow. Supports Unity Timeline (PlayableDirector),
/// video playback via <see cref="CutSceneHandler"/>, or a timed placeholder fallback
/// when neither cutscene asset has been assigned yet, then fades to the next scene.
/// </summary>
public class EndCutsceneController : MonoBehaviour
{
    private enum PlaybackMode
    {
        None,
        Timeline,
        Video,
        Placeholder
    }

    [Header("Cutscene Sources")]
    [Tooltip("Optional Timeline PlayableDirector. Used first if a PlayableAsset is assigned.")]
    [SerializeField] private PlayableDirector _playableDirector;

    [Tooltip("Optional CutSceneHandler for video playback. Used if no Timeline asset is assigned and a video source exists.")]
    [SerializeField] private CutSceneHandler _videoCutSceneHandler;

    [Header("Next Scene Transition")]
    [Tooltip("Scene name loaded when the end cutscene finishes or is skipped.")]
    [SerializeField] private string _nextSceneName = "MainMenu";

    [Tooltip("Fallback build index if Next Scene Name is empty (1 = MainMenu).")]
    [SerializeField] private int _fallbackBuildIndex = 1;

    [Header("Playback & Skip Settings")]
    [Tooltip("Allow the player to skip the Timeline or placeholder cutscene with Space, Enter, Escape, or Left Click.")]
    [SerializeField] private bool _allowSkip = true;

    [Tooltip("Duration in seconds before returning to the next scene if no Timeline asset or video file is assigned yet.")]
    [Min(0.1f)]
    [SerializeField] private float _placeholderDuration = 3f;

    [Header("Events")]
    [Tooltip("Invoked when a Timeline or placeholder end cutscene finishes before transitioning.")]
    public UnityEvent OnEndCutsceneFinished;

    private const float SkipGracePeriod = 0.5f;

    private PlaybackMode _activeMode = PlaybackMode.None;
    private bool _isFinished = false;
    private float _elapsedTime = 0f;
    private Coroutine _placeholderCoroutine;

    private void Start()
    {
        CursorHelper.UnlockCursor();

        if (_playableDirector == null)
        {
            _playableDirector = GetComponent<PlayableDirector>();
        }

        if (_videoCutSceneHandler == null)
        {
            _videoCutSceneHandler = GetComponent<CutSceneHandler>();
        }

        // Priority 1: Timeline PlayableDirector with an assigned asset
        if (_playableDirector != null && _playableDirector.playableAsset != null)
        {
            _activeMode = PlaybackMode.Timeline;
            _playableDirector.stopped -= HandleDirectorStopped;
            _playableDirector.stopped += HandleDirectorStopped;
            _playableDirector.Play();
            return;
        }

        // Priority 2: Video cutscene via CutSceneHandler
        if (_videoCutSceneHandler != null && _videoCutSceneHandler.HasVideoSource())
        {
            _activeMode = PlaybackMode.Video;
            _videoCutSceneHandler.StartCutscene();
            return;
        }

        // Priority 3: Safe placeholder fallback until a Timeline or Video asset is added
        _activeMode = PlaybackMode.Placeholder;
        Debug.LogWarning($"[EndCutsceneController] No Timeline PlayableAsset or VideoClip/EndCutscene.mp4 assigned yet. Returning to '{_nextSceneName}' after {_placeholderDuration}s.");
        _placeholderCoroutine = StartCoroutine(PlaceholderRoutine());
    }

    private void Update()
    {
        if (_isFinished || (_activeMode != PlaybackMode.Timeline && _activeMode != PlaybackMode.Placeholder))
        {
            return;
        }

        _elapsedTime += Time.unscaledDeltaTime;
        if (!_allowSkip || _elapsedTime <= SkipGracePeriod)
        {
            return;
        }

        if (WasSkipInputPressed())
        {
            FinishCutscene();
        }
    }

    private void OnDestroy()
    {
        if (_playableDirector != null)
        {
            _playableDirector.stopped -= HandleDirectorStopped;
        }
    }

    private static bool WasSkipInputPressed()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null && (kb.spaceKey.wasPressedThisFrame ||
                           kb.enterKey.wasPressedThisFrame ||
                           kb.numpadEnterKey.wasPressedThisFrame ||
                           kb.escapeKey.wasPressedThisFrame))
        {
            return true;
        }

        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
        {
            return true;
        }
#else
        if (Input.GetKeyDown(KeyCode.Space) ||
            Input.GetKeyDown(KeyCode.Return) ||
            Input.GetKeyDown(KeyCode.KeypadEnter) ||
            Input.GetKeyDown(KeyCode.Escape) ||
            Input.GetMouseButtonDown(0))
        {
            return true;
        }
#endif
        return false;
    }

    private IEnumerator PlaceholderRoutine()
    {
        yield return new WaitForSecondsRealtime(_placeholderDuration);
        _placeholderCoroutine = null;
        FinishCutscene();
    }

    private void HandleDirectorStopped(PlayableDirector director)
    {
        FinishCutscene();
    }

    /// <summary>
    /// Completes the end cutscene and fades to the configured next scene.
    /// </summary>
    public void FinishCutscene()
    {
        if (_isFinished)
        {
            return;
        }
        _isFinished = true;

        if (_placeholderCoroutine != null)
        {
            StopCoroutine(_placeholderCoroutine);
            _placeholderCoroutine = null;
        }

        if (_playableDirector != null)
        {
            _playableDirector.stopped -= HandleDirectorStopped;
            if (_playableDirector.state == PlayState.Playing)
            {
                _playableDirector.Stop();
            }
        }

        CursorHelper.UnlockCursor();
        OnEndCutsceneFinished?.Invoke();

        TransitionToNextScene();
    }

    private void TransitionToNextScene()
    {
        Fader fader = Fader.Instance != null
            ? Fader.Instance
            : FindAnyObjectByType<Fader>(FindObjectsInactive.Include);

        if (fader != null && !fader.IsChangingScene)
        {
            if (!string.IsNullOrEmpty(_nextSceneName))
            {
                fader.FadeAndChangeScene(_nextSceneName);
                return;
            }

            if (_fallbackBuildIndex >= 0 && _fallbackBuildIndex < SceneManager.sceneCountInBuildSettings)
            {
                fader.FadeAndChangeScene(_fallbackBuildIndex);
                return;
            }
        }

        if (!string.IsNullOrEmpty(_nextSceneName))
        {
            SceneManager.LoadScene(_nextSceneName);
        }
        else if (_fallbackBuildIndex >= 0 && _fallbackBuildIndex < SceneManager.sceneCountInBuildSettings)
        {
            SceneManager.LoadScene(_fallbackBuildIndex);
        }
        else
        {
            Debug.LogWarning("[EndCutsceneController] No valid next scene name or build index configured.");
        }
    }
}

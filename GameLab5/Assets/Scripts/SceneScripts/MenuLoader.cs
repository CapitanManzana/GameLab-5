using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Handles playback of the intro cutscene across WebGL and Standalone builds.
/// Uses a dedicated RenderTexture and fullscreen UI overlay to guarantee flawless
/// visual rendering in Universal Render Pipeline (URP) without relying on 3D material overrides.
/// </summary>
public class MenuLoader : MonoBehaviour {
    [Header("UI References")]
    [Tooltip("Optional legacy menu GameObject. Kept hidden when transitioning directly to the first gameplay level.")]
    [SerializeField] private GameObject menu;

    [Header("Scene Transition")]
    [Tooltip("Name of the default gameplay scene to load if no menu is used.")]
    [SerializeField] private string _nextSceneName = "MainMenu";

    [Tooltip("Fallback build index of the default gameplay scene to load (2 = DormitoryV2).")]
    [SerializeField] private int _nextSceneBuildIndex = 1;

    [Tooltip("If true, automatically transitions to the gameplay scene when the cutscene ends. If false, activates the level selector menu so the player can choose where to go.")]
    [SerializeField] private bool _loadNextSceneOnEnd = true;

    [Header("Level Selector Destination Scenes")]
    [Tooltip("Name of the dormitory gameplay scene (default: DormitoryV2).")]
    [SerializeField] private string _dormitorySceneName = "DormitoryV2";
    [SerializeField] private int _dormitoryBuildIndex = 2;

    [Tooltip("Name of the classroom gameplay scene (default: ClassroomV2).")]
    [SerializeField] private string _classroomSceneName = "ClassroomV2";
    [SerializeField] private int _classroomBuildIndex = 5;

    [Tooltip("Name of the courtyard gameplay scene (default: ClassroomV2).")]
    [SerializeField] private string _courtyardSceneName = "ClassroomV2";
    [SerializeField] private int _courtyardBuildIndex = 5;

    [Header("Cutscene Settings")]
    [Tooltip("Maximum fallback duration in seconds in case video completion fails to fire.")]
    [SerializeField] private float _fallbackDuration = 20f;

    [Tooltip("Allow the player to skip the cutscene with keyboard or mouse click.")]
    [SerializeField] private bool _allowSkip = false;
    private GameObject _canvasGo;
    private RawImage _rawImage;
    private AspectRatioFitter _fitter;
    private bool _isEnded = false;
    private Coroutine _fallbackCoroutine;
    private float _timeSinceStart = 0f;
    private const float SkipGracePeriod = 0.5f;

    private void Start() {
        string currentSceneName = gameObject.scene.IsValid() ? gameObject.scene.name : string.Empty;
        if (string.Equals(currentSceneName, "DormToClass", System.StringComparison.OrdinalIgnoreCase)) {
            if (SaveManager.Instance != null) {
                SaveManager.Instance.MarkDormToClassCutscenePlayed();
                SaveManager.Instance.UnlockClassroom();
            }

            if (string.IsNullOrEmpty(_nextSceneName) ||
                string.Equals(_nextSceneName, "MainMenu", System.StringComparison.OrdinalIgnoreCase) ||
                string.Equals(_nextSceneName, "Temp Classroom", System.StringComparison.OrdinalIgnoreCase)) {
                _nextSceneName = "ClassroomV2";
            }
            if (_nextSceneBuildIndex <= 1 || _nextSceneBuildIndex == 4) {
                _nextSceneBuildIndex = 5;
            }
        }

        _fallbackCoroutine = StartCoroutine(FallbackTimerRoutine(_fallbackDuration));
    }

    private void Update() {
        if (_isEnded) return;

        _timeSinceStart += Time.unscaledDeltaTime;

        if (!_allowSkip) return;

        bool skipRequested = false;

#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null) {
            if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame ||
                kb.numpadEnterKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame) {
                skipRequested = true;
            }
        }

        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame) {
            if (_allowSkip && _timeSinceStart > SkipGracePeriod) {
                skipRequested = true;
            }
        }
#else
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || 
            Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Escape))
        {
            skipRequested = true;
        }

        if (Input.GetMouseButtonDown(0))
        {
            if (_allowSkip && _timeSinceStart > SkipGracePeriod)
            {
                skipRequested = true;
            }
        }
#endif

        if (_allowSkip && skipRequested) {
            EndCutscene();
        }
    }

    private void HandleVideoPrepared(VideoPlayer vp) {
        if (_isEnded) return;

        // Update aspect ratio if video dimensions are known
        if (vp.width > 0 && vp.height > 0 && _fitter != null) {
            _fitter.aspectRatio = (float)vp.width / (float)vp.height;
        }

        // Adapt fallback duration to the actual video duration with extra safety margin
        if (vp.length > 0) {
            float speed = vp.playbackSpeed > 0f ? vp.playbackSpeed : 1f;
            float expectedDuration = (float)(vp.length / speed) + 2f;
            if (_fallbackCoroutine != null) {
                StopCoroutine(_fallbackCoroutine);
            }
            _fallbackCoroutine = StartCoroutine(FallbackTimerRoutine(expectedDuration));
        }

        vp.Play();
    }

    private void HandleVideoFinished(VideoPlayer vp) {
        EndCutscene();
    }

    private void HandleVideoError(VideoPlayer vp, string message) {
        Debug.LogWarning($"[CutSceneHandler] VideoPlayer encountered an error: {message}. Source: {vp.source}");

        // If VideoClip failed, try fallback to StreamingAssets URL before skipping
        if (vp.source == VideoSource.VideoClip) {
            string fullPath = Path.Combine(Application.streamingAssetsPath, "Cutscene.mp4");
            if (File.Exists(fullPath)) {
                Debug.LogWarning("[CutSceneHandler] Retrying playback using StreamingAssets file URL fallback...");
                vp.source = VideoSource.Url;
                vp.url = fullPath;
                vp.Prepare();
                return;
            }
        }

        EndCutscene();
    }

    private IEnumerator FallbackTimerRoutine(float duration) {
        yield return new WaitForSecondsRealtime(duration);
        if (!_isEnded) {
            Debug.LogWarning("[CutSceneHandler] Cutscene reached fallback safety timeout. Activating menu.");
            EndCutscene();
        }
    }

    private void EndCutscene() {
        if (_isEnded) return;
        _isEnded = true;

        if (_fallbackCoroutine != null) {
            StopCoroutine(_fallbackCoroutine);
            _fallbackCoroutine = null;
        }


        // Always ensure the mouse cursor is unlocked and visible for the main menu UI
        CursorHelper.UnlockCursor();

        if (menu != null) {
            menu.SetActive(false);
        }

        StartCoroutine(FadeToBlackAndLoadNextSceneRoutine());
    }

    private void SetupLevelSelectorButtons() {
        if (menu == null) return;

        Canvas canvas = menu.GetComponent<Canvas>();
        if (canvas != null && canvas.worldCamera == null) {
            canvas.worldCamera = Camera.main;
        }

        CursorHelper.UnlockCursor();

        Button[] buttons = menu.GetComponentsInChildren<Button>(true);
        if (buttons == null || buttons.Length == 0) return;

        Button dormBtn = null;
        foreach (Button b in buttons) {
            if (b.onClick.GetPersistentEventCount() > 0) {
                // Respect buttons with persistent inspector bindings (e.g. Fader.FadeAndChangeScene)
                continue;
            }

            string bName = b.name.ToLowerInvariant();
            if (bName.Contains("dorm") || dormBtn == null) {
                dormBtn = b;
            }
        }

        if (dormBtn != null && dormBtn.onClick.GetPersistentEventCount() == 0) {
            dormBtn.onClick.AddListener(LoadDormitory);
        }
    }

    public void LoadDormitory() => TransitionToTargetScene(_dormitorySceneName, _dormitoryBuildIndex);
    public void LoadClassroom() => TransitionToTargetScene(_classroomSceneName, _classroomBuildIndex);
    public void LoadCourtyard() => TransitionToTargetScene(_courtyardSceneName, _courtyardBuildIndex);

    public void TransitionToTargetScene(string sceneName, int fallbackIndex) {
        CursorHelper.UnlockCursor();
        bool canLoadByName = !string.IsNullOrEmpty(sceneName) && Application.CanStreamedLevelBeLoaded(sceneName);
        Fader fader = Fader.Instance != null ? Fader.Instance : FindAnyObjectByType<Fader>(FindObjectsInactive.Include);
        if (fader != null && !fader.IsChangingScene) {
            if (canLoadByName) {
                fader.FadeAndChangeScene(sceneName);
            }
            else {
                fader.FadeAndChangeScene(fallbackIndex);
            }
        }
        else {
            if (canLoadByName) {
                SceneManager.LoadScene(sceneName);
            }
            else {
                SceneManager.LoadScene(fallbackIndex);
            }
        }
    }


    private IEnumerator FadeToBlackAndLoadNextSceneRoutine() {
        bool canLoadByName = !string.IsNullOrEmpty(_nextSceneName) && Application.CanStreamedLevelBeLoaded(_nextSceneName);
        Fader fader = Fader.Instance != null ? Fader.Instance : FindAnyObjectByType<Fader>(FindObjectsInactive.Include);
        if (fader != null && !fader.IsChangingScene) {
            if (canLoadByName) {
                fader.FadeAndChangeScene(_nextSceneName);
            }
            else {
                fader.FadeAndChangeScene(_nextSceneBuildIndex);
            }
            yield break;
        }

        // Fallback smooth fade to black directly on the cutscene RawImage if no Fader prefab is in the scene
        if (_rawImage != null) {
            float duration = 0.8f;
            float elapsed = 0f;
            Color startColor = _rawImage.color;
            while (elapsed < duration) {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                _rawImage.color = Color.Lerp(startColor, Color.black, t);
                yield return null;
            }
            _rawImage.color = Color.black;
        }

        if (canLoadByName) {
            SceneManager.LoadScene(_nextSceneName);
        }
        else {
            SceneManager.LoadScene(_nextSceneBuildIndex);
        }
    }

    private void LoadNextGameplayScene() {
        bool canLoadByName = !string.IsNullOrEmpty(_nextSceneName) && Application.CanStreamedLevelBeLoaded(_nextSceneName);
        Fader fader = Fader.Instance != null ? Fader.Instance : FindAnyObjectByType<Fader>(FindObjectsInactive.Include);
        if (fader != null && !fader.IsChangingScene) {
            if (canLoadByName) {
                fader.FadeAndChangeScene(_nextSceneName);
            }
            else {
                fader.FadeAndChangeScene(_nextSceneBuildIndex);
            }
        }
        else {
            if (canLoadByName) {
                SceneManager.LoadScene(_nextSceneName);
            }
            else {
                SceneManager.LoadScene(_nextSceneBuildIndex);
            }
        }
    }

    private void OnDestroy() {

        if (_canvasGo != null) {
            Destroy(_canvasGo);
            _canvasGo = null;
        }

    }
}
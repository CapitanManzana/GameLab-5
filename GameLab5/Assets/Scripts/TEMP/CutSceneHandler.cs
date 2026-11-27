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
[RequireComponent(typeof(VideoPlayer))]
public class CutSceneHandler : MonoBehaviour
{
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

    [Tooltip("Name of the classroom gameplay scene (default: Temp Classroom).")]
    [SerializeField] private string _classroomSceneName = "Temp Classroom";
    [SerializeField] private int _classroomBuildIndex = 4;

    [Tooltip("Name of the courtyard gameplay scene (default: Temp Classroom).")]
    [SerializeField] private string _courtyardSceneName = "Temp Classroom";
    [SerializeField] private int _courtyardBuildIndex = 4;

    [Header("Cutscene Settings")]
    [Tooltip("File name inside StreamingAssets used when no native VideoClip is assigned (or on WebGL).")]
    [SerializeField] private string _streamingAssetsFileName = "Cutscene.mp4";

    [Tooltip("If true, starts preparing and playing the cutscene automatically in Start().")]
    [SerializeField] private bool _playOnStart = true;

    [Tooltip("Maximum fallback duration in seconds in case video completion fails to fire.")]
    [SerializeField] private float _fallbackDuration = 20f;

    [Tooltip("Allow the player to skip the cutscene with keyboard or mouse click.")]
    [SerializeField] private bool _allowSkip = false;

    private VideoPlayer _videoPlayer;
    private RenderTexture _renderTexture;
    private GameObject _canvasGo;
    private RawImage _rawImage;
    private AspectRatioFitter _fitter;
    private bool _hasStarted = false;
    private bool _isEnded = false;
    private Coroutine _fallbackCoroutine;
    private float _timeSinceStart = 0f;
    private const float SkipGracePeriod = 0.5f;

    private void Awake()
    {
        _videoPlayer = GetComponent<VideoPlayer>();
        _videoPlayer.playOnAwake = false;

        // Create a dedicated RenderTexture for rock-solid URP presentation across WebGL and Standalone
        _renderTexture = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32)
        {
            name = "CutsceneRenderTexture",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        _renderTexture.Create();

        // Direct VideoPlayer output to the RenderTexture
        _videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        _videoPlayer.targetTexture = _renderTexture;

        // Build fullscreen UI overlay to guarantee the video is always visible on top of any 3D geometry
        CreateFullscreenUI();

        // Also assign the RenderTexture to the 3D mesh material as a fallback
        Renderer meshRenderer = GetComponent<Renderer>();
        if (meshRenderer != null)
        {
            meshRenderer.material.mainTexture = _renderTexture;
            if (meshRenderer.material.HasProperty("_BaseMap"))
            {
                meshRenderer.material.SetTexture("_BaseMap", _renderTexture);
            }
        }

        // Configure video source per platform
        ConfigureVideoSource();

        // Subscribe to VideoPlayer events
        _videoPlayer.prepareCompleted += HandleVideoPrepared;
        _videoPlayer.loopPointReached += HandleVideoFinished;
        _videoPlayer.errorReceived += HandleVideoError;
    }

    private string GetStreamingAssetsVideoPath()
    {
        if (string.IsNullOrEmpty(_streamingAssetsFileName))
        {
            return string.Empty;
        }
        return Path.Combine(Application.streamingAssetsPath, _streamingAssetsFileName);
    }

    private void ConfigureVideoSource()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        // WebGL requires URL-based video streaming from StreamingAssets
        string videoPath = GetStreamingAssetsVideoPath().Replace('\\', '/');
        if (!string.IsNullOrEmpty(videoPath))
        {
            _videoPlayer.source = VideoSource.Url;
            _videoPlayer.url = videoPath;
        }
#else
        // Standalone PC and Editor: prefer assigned native VideoClip; fallback to StreamingAssets if null
        if (_videoPlayer.clip != null)
        {
            _videoPlayer.source = VideoSource.VideoClip;
        }
        else
        {
            string fullPath = GetStreamingAssetsVideoPath();
            if (!string.IsNullOrEmpty(fullPath) && File.Exists(fullPath))
            {
                _videoPlayer.source = VideoSource.Url;
                _videoPlayer.url = fullPath;
            }
        }
#endif
    }

    /// <summary>
    /// Returns true if a VideoClip is assigned or the configured StreamingAssets video file is available.
    /// </summary>
    public bool HasVideoSource()
    {
        if (_videoPlayer == null)
        {
            _videoPlayer = GetComponent<VideoPlayer>();
        }

        if (_videoPlayer == null)
        {
            return false;
        }

        if (_videoPlayer.clip != null)
        {
            return true;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        return !string.IsNullOrEmpty(_streamingAssetsFileName);
#else
        string fullPath = GetStreamingAssetsVideoPath();
        return !string.IsNullOrEmpty(fullPath) && File.Exists(fullPath);
#endif
    }

    private void CreateFullscreenUI()
    {
        _canvasGo = new GameObject("CutsceneCanvas");
        _canvasGo.transform.SetParent(null);

        Canvas canvas = _canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999; // Display on top of all 3D geometry and other canvases

        CanvasScaler scaler = _canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // Background black panel to ensure clean pillarbox/letterbox borders
        GameObject bgGo = new GameObject("CutsceneBackground", typeof(RectTransform), typeof(Image));
        bgGo.transform.SetParent(_canvasGo.transform, false);
        RectTransform bgRect = bgGo.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;
        Image bgImg = bgGo.GetComponent<Image>();
        bgImg.color = Color.black;
        bgImg.raycastTarget = false;

        // RawImage for the video display with 16:9 aspect ratio fitting
        GameObject rawImageGo = new GameObject("CutsceneDisplay", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
        rawImageGo.transform.SetParent(_canvasGo.transform, false);

        RectTransform rect = rawImageGo.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;

        _rawImage = rawImageGo.GetComponent<RawImage>();
        _rawImage.texture = _renderTexture;
        _rawImage.color = Color.white;
        _rawImage.raycastTarget = false;

        _fitter = rawImageGo.GetComponent<AspectRatioFitter>();
        _fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        _fitter.aspectRatio = 16f / 9f;

        _canvasGo.SetActive(_playOnStart);
    }

    private void Start()
    {
        if (_playOnStart)
        {
            StartCutscene();
        }
    }

    /// <summary>
    /// Activates the cutscene UI overlay and starts preparing/playing the video cutscene.
    /// </summary>
    public void StartCutscene()
    {
        if (_hasStarted || _isEnded) return;
        _hasStarted = true;
        _timeSinceStart = 0f;

        if (_canvasGo != null)
        {
            _canvasGo.SetActive(true);
        }

        ConfigureVideoSource();

        // Configure audio
        if (_videoPlayer.audioTrackCount > 0)
        {
            _videoPlayer.SetDirectAudioVolume(0, 1f);
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        // On WebGL, mute direct audio initially to comply with browser autoplay policies.
        // It will unmute as soon as the user clicks anywhere on the screen.
        _videoPlayer.SetDirectAudioMute(0, true);
#else
        // On Standalone and Editor, ensure direct audio is unmuted from the start
        _videoPlayer.SetDirectAudioMute(0, false);
#endif

        _videoPlayer.Prepare();
        _fallbackCoroutine = StartCoroutine(FallbackTimerRoutine(_fallbackDuration));
    }

    private void Update()
    {
        if (!_hasStarted || _isEnded) return;

        _timeSinceStart += Time.unscaledDeltaTime;

        if (!_allowSkip) return;

        bool skipRequested = false;

#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || 
                kb.numpadEnterKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)
            {
                skipRequested = true;
            }
        }

        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (_videoPlayer.GetDirectAudioMute(0))
            {
                // Unmute audio on first user click in WebGL without skipping immediately
                _videoPlayer.SetDirectAudioMute(0, false);
            }
            else if (_allowSkip && _timeSinceStart > SkipGracePeriod)
            {
                skipRequested = true;
            }
#else
            if (_allowSkip && _timeSinceStart > SkipGracePeriod)
            {
                skipRequested = true;
            }
#endif
        }
#else
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || 
            Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Escape))
        {
            skipRequested = true;
        }

        if (Input.GetMouseButtonDown(0))
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (_videoPlayer.GetDirectAudioMute(0))
            {
                _videoPlayer.SetDirectAudioMute(0, false);
            }
            else if (_allowSkip && _timeSinceStart > SkipGracePeriod)
            {
                skipRequested = true;
            }
#else
            if (_allowSkip && _timeSinceStart > SkipGracePeriod)
            {
                skipRequested = true;
            }
#endif
        }
#endif

        if (_allowSkip && skipRequested)
        {
            EndCutscene();
        }
    }

    private void HandleVideoPrepared(VideoPlayer vp)
    {
        if (_isEnded) return;

        // Update aspect ratio if video dimensions are known
        if (vp.width > 0 && vp.height > 0 && _fitter != null)
        {
            _fitter.aspectRatio = (float)vp.width / (float)vp.height;
        }

        // Adapt fallback duration to the actual video duration with extra safety margin
        if (vp.length > 0)
        {
            float speed = vp.playbackSpeed > 0f ? vp.playbackSpeed : 1f;
            float expectedDuration = (float)(vp.length / speed) + 2f;
            if (_fallbackCoroutine != null)
            {
                StopCoroutine(_fallbackCoroutine);
            }
            _fallbackCoroutine = StartCoroutine(FallbackTimerRoutine(expectedDuration));
        }

        vp.Play();
    }

    private void HandleVideoFinished(VideoPlayer vp)
    {
        EndCutscene();
    }

    private void HandleVideoError(VideoPlayer vp, string message)
    {
        Debug.LogWarning($"[CutSceneHandler] VideoPlayer encountered an error: {message}. Source: {vp.source}");

        // If VideoClip failed, try fallback to StreamingAssets URL before skipping
        if (vp.source == VideoSource.VideoClip)
        {
            string fullPath = GetStreamingAssetsVideoPath();
            if (!string.IsNullOrEmpty(fullPath) && File.Exists(fullPath))
            {
                Debug.LogWarning("[CutSceneHandler] Retrying playback using StreamingAssets file URL fallback...");
                vp.source = VideoSource.Url;
                vp.url = fullPath;
                vp.Prepare();
                return;
            }
        }

        EndCutscene();
    }

    private IEnumerator FallbackTimerRoutine(float duration)
    {
        yield return new WaitForSecondsRealtime(duration);
        if (!_isEnded)
        {
            Debug.LogWarning("[CutSceneHandler] Cutscene reached fallback safety timeout. Activating menu.");
            EndCutscene();
        }
    }

    private void EndCutscene()
    {
        if (_isEnded) return;
        _isEnded = true;

        if (_fallbackCoroutine != null)
        {
            StopCoroutine(_fallbackCoroutine);
            _fallbackCoroutine = null;
        }

        if (_videoPlayer != null && _videoPlayer.isPlaying)
        {
            _videoPlayer.Pause();
        }

        // Always ensure the mouse cursor is unlocked and visible for the main menu UI
        CursorHelper.UnlockCursor();

        if (menu != null)
        {
            menu.SetActive(false);
        }

        StartCoroutine(FadeToBlackAndLoadNextSceneRoutine());
    }

    private void SetupLevelSelectorButtons()
    {
        if (menu == null) return;

        Canvas canvas = menu.GetComponent<Canvas>();
        if (canvas != null && canvas.worldCamera == null)
        {
            canvas.worldCamera = Camera.main;
        }

        CursorHelper.UnlockCursor();

        Button[] buttons = menu.GetComponentsInChildren<Button>(true);
        if (buttons == null || buttons.Length == 0) return;

        Button dormBtn = null;
        foreach (Button b in buttons)
        {
            if (b.onClick.GetPersistentEventCount() > 0)
            {
                // Respect buttons with persistent inspector bindings (e.g. Fader.FadeAndChangeScene)
                continue;
            }

            string bName = b.name.ToLowerInvariant();
            if (bName.Contains("dorm") || dormBtn == null)
            {
                dormBtn = b;
            }
        }

        if (dormBtn != null && dormBtn.onClick.GetPersistentEventCount() == 0)
        {
            dormBtn.onClick.AddListener(LoadDormitory);
        }
    }

    public void LoadDormitory() => TransitionToTargetScene(_dormitorySceneName, _dormitoryBuildIndex);
    public void LoadClassroom() => TransitionToTargetScene(_classroomSceneName, _classroomBuildIndex);
    public void LoadCourtyard() => TransitionToTargetScene(_courtyardSceneName, _courtyardBuildIndex);

    public void TransitionToTargetScene(string sceneName, int fallbackIndex)
    {
        CursorHelper.UnlockCursor();
        Fader fader = Fader.Instance != null ? Fader.Instance : FindAnyObjectByType<Fader>(FindObjectsInactive.Include);
        if (fader != null && !fader.IsChangingScene)
        {
            if (!string.IsNullOrEmpty(sceneName))
            {
                fader.FadeAndChangeScene(sceneName);
            }
            else
            {
                fader.FadeAndChangeScene(fallbackIndex);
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
                SceneManager.LoadScene(fallbackIndex);
            }
        }
    }


    private IEnumerator FadeToBlackAndLoadNextSceneRoutine()
    {
        Fader fader = Fader.Instance != null ? Fader.Instance : FindAnyObjectByType<Fader>(FindObjectsInactive.Include);
        if (fader != null && !fader.IsChangingScene)
        {
            if (!string.IsNullOrEmpty(_nextSceneName))
            {
                fader.FadeAndChangeScene(_nextSceneName);
            }
            else
            {
                fader.FadeAndChangeScene(_nextSceneBuildIndex);
            }
            yield break;
        }

        // Fallback smooth fade to black directly on the cutscene RawImage if no Fader prefab is in the scene
        if (_rawImage != null)
        {
            float duration = 0.8f;
            float elapsed = 0f;
            Color startColor = _rawImage.color;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                _rawImage.color = Color.Lerp(startColor, Color.black, t);
                yield return null;
            }
            _rawImage.color = Color.black;
        }

        if (!string.IsNullOrEmpty(_nextSceneName))
        {
            SceneManager.LoadScene(_nextSceneName);
        }
        else
        {
            SceneManager.LoadScene(_nextSceneBuildIndex);
        }
    }

    private void LoadNextGameplayScene()
    {
        Fader fader = Fader.Instance != null ? Fader.Instance : FindAnyObjectByType<Fader>(FindObjectsInactive.Include);
        if (fader != null && !fader.IsChangingScene)
        {
            if (!string.IsNullOrEmpty(_nextSceneName))
            {
                fader.FadeAndChangeScene(_nextSceneName);
            }
            else
            {
                fader.FadeAndChangeScene(_nextSceneBuildIndex);
            }
        }
        else
        {
            if (!string.IsNullOrEmpty(_nextSceneName))
            {
                SceneManager.LoadScene(_nextSceneName);
            }
            else
            {
                SceneManager.LoadScene(_nextSceneBuildIndex);
            }
        }
    }

    private void OnDestroy()
    {
        if (_videoPlayer != null)
        {
            _videoPlayer.prepareCompleted -= HandleVideoPrepared;
            _videoPlayer.loopPointReached -= HandleVideoFinished;
            _videoPlayer.errorReceived -= HandleVideoError;
        }

        if (_canvasGo != null)
        {
            Destroy(_canvasGo);
            _canvasGo = null;
        }

        if (_renderTexture != null)
        {
            _renderTexture.Release();
            Destroy(_renderTexture);
            _renderTexture = null;
        }
    }
}

using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using DG.Tweening;
using UnityEngine.SceneManagement;

/// <summary>
/// Handles fading in and out of the screen using a UI Image component. 
/// Can fade to black, wait for a specified duration, and then either change scenes or fade back in.
/// Supports persistence across scene loads so transitions are smooth without flickering.
/// </summary>
[RequireComponent(typeof(Image))]
public class Fader : MonoBehaviour
{
    public static Fader Instance { get; private set; }

    [Header("Fade Settings")]
    [Tooltip("The duration of the fade transition (seconds)")]
    [SerializeField] private float _fadeDuration = 1f;

    [Tooltip("The duration of the black screen pause (seconds)")]
    [SerializeField] private float _blackScreenDuration = 1f;

    [Tooltip("If true, the screen will fade in from black on start")]
    [SerializeField] private bool _fadeInOnStart = true;

    [Tooltip("If true, this Fader persists across scene loads to prevent black screen pop-in/pop-out")]
    [SerializeField] private bool _dontDestroyOnLoad = true;

    private bool _isFading = false;
    private bool _isChangingScene = false;
    private Image _fadeImage;

    public bool IsFading => _isFading;
    public bool IsChangingScene => _isChangingScene;
    public float FadeDuration => _fadeDuration;
    public float BlackScreenDuration => _blackScreenDuration;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // Another Fader instance already exists and persists across scenes.
            // Disable this duplicate's Image component and raycast target so it does not block clicks
            // or duplicate the fade overlay, but keep the GameObject alive so existing Inspector UnityEvent button references do not break.
            _fadeImage = GetComponent<Image>();
            if (_fadeImage != null)
            {
                _fadeImage.raycastTarget = false;
                _fadeImage.enabled = false;
            }
            return;
        }

        Instance = this;
        _fadeImage = GetComponent<Image>();

        if (_dontDestroyOnLoad)
        {
            SetupPersistentCanvas();
        }
    }

    private void Start()
    {
        if (Instance != null && Instance != this)
        {
            // If this is a duplicate in a scene without a PlayerController, ensure cursor is unlocked for UI interaction
            if (PlayerController.Instance == null)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            return;
        }

        if (_fadeImage == null)
        {
            _fadeImage = GetComponent<Image>();
        }

        if (_fadeImage == null)
        {
            Debug.LogError("Fader requires an Image component.");
            return;
        }

        // Only run initial fade-in if we're not currently in the middle of a scene transition
        if (!_isFading)
        {
            if (_fadeInOnStart)
            {
                _fadeImage.color = new Color(_fadeImage.color.r, _fadeImage.color.g, _fadeImage.color.b, 1f);
                _fadeImage.raycastTarget = true;
                FadeIn(null, _blackScreenDuration);
            }
            else
            {
                _fadeImage.color = new Color(_fadeImage.color.r, _fadeImage.color.g, _fadeImage.color.b, 0f);
                _fadeImage.raycastTarget = false;
            }
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }

        if (_fadeImage != null)
        {
            _fadeImage.DOKill();
        }
    }

    /// <summary>
    /// Creates a dedicated persistent Canvas for this Fader so it survives scene unloads.
    /// </summary>
    private void SetupPersistentCanvas()
    {
        GameObject canvasGO = new GameObject("Fader_PersistentCanvas");
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 9999; // Topmost, always rendered over all other UI

        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        canvasGO.AddComponent<GraphicRaycaster>();

        transform.SetParent(canvasGO.transform, false);

        RectTransform rect = GetComponent<RectTransform>();
        if (rect != null)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.localPosition = Vector3.zero;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
        }

        DontDestroyOnLoad(canvasGO);
    }

    /// <summary>
    /// Fades out the screen, waits in black (Scene 1), loads the new scene, waits in black (Scene 2), and fades back in.
    /// </summary>
    /// <param name="sceneIndex">The index of the scene to change</param>
    public void FadeAndChangeScene(int sceneIndex)
    {
        if (Instance != null && Instance != this)
        {
            Instance.FadeAndChangeScene(sceneIndex);
            return;
        }

        if (_isChangingScene || sceneIndex >= SceneManager.sceneCountInBuildSettings || sceneIndex < 0) return;

        StopAllCoroutines();
        if (_fadeImage != null) _fadeImage.DOKill();
        StartCoroutine(FadeAndLoadRoutine(sceneIndex, null));
    }

    /// <summary>
    /// Fades out the screen, waits in black (Scene 1), loads the new scene, waits in black (Scene 2), and fades back in.
    /// </summary>
    /// <param name="sceneName">The name of the scene to change</param>
    public void FadeAndChangeScene(string sceneName)
    {
        if (Instance != null && Instance != this)
        {
            Instance.FadeAndChangeScene(sceneName);
            return;
        }

        if (_isChangingScene || string.IsNullOrEmpty(sceneName)) return;

        StopAllCoroutines();
        if (_fadeImage != null) _fadeImage.DOKill();
        StartCoroutine(FadeAndLoadRoutine(-1, sceneName));
    }

    private IEnumerator FadeAndLoadRoutine(int sceneIndex, string sceneName)
    {
        _isFading = true;
        _isChangingScene = true;
        _fadeImage.raycastTarget = true;
        _fadeImage.DOKill();

        // If this is a normal scene transition (not a save slot load), capture the outgoing scene's state into the session
        if (SaveManager.Instance != null && !SaveManager.Instance.HasPendingSlotLoad)
        {
            SaveManager.Instance.CaptureCurrentSceneStateIntoSession();
        }

#if UNITY_EDITOR
        if (UnityEditor.Selection.activeGameObject == gameObject || UnityEditor.Selection.activeObject == _fadeImage)
        {
            UnityEditor.Selection.activeObject = null;
        }
#endif

        // 1. Fade to black in current scene
        bool fadeCompleted = false;
        _fadeImage.DOFade(1f, _fadeDuration).SetUpdate(true).SetLink(gameObject).OnComplete(() => fadeCompleted = true);
        while (!fadeCompleted) yield return null;

        // 2. Black screen pause in current scene (Scene 1)
        if (_blackScreenDuration > 0f)
        {
            yield return new WaitForSecondsRealtime(_blackScreenDuration);
        }

        // 3. Load the new scene asynchronously while keeping the screen completely black
        AsyncOperation asyncLoad = sceneIndex >= 0 
            ? SceneManager.LoadSceneAsync(sceneIndex) 
            : SceneManager.LoadSceneAsync(sceneName);

        while (asyncLoad != null && !asyncLoad.isDone)
        {
            yield return null;
        }

        _isChangingScene = false;

        // Restore cursor state upon loading the new scene so UI buttons can be interacted with.
        // Exploration scenes with a PlayerController will re-lock it automatically in PlayerController.Start().
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // 4. Black screen pause in the new scene (Scene 2)
        if (_blackScreenDuration > 0f)
        {
            yield return new WaitForSecondsRealtime(_blackScreenDuration);
        }

        // 5. Fade from black to transparent in the new scene
        fadeCompleted = false;
        _fadeImage.DOFade(0f, _fadeDuration).SetUpdate(true).SetLink(gameObject).OnComplete(() =>
        {
            fadeCompleted = true;
            _isFading = false;
            if (_fadeImage != null)
            {
                _fadeImage.raycastTarget = false;
            }

            // Ensure cursor remains free for interaction if no PlayerController exists in this scene
            if (PlayerController.Instance == null)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        });

        while (!fadeCompleted) yield return null;
    }

    /// <summary>
    /// Fades out the screen, waits for a specified duration, and then fades back in. Optionally invokes callbacks after fade out and fade in.
    /// </summary>
    /// <param name="onFadeOutComplete">Callback on fade out complete</param>
    /// <param name="onFadeInComplete">Callback on fade in complete</param>
    /// <param name="callbackAfterPause">If you want the callback to execute after the black screen or not</param>
    public void FadeOut(UnityEvent onFadeOutComplete = null, UnityEvent onFadeInComplete = null, bool callbackAfterPause = false)
    {
        if (Instance != null && Instance != this)
        {
            Instance.FadeOut(onFadeOutComplete, onFadeInComplete, callbackAfterPause);
            return;
        }

        if (_isFading) return;
        _isFading = true;
        _fadeImage.raycastTarget = true;
        _fadeImage.DOKill();

        _fadeImage.DOFade(1f, _fadeDuration).SetUpdate(true).SetLink(gameObject).OnComplete(() =>
        {
            if (!callbackAfterPause) onFadeOutComplete?.Invoke();

            DOVirtual.DelayedCall(_blackScreenDuration, () =>
            {
                if (callbackAfterPause) onFadeOutComplete?.Invoke();
                FadeIn(onFadeInComplete, _blackScreenDuration);
            }).SetUpdate(true).SetLink(gameObject);
        });
    }

    /// <summary>
    /// Fades in the screen from black to transparent.
    /// </summary>
    /// <param name="onFadeInComplete">Callback on fade in complete</param>
    /// <param name="delay">Optional delay before starting the fade in</param>
    public void FadeIn(UnityEvent onFadeInComplete = null, float delay = 0f)
    {
        if (Instance != null && Instance != this)
        {
            Instance.FadeIn(onFadeInComplete, delay);
            return;
        }

        _isFading = true;
        _fadeImage.raycastTarget = true;
        _fadeImage.DOKill();

        System.Action performFade = () =>
        {
            if (_fadeImage == null) return;

            _fadeImage.DOFade(0f, _fadeDuration).SetUpdate(true).SetLink(gameObject).OnComplete(() =>
            {
                _isFading = false;
                if (_fadeImage != null)
                {
                    _fadeImage.raycastTarget = false;
                }
                onFadeInComplete?.Invoke();
            });
        };

        if (delay > 0f)
        {
            DOVirtual.DelayedCall(delay, () => performFade()).SetUpdate(true).SetLink(gameObject);
        }
        else
        {
            performFade();
        }
    }
}

using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using DG.Tweening;
using UnityEngine.SceneManagement;

/// <summary>
/// Handles fading in and out of the screen using a UI Image component. 
/// It can fade to black, wait for a specified duration, and then either change scenes or fade back in.
/// </summary>
[RequireComponent(typeof(Image))]
public class Fader : MonoBehaviour
{
    [Tooltip("The duration of the fade")]
    [SerializeField] private float _fadeDuration = 1f;
    [Tooltip("The duration of the black screen after fade out before fading in")]
    [SerializeField] private float _blackScreenDuration = 1f;
    [Tooltip("If true, the screen will fade in on start")]
    [SerializeField] private bool _fadeInOnStart = true;

    private bool _isFading = false;
    private Image _fadeImage;

    public bool IsFading => _isFading;
    public float FadeDuration => _fadeDuration;
    public float BlackScreenDuration => _blackScreenDuration;

    private void Awake()
    {
        _fadeImage = GetComponent<Image>();
    }

    private void Start()
    {
        if (_fadeImage == null)
        {
            _fadeImage = GetComponent<Image>();
        }

        if (_fadeImage == null)
        {
            Debug.LogError("Fader requires an Image component.");
            return;
        }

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
            _isFading = false;
        }
    }

    private void OnDestroy()
    {
        if (_fadeImage != null)
        {
            _fadeImage.DOKill();
        }
    }

    /// <summary>
    /// Fades out the screen, waits for a specified duration, and then changes to the specified scene index.
    /// </summary>
    /// <param name="sceneIndex">The index of the scene to change</param>
    public void FadeAndChangeScene(int sceneIndex)
    {
        if (_isFading || sceneIndex >= SceneManager.sceneCountInBuildSettings || sceneIndex < 0) return;

        _isFading = true;
        _fadeImage.raycastTarget = true;
        _fadeImage.DOKill();

#if UNITY_EDITOR
        // If this GameObject or Image is currently selected in the Unity Editor Inspector,
        // Unity 6 throws MissingReferenceException when the scene unloads while repainting the Inspector.
        if (UnityEditor.Selection.activeGameObject == gameObject || UnityEditor.Selection.activeObject == _fadeImage)
        {
            UnityEditor.Selection.activeObject = null;
        }
#endif

        _fadeImage.DOFade(1f, _fadeDuration).SetLink(gameObject).OnComplete(() =>
        {
            DOVirtual.DelayedCall(_blackScreenDuration, () =>
            {
                SceneManager.LoadScene(sceneIndex);
            }).SetLink(gameObject);
        });
    }

    /// <summary>
    /// Fades out the screen, waits for a specified duration, and then changes to the specified scene by name.
    /// </summary>
    /// <param name="sceneName">The name of the scene to change</param>
    public void FadeAndChangeScene(string sceneName)
    {
        if (_isFading || string.IsNullOrEmpty(sceneName)) return;

        _isFading = true;
        _fadeImage.raycastTarget = true;
        _fadeImage.DOKill();

#if UNITY_EDITOR
        if (UnityEditor.Selection.activeGameObject == gameObject || UnityEditor.Selection.activeObject == _fadeImage)
        {
            UnityEditor.Selection.activeObject = null;
        }
#endif

        _fadeImage.DOFade(1f, _fadeDuration).SetLink(gameObject).OnComplete(() =>
        {
            DOVirtual.DelayedCall(_blackScreenDuration, () =>
            {
                SceneManager.LoadScene(sceneName);
            }).SetLink(gameObject);
        });
    }

    /// <summary>
    /// Fades out the screen, waits for a specified duration, and then fades back in. Optionally invokes callbacks after fade out and fade in.
    /// </summary>
    /// <param name="onFadeOutComplete">Callback on fade out complete</param>
    /// <param name="onFadeInComplete">Callback on fade in complete</param>
    /// <param name="callbackAfterPause">If you want the callback to execute after the black screen or not</param>
    public void FadeOut(UnityEvent onFadeOutComplete = null, UnityEvent onFadeInComplete = null, bool callbackAfterPause = false)
    {
        if (_isFading) return;
        _isFading = true;
        _fadeImage.raycastTarget = true;
        _fadeImage.DOKill();

        _fadeImage.DOFade(1f, _fadeDuration).SetLink(gameObject).OnComplete(() =>
        {
            if (!callbackAfterPause) onFadeOutComplete?.Invoke();

            DOVirtual.DelayedCall(_blackScreenDuration, () =>
            {
                if (callbackAfterPause) onFadeOutComplete?.Invoke();
                FadeIn(onFadeInComplete, 0f);
            }).SetLink(gameObject);
        });
    }

    /// <summary>
    /// Fades in the screen from black to transparent.
    /// </summary>
    /// <param name="onFadeInComplete">Callback on fade in complete</param>
    /// <param name="delay">Optional delay before starting the fade in</param>
    public void FadeIn(UnityEvent onFadeInComplete = null, float delay = 0f)
    {
        _isFading = true;
        _fadeImage.raycastTarget = true;
        _fadeImage.DOKill();

        System.Action performFade = () =>
        {
            if (_fadeImage == null) return;

            _fadeImage.DOFade(0f, _fadeDuration).SetLink(gameObject).OnComplete(() =>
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
            DOVirtual.DelayedCall(delay, () => performFade()).SetLink(gameObject);
        }
        else
        {
            performFade();
        }
    }
}

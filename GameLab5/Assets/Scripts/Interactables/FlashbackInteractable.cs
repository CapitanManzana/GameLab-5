using System.Collections;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Playables;

/// <summary>
/// Interactable desk/table that plays the FlashbackDialogue Timeline once when interacted with,
/// hides/destroys it when finished, and never repeats (persisted via SaveManager).
/// </summary>
[RequireComponent(typeof(Collider))]
public class FlashbackInteractable : MonoBehaviour, IInteractable, ISaveable
{
    [Header("Flashback References")]
    [Tooltip("Prefab containing the FlashbackDialogue Canvas and PlayableDirector.")]
    [SerializeField] private GameObject _flashbackPrefab;

    [Tooltip("Optional existing FlashbackDialogue instance in the scene (used instead of instantiating the prefab if assigned).")]
    [SerializeField] private GameObject _flashbackInstance;

    [Header("Interaction Prompt")]
    [SerializeField] private string _promptMessage = "Interact";
    [SerializeField] private LocalizedString _localizedPrompt = new LocalizedString("UI", "prompt.interact");

    [Header("Save System")]
    [SerializeField] private string _uniqueId = "ClassroomV2_FlashbackDesk";

    private bool _hasPlayed = false;
    private bool _isPlaying = false;
    private bool _spawnedFromPrefab = false;
    private int _originalLayer = 0;
    private PlayableDirector _activeDirector;
    private Coroutine _fallbackCoroutine;

    public string UniqueId
    {
        get
        {
            if (string.IsNullOrEmpty(_uniqueId))
            {
                string sceneName = gameObject.scene.IsValid() ? gameObject.scene.name : "Scene";
                _uniqueId = $"{sceneName}_{gameObject.name}_Flashback";
            }
            return _uniqueId;
        }
    }

    public string PromptMessage => _hasPlayed ? string.Empty : _promptMessage;
    public LocalizedString LocalizedPrompt => _localizedPrompt;
    public bool FreezePlayer => false;

    private void Awake()
    {
        _originalLayer = gameObject.layer;

        if (_flashbackInstance != null && _flashbackInstance.activeSelf)
        {
            _flashbackInstance.SetActive(false);
        }

        if (SaveManager.Instance != null && SaveManager.Instance.IsDialogTriggerRead(UniqueId))
        {
            MarkAsConsumed();
        }
        else
        {
            int interactableLayer = LayerMask.NameToLayer("Interactable");
            if (interactableLayer >= 0)
            {
                gameObject.layer = interactableLayer;
            }
        }
    }

    private void OnDestroy()
    {
        if (_activeDirector != null)
        {
            _activeDirector.stopped -= OnDirectorStopped;
        }
    }

    public void OnInteract(PlayerController player)
    {
        if (_hasPlayed || _isPlaying) return;

        _hasPlayed = true;
        _isPlaying = true;

        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.RegisterDialogTriggerRead(UniqueId);
        }

        MarkAsConsumed();
        PlayFlashback();
    }

    private void PlayFlashback()
    {
        GameObject target = _flashbackInstance;
        if (target == null && _flashbackPrefab != null)
        {
            target = Instantiate(_flashbackPrefab);
            _flashbackInstance = target;
            _spawnedFromPrefab = true;
        }

        if (target == null)
        {
            Debug.LogWarning($"[FlashbackInteractable] No FlashbackDialogue prefab or instance assigned on '{gameObject.name}'.");
            _isPlaying = false;
            return;
        }

        target.SetActive(true);

        Canvas canvas = target.GetComponentInChildren<Canvas>(true);
        if (canvas != null && canvas.sortingOrder < 500)
        {
            canvas.sortingOrder = 500;
        }

        _activeDirector = target.GetComponentInChildren<PlayableDirector>(true);
        if (_activeDirector != null)
        {
            _activeDirector.extrapolationMode = DirectorWrapMode.None;
            _activeDirector.time = 0d;
            _activeDirector.stopped -= OnDirectorStopped;
            _activeDirector.stopped += OnDirectorStopped;
            _activeDirector.Play();

            double duration = _activeDirector.duration > 0.1d ? _activeDirector.duration : 4.0d;
            if (_fallbackCoroutine != null) StopCoroutine(_fallbackCoroutine);
            _fallbackCoroutine = StartCoroutine(FallbackFinishRoutine((float)duration + 0.5f));
        }
        else
        {
            if (_fallbackCoroutine != null) StopCoroutine(_fallbackCoroutine);
            _fallbackCoroutine = StartCoroutine(FallbackFinishRoutine(3.0f));
        }
    }

    private IEnumerator FallbackFinishRoutine(float waitSeconds)
    {
        yield return new WaitForSecondsRealtime(waitSeconds);
        if (_isPlaying)
        {
            FinishFlashback();
        }
    }

    private void OnDirectorStopped(PlayableDirector director)
    {
        if (_isPlaying)
        {
            FinishFlashback();
        }
    }

    private void FinishFlashback()
    {
        _isPlaying = false;

        if (_fallbackCoroutine != null)
        {
            StopCoroutine(_fallbackCoroutine);
            _fallbackCoroutine = null;
        }

        if (_activeDirector != null)
        {
            _activeDirector.stopped -= OnDirectorStopped;
            _activeDirector.Stop();
            _activeDirector = null;
        }

        if (_flashbackInstance != null)
        {
            if (_spawnedFromPrefab)
            {
                Destroy(_flashbackInstance);
                _flashbackInstance = null;
                _spawnedFromPrefab = false;
            }
            else
            {
                _flashbackInstance.SetActive(false);
            }
        }
    }

    private void MarkAsConsumed()
    {
        _hasPlayed = true;
        int interactableLayer = LayerMask.NameToLayer("Interactable");
        if (gameObject.layer == interactableLayer)
        {
            gameObject.layer = _originalLayer == interactableLayer ? 0 : _originalLayer;
        }
    }

    public void SaveData(GameSaveData data)
    {
        if (data == null || !_hasPlayed) return;
        if (!data.readDialogTriggerIds.Contains(UniqueId))
        {
            data.readDialogTriggerIds.Add(UniqueId);
        }
    }

    public void LoadData(GameSaveData data)
    {
        if (data == null) return;
        if (data.readDialogTriggerIds != null && data.readDialogTriggerIds.Contains(UniqueId))
        {
            MarkAsConsumed();
        }
    }
}

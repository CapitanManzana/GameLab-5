using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class Note : MonoBehaviour, IInteractable
{
    [Tooltip("Prompt message displayed when focusing on this interactable note.")]
    [SerializeField] private string _promptMessage = "Examine Note";

    public string PromptMessage => _promptMessage;

    [Tooltip("The narrative text content written on the note.")]
    [TextArea(3, 10)]
    [SerializeField] private string _noteText;

    [Tooltip("The TextMeshPro component used to render the note text.")]
    [SerializeField] private TMP_Text _tmpText;

    public UnityEvent OnInteractionStartedEvent;
    public UnityEvent OnInteractionExitEvent;

    [Tooltip("Duration in seconds for the examination transition.")]
    [SerializeField] private float _transitionDuration = 0.8f;

    private Vector3 _initialPos;
    private Quaternion _initialRot;
    private Transform _originalParent;
    private Collider _collider;
    private Sequence _currentSequence;
    private InteractableRotator _rotator;
    private bool _isInspecting = false;

    private void Awake()
    {
        _initialPos = transform.position;
        _initialRot = transform.rotation;
        _originalParent = transform.parent;
        _collider = GetComponent<Collider>();

        _rotator = GetComponent<InteractableRotator>();
        if (_rotator == null)
        {
            _rotator = gameObject.AddComponent<InteractableRotator>();
        }
    }

    private void Start()
    {
        UpdateNoteText();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        UpdateNoteText();
    }
#endif

    /// <summary>
    /// Synchronizes the serialized note text to the TextMeshPro component.
    /// </summary>
    public void UpdateNoteText()
    {
        if (_tmpText != null)
        {
            _tmpText.text = _noteText;
        }
    }

    public void OnInteract(PlayerController player)
    {
        if (_isInspecting) return;
        _isInspecting = true;

        Transform viewTransform = player.GetViewTransform();
        if (viewTransform == null) return;

        // Kill any existing tween before starting a new one
        _currentSequence?.Kill();

        // Ensure collider is active so mouse raycasts can detect hover and drag
        if (_collider != null)
        {
            _collider.enabled = true;
        }

        InputManager.Instance.DisablePlayerInput();
        InputManager.Instance.EnableInteractInput();

        // Parent to viewTransform so it follows the camera naturally
        transform.SetParent(viewTransform, true);

        // Calculate target rotation relative to the camera
        Quaternion baseLook = Quaternion.LookRotation(-player.GetCameraForward(), viewTransform.up);
        Quaternion targetWorldRotation = baseLook * Quaternion.Euler(90f, 0f, 0f);
        Quaternion targetLocalRotation = Quaternion.Inverse(viewTransform.rotation) * targetWorldRotation;

        _currentSequence = DOTween.Sequence();
        _currentSequence.Append(transform.DOLocalMove(Vector3.zero, _transitionDuration).SetEase(Ease.OutCubic));
        _currentSequence.Join(transform.DOLocalRotateQuaternion(targetLocalRotation, _transitionDuration).SetEase(Ease.OutCubic));
        _currentSequence.OnComplete(() =>
        {
            if (_isInspecting && _rotator != null)
            {
                _rotator.EnableRotation();
            }
        });

        OnInteractionStartedEvent?.Invoke();
    }

    public void OnExitInteract()
    {
        if (!_isInspecting) return;
        _isInspecting = false;

        if (_rotator != null)
        {
            _rotator.DisableRotation();
        }

        InputManager.Instance.EnablePlayerInput();
        InputManager.Instance.DisableInteractInput();

        _currentSequence?.Kill();

        // Reparent back to original parent so the return animation operates in world / rest space
        transform.SetParent(_originalParent, true);

        _currentSequence = DOTween.Sequence();
        _currentSequence.Append(transform.DOMove(_initialPos, _transitionDuration).SetEase(Ease.OutCubic));
        _currentSequence.Join(transform.DORotateQuaternion(_initialRot, _transitionDuration).SetEase(Ease.OutCubic));
        _currentSequence.OnComplete(() =>
        {
            transform.position = _initialPos;
            transform.rotation = _initialRot;
            if (_collider != null)
            {
                _collider.enabled = true;
            }
        });

        OnInteractionExitEvent?.Invoke();
    }

    private void OnDestroy()
    {
        _currentSequence?.Kill();
    }
}

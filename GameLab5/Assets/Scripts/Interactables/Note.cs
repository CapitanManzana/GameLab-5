using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization;

/*
 * Note.cs
 * An interactable narrative note that the player can inspect closely in front of the camera.
 * Smoothly transitions from the world resting place to the camera view socket and allows mouse rotation.
 */

/// <summary>
/// Represents an interactable world note that transitions smoothly to the player's camera for close inspection.
/// Implements IInteractable for seamless integration with player raycasts, prompt displays, and DialogTrigger.
/// </summary>
public class Note : MonoBehaviour, IInteractable
{
    [Tooltip("Prompt message displayed when focusing on this interactable note.")]
    [SerializeField] private string _promptMessage = "Examine Note";

    [Tooltip("Optional localized string reference for the prompt.")]
    [SerializeField] private LocalizedString _localizedPrompt = new LocalizedString("UI", "prompt.examine_note");

    public string PromptMessage => _promptMessage;
    public LocalizedString LocalizedPrompt => (_localizedPrompt != null && !_localizedPrompt.IsEmpty) ? _localizedPrompt : new LocalizedString("UI", "prompt.examine_note");
    public bool FreezePlayer => true;

    [Tooltip("The narrative text content written on the note.")]
    [TextArea(3, 10)]
    [SerializeField] private string _noteText;

    [Tooltip("The TextMeshPro component used to render the note text.")]
    [SerializeField] private TMP_Text _tmpText;

    [Header("Dialogue Trigger")]
    [Tooltip("Optional DialogTrigger activated when inspecting this note. Auto-detects if attached to the same GameObject.")]
    [SerializeField] private DialogTrigger _dialogTrigger;

    public UnityEvent OnInteractionStartedEvent;
    public UnityEvent OnInteractionExitEvent;

    [Tooltip("Duration in seconds for the examination transition.")]
    [SerializeField] private float _transitionDuration = 0.8f;

    [Tooltip("Target local Euler rotation applied to the note relative to the camera view socket.")]
    [SerializeField] private Vector3 _inspectionRotation = new Vector3(0f, 90f, -90f);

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

        if (_dialogTrigger == null)
        {
            TryGetComponent(out _dialogTrigger);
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

        // Target rotation relative to the camera socket: ensures the note is always perpendicular to view with upright text
        Quaternion targetLocalRotation = Quaternion.Euler(_inspectionRotation);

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

        if (_dialogTrigger == null)
        {
            TryGetComponent(out _dialogTrigger);
        }

        if (_dialogTrigger != null && _dialogTrigger.HasDialogueData)
        {
            _dialogTrigger.StartDialogue(player);
        }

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

using UnityEngine;

/// <summary>
/// Interactable dialogue source in the game world (NPC, narrative object, or trigger zone).
/// Implements IInteractable for seamless integration with PlayerController crosshair and prompts.
/// </summary>
public class DialogueController : MonoBehaviour, IInteractable
{
    [Header("Dialogue Content")]
    [SerializeField] private string _name;
    [SerializeField] private Sprite _sprite;
    [Tooltip("Dialogue lines triggered when interacting with this object.")]
    public string[] DialogueText;

    [Header("Interaction Settings")]
    [Tooltip("Prompt message displayed on the HUD when aiming at this object.")]
    [SerializeField] private string _promptMessage = "Talk";

    [Tooltip("Maximum conversation distance. If the player walks further away, the dialogue automatically ends.")]
    [SerializeField] private float _conversationDistance = 7f;

    [Tooltip("If true, automatically starts dialogue when the player walks into a Trigger collider.")]
    [SerializeField] private bool _triggerOnEnter = false;

    [Tooltip("If true, dialogue can only be triggered once.")]
    [SerializeField] private bool _playOnce = false;

    private bool _hasPlayed = false;
    private bool _isCurrentDialogue = false;
    private Transform _playerTransform;

    #region IInteractable Implementation
    public string PromptMessage => _promptMessage;

    // Talking doesn't freeze the character by default, but cancels if the player walks away
    public bool FreezePlayer => false;

    public void OnInteract(PlayerController player)
    {
        if (player != null)
        {
            _playerTransform = player.transform;
        }

        var dt = player.GetComponent<DialogueTemplate>();

        if (dt)
        {
            dt.SetSpeaker(_name, _sprite);
        }
        else
        {
            Debug.LogWarning("[DialogueController] No DialogueTemplate found on player!", this);
        }

        StartDialogue();
    }

    public void OnExitInteract()
    {
        StopDialogue();
    }
    #endregion

    private void Update()
    {
        // If this dialogue is actively talking and player moves too far away, cancel it
        if (_isCurrentDialogue && _playerTransform != null)
        {
            if (Vector3.Distance(_playerTransform.position, transform.position) > _conversationDistance)
            {
                StopDialogue();
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_triggerOnEnter && other.CompareTag("Player"))
        {
            _playerTransform = other.transform;
            StartDialogue();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (_isCurrentDialogue && other.CompareTag("Player"))
        {
            StopDialogue();
        }
    }

    public void StartDialogue()
    {
        if (_playOnce && _hasPlayed) return;
        if (DialogueText == null || DialogueText.Length == 0) return;

        DialogueTemplate dialogue = GetDialogueSystem();
        if (dialogue != null)
        {
            _hasPlayed = true;
            _isCurrentDialogue = true;
            dialogue.DialogeStart(DialogueText);
        }
        else
        {
            Debug.LogWarning("[DialogueController] No DialogueTemplate found in scene or on player!", this);
        }
    }

    public void StopDialogue()
    {
        if (!_isCurrentDialogue) return;
        _isCurrentDialogue = false;

        DialogueTemplate dialogue = GetDialogueSystem();
        if (dialogue != null)
        {
            dialogue.DialogeLeft();
        }
    }

    private DialogueTemplate GetDialogueSystem()
    {
        // 1. Try centralized singleton
        if (DialogueTemplate.Instance != null)
        {
            return DialogueTemplate.Instance;
        }

        // 2. Try on player
        if (_playerTransform != null)
        {
            DialogueTemplate onPlayer = _playerTransform.GetComponent<DialogueTemplate>();
            if (onPlayer != null) return onPlayer;
        }

        // 3. Fallback search in scene
        return FindAnyObjectByType<DialogueTemplate>();
    }
}

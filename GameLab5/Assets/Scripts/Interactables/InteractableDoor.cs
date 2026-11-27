using UnityEngine;
using UnityEngine.Localization;

/// <summary>
/// Interactable interior door that allows the player to pass through to the other side by pressing the Interact key ('E'),
/// replacing physics-based HingeJoint doors for reliable, predictable navigation.
/// Supports both single destination prompts and contextual bidirectional destination prompts (e.g. "Go to Classroom" vs "Go to Hallway").
/// </summary>
[RequireComponent(typeof(Collider))]
public class InteractableDoor : MonoBehaviour, IInteractable
{
    [Header("Door Settings")]
    [Tooltip("Default prompt displayed when aiming at this door.")]
    [SerializeField] private string _promptMessage = "Go to";

    [Tooltip("Localized string reference for the interaction prompt.")]
    [SerializeField] private LocalizedString _localizedPrompt = new LocalizedString("UI", "prompt.goto");

    [Header("Bidirectional Prompts (Optional)")]
    [Tooltip("If enabled, dynamically displays different destination prompts depending on which side of the door the player is standing on.")]
    [SerializeField] private bool _useBidirectionalPrompts = false;

    [Tooltip("Destination prompt when standing on side A (leads towards side B, e.g. 'Go to Classroom').")]
    [SerializeField] private string _promptMessageSideA = "Go to Classroom";

    [Tooltip("Localized string reference when standing on side A.")]
    [SerializeField] private LocalizedString _localizedPromptSideA;

    [Tooltip("Destination prompt when standing on side B (leads towards side A, e.g. 'Go to Hallway').")]
    [SerializeField] private string _promptMessageSideB = "Go to Hallway";

    [Tooltip("Localized string reference when standing on side B.")]
    [SerializeField] private LocalizedString _localizedPromptSideB;

    [Header("Pass Through Settings")]
    [Tooltip("Distance in meters along the door's normal axis to place the player on the opposite side of the door.")]
    [SerializeField] private float _passThroughOffset = 1f;

    [Tooltip("If true, uses Fader to briefly fade to black while passing through the door.")]
    [SerializeField] private bool _useFadeTransition = false;

    [SerializeField] bool dormitoryDoor;
    public bool canInteract;
    [SerializeField] StitchesPuzzle stitches;
    [SerializeField] BookLetterPuzzle bookPuzzle;
    public bool LetterPuzzleIsCompleted;

    public string PromptMessage
    {
        get
        {
            if (_useBidirectionalPrompts)
            {
                return IsPlayerOnSideA() ? _promptMessageSideA : _promptMessageSideB;
            }
            return _promptMessage;
        }
    }

    public LocalizedString LocalizedPrompt
    {
        get
        {
            if (_useBidirectionalPrompts)
            {
                LocalizedString activePrompt = IsPlayerOnSideA() ? _localizedPromptSideA : _localizedPromptSideB;
                if (activePrompt != null && !activePrompt.IsEmpty) return activePrompt;

                string activeMsg = IsPlayerOnSideA() ? _promptMessageSideA : _promptMessageSideB;
                return ResolveFallbackLocalizedString(activeMsg);
            }

            if (_localizedPrompt != null && !_localizedPrompt.IsEmpty)
            {
                return _localizedPrompt;
            }

            return ResolveFallbackLocalizedString(_promptMessage);
        }
    }
    public void UpdateInteract()
    {
        LetterPuzzleIsCompleted = true;
    }

    public bool FreezePlayer => false;

    private void Awake()
    {
        // Ensure any legacy physics HingeJoint or non-kinematic Rigidbody does not interfere with E-interaction
        if (TryGetComponent<HingeJoint>(out var hinge))
        {
            Destroy(hinge);
        }

        if (TryGetComponent<Rigidbody>(out var rb))
        {
            Destroy(rb);
        }

        int interactableLayer = LayerMask.NameToLayer("Interactable");
        if (interactableLayer >= 0 && gameObject.layer != interactableLayer)
        {
            gameObject.layer = interactableLayer;
        }
        if (stitches == null)
        {
            stitches = FindAnyObjectByType<StitchesPuzzle>(FindObjectsInactive.Include);
        }
        if (bookPuzzle == null)
        {
            bookPuzzle = FindAnyObjectByType<BookLetterPuzzle>(FindObjectsInactive.Include);
        }
    }

    public bool CanInteract()
    {
        if (dormitoryDoor)
        {
            bool cameFromClassroom = !string.IsNullOrEmpty(PlayerController.PreviousSceneName) &&
                PlayerController.PreviousSceneName.IndexOf("Classroom", System.StringComparison.OrdinalIgnoreCase) >= 0;
            bool classroomUnlocked = SaveManager.Instance != null && SaveManager.Instance.IsClassroomUnlocked;
            bool stitchesDone = stitches != null && (stitches.IsSolved || stitches.Kofte_isFinishingMending);
            bool letterDone = LetterPuzzleIsCompleted || (bookPuzzle != null && bookPuzzle.IsCompleted);

            canInteract = cameFromClassroom || classroomUnlocked || (stitchesDone && letterDone);
        }
        else
        {
            canInteract = true;
        }

        return canInteract;
    }

    public void OnInteract(PlayerController player)
    {
        canInteract = CanInteract();
        if (!canInteract) return;
        if (player == null) player = PlayerController.Instance;
        if (player == null) return;

        if (SaveManager.Instance != null && !string.IsNullOrEmpty(_promptMessage) &&
            _promptMessage.IndexOf("Classroom", System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            SaveManager.Instance.UnlockClassroom();
        }

        if (_useFadeTransition && Fader.Instance != null && !Fader.Instance.IsFading)
        {
            player.StopMovement();
            var fadeEvent = new UnityEngine.Events.UnityEvent();
            fadeEvent.AddListener(() => TeleportPlayerAcrossDoor(player));
            Fader.Instance.FadeOut(fadeEvent, null, false);
        }
        else
        {
            TeleportPlayerAcrossDoor(player);
        }
    }

    private void TeleportPlayerAcrossDoor(PlayerController player)
    {
        if (player == null) return;

        Collider col = GetComponent<Collider>();
        Vector3 doorCenter = col != null ? col.bounds.center : transform.position;
        Vector3 doorNormal = GetDoorNormal();

        Vector3 toPlayer = player.transform.position - doorCenter;
        float side = Vector3.Dot(toPlayer, doorNormal);
        Vector3 targetNormal = side >= 0f ? -doorNormal : doorNormal;

        Vector3 targetPos = new Vector3(
            doorCenter.x + targetNormal.x * _passThroughOffset,
            player.transform.position.y,
            doorCenter.z + targetNormal.z * _passThroughOffset
        );

        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        player.transform.position = targetPos;

        if (cc != null) cc.enabled = true;

        player.StopMovement();
    }

    private bool IsPlayerOnSideA()
    {
        PlayerController player = PlayerController.Instance;
        if (player == null) return true;

        Collider col = GetComponent<Collider>();
        Vector3 doorCenter = col != null ? col.bounds.center : transform.position;
        Vector3 doorNormal = GetDoorNormal();

        Vector3 toPlayer = player.transform.position - doorCenter;
        return Vector3.Dot(toPlayer, doorNormal) >= 0f;
    }

    private Vector3 GetDoorNormal()
    {
        Vector3 doorNormal = transform.forward;
        Vector3 scale = transform.lossyScale;
        if (Mathf.Abs(scale.x) < Mathf.Abs(scale.z))
        {
            doorNormal = transform.right;
        }
        doorNormal.y = 0f;
        if (doorNormal.sqrMagnitude < 0.001f)
        {
            doorNormal = Vector3.forward;
        }
        return doorNormal.normalized;
    }

    private static LocalizedString ResolveFallbackLocalizedString(string message)
    {
        if (!string.IsNullOrEmpty(message))
        {
            string lower = message.ToLowerInvariant();
            if (lower.Contains("hallway") || lower.Contains("pasillo") || lower.Contains("gang"))
                return new LocalizedString("UI", "prompt.goto_hallway");
            if (lower.Contains("classroom") || lower.Contains("clase") || lower.Contains("aula") || lower.Contains("klasserom"))
                return new LocalizedString("UI", "prompt.goto_classroom");
            if (lower.Contains("bedroom") || lower.Contains("habitación") || lower.Contains("habitacion") || lower.Contains("soverom"))
                return new LocalizedString("UI", "prompt.goto_bedroom");
            if (lower.Contains("dormitory") || lower.Contains("dormitorio") || lower.Contains("sovesalen"))
                return new LocalizedString("UI", "prompt.goto_dormitory");
            if (lower.Contains("exit") || lower.Contains("salir") || lower.Contains("forlat"))
                return new LocalizedString("UI", "prompt.exit_dormitory");
        }
        return new LocalizedString("UI", "prompt.goto");
    }
}

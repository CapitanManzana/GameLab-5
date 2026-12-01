using UnityEngine;
using UnityEngine.Localization;

/// <summary>
/// Defines how the player camera is oriented after passing through an <see cref="InteractableDoor"/>.
/// </summary>
public enum ExitOrientationMode
{
    KeepCurrentLook,
    Forward,
    Left,
    Right,
    Back,
    CustomRelativeYaw,
    CustomWorldYaw,
    LookAtTarget
}

/// <summary>
/// Configuration for the player's exit facing direction and vertical pitch after passing through a door.
/// </summary>
[System.Serializable]
public struct ExitOrientationConfig
{
    [Tooltip("How the player's facing direction is chosen upon exiting the door.")]
    public ExitOrientationMode mode;

    [Tooltip("Angle in degrees used by CustomRelativeYaw (offset from pass-through direction) or CustomWorldYaw (world Y rotation).")]
    [Range(-180f, 360f)]
    public float yawAngle;

    [Tooltip("Target Transform the player should face when Mode is set to LookAtTarget.")]
    public Transform lookAtTarget;

    [Tooltip("If true, overrides the player's vertical look pitch with Pitch Angle upon exiting.")]
    public bool resetPitch;

    [Tooltip("Target vertical pitch angle in degrees when Reset Pitch is enabled.")]
    [Range(-80f, 80f)]
    public float pitchAngle;

    public static ExitOrientationConfig Default => new ExitOrientationConfig
    {
        mode = ExitOrientationMode.Left,
        yawAngle = -90f,
        lookAtTarget = null,
        resetPitch = true,
        pitchAngle = 0f
    };
}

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

    private const float MinSafePassThroughOffset = 1.0f;
    private const float AutoLinkMaxHorizontalDistance = 0.85f;

    [Header("Pass Through Settings")]
    [Tooltip("Optional opposite-side door. When assigned (or auto-paired at runtime), passing through this door exits past the linked door instead of just crossing this single door collider.")]
    [SerializeField] private InteractableDoor _linkedDoor;

    [Tooltip("Distance in meters along the exit direction to place the player past the door.")]
    [SerializeField] private float _passThroughOffset = 1f;

    [Tooltip("If true, uses Fader to briefly fade to black while passing through the door.")]
    [SerializeField] private bool _useFadeTransition = true;

    [Tooltip("Flips the default exit direction shown by the Scene View gizmo when no Linked Door is assigned.")]
    [SerializeField] private bool _flipExitDirection = false;

    [Header("Exit Orientation Settings")]
    [Tooltip("Exit orientation applied after passing through this door (used for Side B exit in 1-door setups or the exit in 2-door setups).")]
    [SerializeField] private ExitOrientationConfig _exitOrientation = ExitOrientationConfig.Default;

    [Tooltip("For 1-door setups (a single door shared by both sides): if enabled, uses Orientation To Side A when crossing from Side B back to Side A.")]
    [SerializeField] private bool _useSeparateSideOrientations = false;

    [Tooltip("For 1-door setups: orientation applied when starting on Side B and exiting to Side A.")]
    [SerializeField] private ExitOrientationConfig _orientationToSideA = new ExitOrientationConfig
    {
        mode = ExitOrientationMode.Forward,
        yawAngle = 0f,
        lookAtTarget = null,
        resetPitch = true,
        pitchAngle = 0f
    };

    private InteractableDoor _autoLinkedDoor;
    private bool _hasSearchedAutoLink = false;

    [SerializeField] bool dormitoryDoor;
    public bool canInteract;
    [SerializeField] StitchesPuzzle stitches;
    [SerializeField] BookLetterPuzzle bookPuzzle;
    public bool LetterPuzzleIsCompleted;

    [Header("Bidirectional Prompts (Legacy Single-Door)")]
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

    private bool IsLockedBedroomDoor()
    {
        if (!dormitoryDoor) return false;

        bool cameFromClassroom = !string.IsNullOrEmpty(PlayerController.PreviousSceneName) &&
            PlayerController.PreviousSceneName.IndexOf("Classroom", System.StringComparison.OrdinalIgnoreCase) >= 0;
        bool classroomUnlocked = SaveManager.Instance != null && SaveManager.Instance.IsClassroomUnlocked;
        bool stitchesDone = stitches != null && (stitches.IsSolved || stitches.Kofte_isFinishingMending);
        bool letterDone = LetterPuzzleIsCompleted || (bookPuzzle != null && bookPuzzle.IsCompleted);

        return !(cameFromClassroom || classroomUnlocked || (stitchesDone && letterDone));
    }

    public string PromptMessage
    {
        get
        {
            if (IsLockedBedroomDoor())
            {
                return "Interact";
            }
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
            if (IsLockedBedroomDoor())
            {
                return new LocalizedString("UI", "prompt.interact");
            }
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

        _useFadeTransition = true;
        if (_passThroughOffset < MinSafePassThroughOffset)
        {
            _passThroughOffset = MinSafePassThroughOffset;
        }

        string sceneName = gameObject.scene.IsValid() ? gameObject.scene.name : string.Empty;
        if (!dormitoryDoor && sceneName.IndexOf("Classroom", System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            if (_exitOrientation.mode == ExitOrientationMode.Right && Mathf.Approximately(_exitOrientation.yawAngle, 90f) && _exitOrientation.lookAtTarget == null)
            {
                _exitOrientation.mode = ExitOrientationMode.Left;
                _exitOrientation.yawAngle = -90f;
            }
        }
        else if (dormitoryDoor && _exitOrientation.mode == ExitOrientationMode.Left && Mathf.Approximately(_exitOrientation.yawAngle, -90f) && _exitOrientation.lookAtTarget == null)
        {
            _exitOrientation.mode = ExitOrientationMode.Right;
            _exitOrientation.yawAngle = 90f;
        }

        InteractableDoor linked = ResolveLinkedDoor();
        if (linked == null && TryGetComponent<BoxCollider>(out var box) && box.size.z < 0.5f)
        {
            box.size = new Vector3(box.size.x, box.size.y, 0.5f);
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (_passThroughOffset < MinSafePassThroughOffset)
        {
            _passThroughOffset = MinSafePassThroughOffset;
        }
    }
#endif

    public bool CanInteract()
    {
        if (dormitoryDoor)
        {
            canInteract = !IsLockedBedroomDoor();
            // Keep locked bedroom door interactable so pressing E triggers Sahka's progression dialogue
            return true;
        }
        else
        {
            canInteract = true;
        }

        return canInteract;
    }

    public void OnInteract(PlayerController player)
    {
        if (player == null) player = PlayerController.Instance;

        if (IsLockedBedroomDoor())
        {
            PlayLockedDoorDialogue(player);
            return;
        }

        canInteract = CanInteract();
        if (!canInteract) return;
        if (player == null) return;

        if (SaveManager.Instance != null && !string.IsNullOrEmpty(_promptMessage) &&
            _promptMessage.IndexOf("Classroom", System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            SaveManager.Instance.UnlockClassroom();
        }

        Fader fader = ResolveFader();
        if (_useFadeTransition && fader != null && !fader.IsFading)
        {
            player.StopMovement();
            var fadeEvent = new UnityEngine.Events.UnityEvent();
            fadeEvent.AddListener(() => TeleportPlayerAcrossDoor(player));
            fader.FadeOut(fadeEvent, null, false);
        }
        else
        {
            TeleportPlayerAcrossDoor(player);
        }
    }

    private void PlayLockedDoorDialogue(PlayerController player)
    {
        bool stitchesDone = stitches != null && (stitches.IsSolved || stitches.Kofte_isFinishingMending);
        bool letterDone = LetterPuzzleIsCompleted || (bookPuzzle != null && bookPuzzle.IsCompleted);

        string dialogId = "bedroom.door1";
        if (letterDone && !stitchesDone)
        {
            dialogId = "bedroom.door.need_gapta";
        }
        else if (stitchesDone && !letterDone)
        {
            dialogId = "bedroom.door.need_letter";
        }

        DialogLoader loader = DialogLoader.GetLoader();
        if (loader != null && !loader.TryGetDialogData(dialogId, out _))
        {
            dialogId = "bedroom.door1";
        }

        DialogTrigger doorDialogTrigger = GetComponent<DialogTrigger>();
        if (doorDialogTrigger == null)
        {
            doorDialogTrigger = gameObject.AddComponent<DialogTrigger>();
            doorDialogTrigger.TriggerMode = DialogTriggerMode.Object;
        }
        else
        {
            doorDialogTrigger.TriggerMode = DialogTriggerMode.Object;
        }

        doorDialogTrigger.StartDialogueById(dialogId, player);
    }

    private static Fader ResolveFader()
    {
        if (Fader.Instance != null) return Fader.Instance;
        if (UIManager.Instance != null && UIManager.Instance.Fader != null) return UIManager.Instance.Fader;
        return FindAnyObjectByType<Fader>(FindObjectsInactive.Include);
    }

    /// <summary>
    /// Returns the paired opposite-side door if assigned, or automatically discovers a matching opposite-side
    /// door within the same doorway for 2-door setups. Returns null for 1-door setups.
    /// </summary>
    public InteractableDoor ResolveLinkedDoor()
    {
        if (_linkedDoor != null && _linkedDoor != this)
        {
            return _linkedDoor;
        }

        if (Application.isPlaying && _hasSearchedAutoLink)
        {
            return _autoLinkedDoor;
        }

        InteractableDoor[] allDoors = FindObjectsByType<InteractableDoor>(FindObjectsInactive.Include);
        Vector3 thisCenter = GetDoorCenter();
        InteractableDoor bestMatch = null;
        float bestSqrDist = float.MaxValue;
        float maxSqrHoriz = AutoLinkMaxHorizontalDistance * AutoLinkMaxHorizontalDistance;

        for (int i = 0; i < allDoors.Length; i++)
        {
            InteractableDoor other = allDoors[i];
            if (other == null || other == this || other.gameObject.scene != gameObject.scene)
            {
                continue;
            }

            Vector3 otherCenter = other.GetDoorCenter();
            if (Mathf.Abs(thisCenter.y - otherCenter.y) > 1.0f)
            {
                continue;
            }

            float dx = thisCenter.x - otherCenter.x;
            float dz = thisCenter.z - otherCenter.z;
            float sqrHoriz = dx * dx + dz * dz;
            if (sqrHoriz <= maxSqrHoriz && sqrHoriz < bestSqrDist)
            {
                bestSqrDist = sqrHoriz;
                bestMatch = other;
            }
        }

        if (Application.isPlaying)
        {
            _autoLinkedDoor = bestMatch;
            _hasSearchedAutoLink = true;
        }

        return bestMatch;
    }

    private void TeleportPlayerAcrossDoor(PlayerController player)
    {
        if (player == null) return;

        float effectiveOffset = Mathf.Max(_passThroughOffset, MinSafePassThroughOffset);
        InteractableDoor linked = ResolveLinkedDoor();

        Vector3 targetNormal;
        Vector3 targetPos;
        ExitOrientationConfig activeConfig;

        if (linked != null)
        {
            ComputeLinkedExit(linked, effectiveOffset, out Vector3 linkedPos, out targetNormal);
            targetPos = new Vector3(linkedPos.x, player.transform.position.y, linkedPos.z);
            activeConfig = _exitOrientation;
        }
        else
        {
            Vector3 doorCenter = GetDoorCenter();
            Vector3 doorNormal = GetDoorNormal();

            Vector3 toPlayer = player.transform.position - doorCenter;
            bool goingToSideB = Vector3.Dot(toPlayer, doorNormal) >= 0f;
            targetNormal = goingToSideB ? -doorNormal : doorNormal;

            targetPos = new Vector3(
                doorCenter.x + targetNormal.x * effectiveOffset,
                player.transform.position.y,
                doorCenter.z + targetNormal.z * effectiveOffset
            );
            activeConfig = (_useSeparateSideOrientations && !goingToSideB) ? _orientationToSideA : _exitOrientation;
        }

        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        player.transform.position = targetPos;
        if (player.TryGetComponent(out Rigidbody rootRb))
        {
            rootRb.position = targetPos;
            if (!rootRb.isKinematic)
            {
                rootRb.linearVelocity = Vector3.zero;
                rootRb.angularVelocity = Vector3.zero;
            }
        }

        foreach (Rigidbody childRb in player.GetComponentsInChildren<Rigidbody>())
        {
            if (childRb.transform != player.transform)
            {
                childRb.transform.localPosition = Vector3.zero;
                if (!childRb.isKinematic)
                {
                    childRb.linearVelocity = Vector3.zero;
                }
            }
        }

        ApplyExitOrientation(player, targetNormal, activeConfig);

        Physics.SyncTransforms();

        if (cc != null) cc.enabled = true;

        player.StopMovement();
    }

    private Vector3 GetDoorCenter()
    {
        Collider col = GetComponent<Collider>();
        return col != null ? col.bounds.center : transform.position;
    }

    private Vector3 GetExitNormal()
    {
        Vector3 doorNormal = GetDoorNormal();
        return _flipExitDirection ? -doorNormal : doorNormal;
    }

    private void ComputeLinkedExit(InteractableDoor linkedDoor, float offset, out Vector3 exitPos, out Vector3 exitNormal)
    {
        Vector3 linkedCenter = linkedDoor.GetDoorCenter();
        Vector3 delta = linkedCenter - GetDoorCenter();
        delta.y = 0f;
        exitNormal = delta.sqrMagnitude > 0.0001f ? delta.normalized : linkedDoor.GetExitNormal();
        exitPos = linkedCenter + exitNormal * offset;
    }

    private void ApplyExitOrientation(PlayerController player, Vector3 targetNormal, ExitOrientationConfig config)
    {
        if (config.mode == ExitOrientationMode.KeepCurrentLook)
        {
            return;
        }

        if (config.mode == ExitOrientationMode.LookAtTarget &&
            config.lookAtTarget != null &&
            player.TryCalculateLookAnglesToPoint(config.lookAtTarget.position, out float lookYaw, out float lookPitch))
        {
            float finalPitch = config.resetPitch ? config.pitchAngle : lookPitch;
            player.SetLookAngles(lookYaw, finalPitch);
            return;
        }

        float targetYaw = ResolveYaw(targetNormal, config);
        float targetPitch = config.resetPitch ? config.pitchAngle : player.CameraPitch;
        player.SetLookAngles(targetYaw, targetPitch);
    }

    private static float ResolveYaw(Vector3 targetNormal, ExitOrientationConfig config)
    {
        Vector3 flatNormal = new Vector3(targetNormal.x, 0f, targetNormal.z);
        float baseYaw = flatNormal.sqrMagnitude > 0.0001f
            ? Quaternion.LookRotation(flatNormal.normalized, Vector3.up).eulerAngles.y
            : 0f;

        switch (config.mode)
        {
            case ExitOrientationMode.Forward:
                return baseYaw;
            case ExitOrientationMode.Left:
                return baseYaw - 90f;
            case ExitOrientationMode.Right:
                return baseYaw + 90f;
            case ExitOrientationMode.Back:
                return baseYaw + 180f;
            case ExitOrientationMode.CustomRelativeYaw:
                return baseYaw + config.yawAngle;
            case ExitOrientationMode.CustomWorldYaw:
                return config.yawAngle;
            default:
                return baseYaw;
        }
    }

    private void OnDrawGizmosSelected()
    {
        float effectiveOffset = Mathf.Max(_passThroughOffset, MinSafePassThroughOffset);
        InteractableDoor linked = ResolveLinkedDoor();

        if (linked != null)
        {
            ComputeLinkedExit(linked, effectiveOffset, out Vector3 exitPos, out Vector3 exitNormal);
            Gizmos.color = new Color(0.1f, 0.85f, 1f, 0.5f);
            Gizmos.DrawLine(GetDoorCenter(), linked.GetDoorCenter());
            DrawExitGizmo(exitPos, exitNormal, _exitOrientation, new Color(0.1f, 0.85f, 1f, 0.95f), "Exit");
            return;
        }

        if (_useBidirectionalPrompts || _useSeparateSideOrientations)
        {
            Vector3 doorCenter = GetDoorCenter();
            Vector3 doorNormal = GetDoorNormal();

            Vector3 exitToSideB = doorCenter - doorNormal * effectiveOffset;
            DrawExitGizmo(exitToSideB, -doorNormal, _exitOrientation, new Color(1f, 0.65f, 0.1f, 0.95f), "Exit Side B");

            Vector3 exitToSideA = doorCenter + doorNormal * effectiveOffset;
            ExitOrientationConfig sideAConfig = _useSeparateSideOrientations ? _orientationToSideA : _exitOrientation;
            DrawExitGizmo(exitToSideA, doorNormal, sideAConfig, new Color(0.1f, 0.85f, 1f, 0.95f), "Exit Side A");
        }
        else
        {
            Vector3 exitNormal = GetExitNormal();
            Vector3 exitPos = GetDoorCenter() + exitNormal * effectiveOffset;
            DrawExitGizmo(exitPos, exitNormal, _exitOrientation, new Color(0.1f, 0.85f, 1f, 0.95f), "Exit");
        }
    }

    private static void DrawExitGizmo(Vector3 exitPos, Vector3 targetNormal, ExitOrientationConfig config, Color color, string label)
    {
        if (config.mode == ExitOrientationMode.KeepCurrentLook)
        {
            Gizmos.color = new Color(0.6f, 0.6f, 0.6f, 0.7f);
            Gizmos.DrawSphere(exitPos, 0.1f);
            Gizmos.DrawLine(exitPos, exitPos + targetNormal * 0.5f);
        }
        else
        {
            Vector3 lookDir;
            if (config.mode == ExitOrientationMode.LookAtTarget && config.lookAtTarget != null)
            {
                Vector3 toTarget = config.lookAtTarget.position - exitPos;
                toTarget.y = 0f;
                lookDir = toTarget.sqrMagnitude > 0.0001f
                    ? toTarget.normalized
                    : Quaternion.Euler(0f, ResolveYaw(targetNormal, config), 0f) * Vector3.forward;
            }
            else
            {
                lookDir = Quaternion.Euler(0f, ResolveYaw(targetNormal, config), 0f) * Vector3.forward;
            }

            Gizmos.color = color;
            Gizmos.DrawSphere(exitPos, 0.12f);

            Vector3 tip = exitPos + lookDir * 0.85f;
            Gizmos.DrawLine(exitPos, tip);
            Gizmos.DrawLine(tip, tip + Quaternion.AngleAxis(150f, Vector3.up) * lookDir * 0.25f);
            Gizmos.DrawLine(tip, tip + Quaternion.AngleAxis(-150f, Vector3.up) * lookDir * 0.25f);
        }

#if UNITY_EDITOR
        UnityEditor.Handles.Label(exitPos + Vector3.up * 0.2f, label);
#endif
    }

    private bool IsPlayerOnSideA()
    {
        PlayerController player = PlayerController.Instance;
        if (player == null) return true;

        Vector3 doorCenter = GetDoorCenter();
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

using UnityEngine;
using UnityEngine.Localization;

/// <summary>
/// Interactable interior door that allows the player to pass through to the other side by pressing the Interact key ('E'),
/// replacing physics-based HingeJoint doors for reliable, predictable navigation.
/// </summary>
[RequireComponent(typeof(Collider))]
public class InteractableDoor : MonoBehaviour, IInteractable
{
    [Header("Door Settings")]
    [Tooltip("Prompt displayed when aiming at this door.")]
    [SerializeField] private string _promptMessage = "Go to";

    [Tooltip("Localized string reference for the interaction prompt.")]
    [SerializeField] private LocalizedString _localizedPrompt = new LocalizedString("UI", "prompt.goto");

    [Tooltip("Distance in meters along the door's normal axis to place the player on the opposite side of the door.")]
    [SerializeField] private float _passThroughOffset = 1.35f;

    [Tooltip("If true, uses Fader to briefly fade to black while passing through the door.")]
    [SerializeField] private bool _useFadeTransition = false;

    public string PromptMessage => _promptMessage;

    public LocalizedString LocalizedPrompt =>
        (_localizedPrompt != null && !_localizedPrompt.IsEmpty)
            ? _localizedPrompt
            : new LocalizedString("UI", "prompt.goto");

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
    }

    public void OnInteract(PlayerController player)
    {
        if (player == null) player = PlayerController.Instance;
        if (player == null) return;

        if (_useFadeTransition && Fader.Instance != null && !Fader.Instance.IsFading)
        {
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

        // Determine the thin axis (normal) of the door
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
        doorNormal.Normalize();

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
}

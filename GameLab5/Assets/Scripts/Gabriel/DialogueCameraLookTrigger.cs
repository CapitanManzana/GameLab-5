using System.Collections;
using UnityEngine;

/// <summary>
/// Trigger volume that initiates an assigned <see cref="DialogTrigger"/> conversation when the player enters
/// and smoothly rotates the player's camera towards a point of interest (<see cref="_lookAtTarget"/> or <see cref="_targetPosition"/>),
/// interpolating horizontal yaw on <see cref="PlayerController.transform"/> and vertical clamped pitch on <see cref="PlayerController.CameraHolder"/>.
/// </summary>
[RequireComponent(typeof(Collider))]
public class DialogueCameraLookTrigger : MonoBehaviour, ISaveable
{
    [Header("Save System")]
    [Tooltip("Unique ID for tracking whether this camera-look dialogue trigger has already played across saves.")]
    [SerializeField] private string _uniqueId;

    [Header("Dialogue Reference")]
    [Tooltip("Reference to the associated DialogTrigger. Auto-detects on the same GameObject if left unassigned.")]
    [SerializeField] private DialogTrigger _dialogTrigger;

    [Header("Look Target Configuration")]
    [Tooltip("Transform of the point of interest the player camera will smoothly rotate to look at.")]
    [SerializeField] private Transform _lookAtTarget;

    [Tooltip("Fallback world-space target position used when Look At Target Transform is not assigned.")]
    [SerializeField] private Vector3 _targetPosition;

    [Header("Rotation & Trigger Settings")]
    [Tooltip("Angular rotation speed in degrees per second for the camera turn.")]
    [SerializeField] private float _rotationSpeed = 90f;

    [Tooltip("If true, this trigger will only activate once.")]
    [SerializeField] private bool _playOnce = true;

    [Tooltip("If true, smoothly restores the camera back to its original orientation after the dialogue finishes.")]
    [SerializeField] private bool _restoreCameraOnDialogueEnd = false;

    private bool _hasPlayed;
    private bool _isDialogueActive;
    private bool _hasCapturedInitialAngles;
    private float _initialYaw;
    private float _initialPitch;
    private PlayerController _activePlayer;
    private Coroutine _rotationCoroutine;

    public string UniqueId
    {
        get
        {
            string sceneName = gameObject.scene.IsValid() ? gameObject.scene.name : "Scene";
            if (string.IsNullOrEmpty(_uniqueId) || _uniqueId == "4ca69b76_DialogueTrigger" || _uniqueId == "1d8147d8_DialogueTrigger" || !_uniqueId.Contains(sceneName))
            {
                string dialogPart = (_dialogTrigger != null && !string.IsNullOrEmpty(_dialogTrigger.DialogID) && _dialogTrigger.DialogID != "temp")
                    ? _dialogTrigger.DialogID
                    : $"{Mathf.RoundToInt(transform.position.x * 10)}_{Mathf.RoundToInt(transform.position.y * 10)}_{Mathf.RoundToInt(transform.position.z * 10)}";
                _uniqueId = $"{sceneName}_{gameObject.name}_CamLook_{dialogPart}";
            }
            return _uniqueId;
        }
    }

    public DialogTrigger DialogTrigger
    {
        get => _dialogTrigger;
        set => _dialogTrigger = value;
    }

    public Transform LookAtTarget
    {
        get => _lookAtTarget;
        set => _lookAtTarget = value;
    }

    public Vector3 TargetPosition
    {
        get => _targetPosition;
        set => _targetPosition = value;
    }

    public float RotationSpeed
    {
        get => _rotationSpeed;
        set => _rotationSpeed = Mathf.Max(1f, value);
    }

    public bool PlayOnce
    {
        get => _playOnce;
        set => _playOnce = value;
    }

    public bool RestoreCameraOnDialogueEnd
    {
        get => _restoreCameraOnDialogueEnd;
        set => _restoreCameraOnDialogueEnd = value;
    }

    public bool HasPlayed => _hasPlayed;

    private void Reset()
    {
        EnsureReferences();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        EnsureReferences();
        if (_rotationSpeed < 1f)
        {
            _rotationSpeed = 1f;
        }

        if (string.IsNullOrEmpty(_uniqueId) && !Application.isPlaying && gameObject.scene.IsValid() && !UnityEditor.PrefabUtility.IsPartOfPrefabAsset(this))
        {
            string sceneName = gameObject.scene.IsValid() ? gameObject.scene.name : "Scene";
            _uniqueId = $"{sceneName}_{gameObject.name}_CamLook_{System.Guid.NewGuid().ToString().Substring(0, 8)}";
            UnityEditor.EditorUtility.SetDirty(this);
        }
    }
#endif

    private void Awake()
    {
        EnsureReferences();
    }

    private void Start()
    {
        EnsureReferences();

        if (SaveManager.Instance != null)
        {
            if (SaveManager.Instance.IsDialogTriggerRead(UniqueId))
            {
                _hasPlayed = true;
            }
        }
    }

    private void OnDisable()
    {
        CleanupActiveState();
    }

    private void OnDestroy()
    {
        CleanupActiveState();
    }

    private void EnsureRigidbody()
    {
        if (!TryGetComponent<Rigidbody>(out var rb))
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezeAll;
    }

    private void EnsureReferences()
    {
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = true;
        }

        EnsureRigidbody();

        if (_dialogTrigger == null)
        {
            if (!TryGetComponent(out _dialogTrigger))
            {
                _dialogTrigger = GetComponentInChildren<DialogTrigger>(true);
            }
        }

        // If DialogTrigger is attached to the same GameObject, disable its independent TriggerOnEnter
        // so this DialogueCameraLookTrigger orchestrates the dialogue trigger entry and camera rotation seamlessly
        if (_dialogTrigger != null && _dialogTrigger.gameObject == gameObject)
        {
            _dialogTrigger.TriggerOnEnter = false;
        }
    }

    private bool HasValidDialogueToPlay()
    {
        if (_dialogTrigger == null) return false;

        string trimmedId = _dialogTrigger.DialogID != null ? _dialogTrigger.DialogID.Trim() : string.Empty;
        if (!string.IsNullOrEmpty(trimmedId) && string.Equals(trimmedId, "temp", System.StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (_dialogTrigger.DialogData != null && !string.IsNullOrEmpty(_dialogTrigger.DialogData.locID) &&
            string.Equals(_dialogTrigger.DialogData.locID.Trim(), "temp", System.StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return _dialogTrigger.HasDialogueData || !string.IsNullOrEmpty(trimmedId);
    }

    private bool IsPlayer(Collider other, out PlayerController player)
    {
        player = null;
        if (other == null) return false;

        player = other.GetComponentInParent<PlayerController>();
        if (player != null) return true;

        if (other.CompareTag("Player") || (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag("Player")))
        {
            player = PlayerController.Instance;
            return player != null;
        }

        if (PlayerController.Instance != null)
        {
            if (other.gameObject == PlayerController.Instance.gameObject ||
                other.transform.IsChildOf(PlayerController.Instance.transform) ||
                other == PlayerController.Instance.CharacterController)
            {
                player = PlayerController.Instance;
                return true;
            }
        }

        return false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_playOnce && _hasPlayed) return;
        if (Fader.Instance != null && (Fader.Instance.IsFading || Fader.Instance.IsChangingScene)) return;
        if (!IsPlayer(other, out PlayerController player)) return;

        TriggerDialogueAndLook(player);
    }

    private void OnTriggerStay(Collider other)
    {
        if (_playOnce && _hasPlayed) return;
        if (Fader.Instance != null && (Fader.Instance.IsFading || Fader.Instance.IsChangingScene)) return;
        if (!IsPlayer(other, out PlayerController player)) return;

        TriggerDialogueAndLook(player);
    }

    /// <summary>
    /// Starts the assigned dialogue and smoothly rotates the player's camera towards the configured point of interest.
    /// </summary>
    public void TriggerDialogueAndLook(PlayerController player = null)
    {
        EnsureReferences();

        if (player == null)
        {
            player = PlayerController.Instance;
        }
        if (player == null) return;

        if (_playOnce && _hasPlayed) return;

        if (_dialogTrigger != null)
        {
            string currentId = _dialogTrigger.DialogID != null ? _dialogTrigger.DialogID.Trim() : string.Empty;
            string sceneName = gameObject.scene.IsValid() ? gameObject.scene.name : string.Empty;
            if ((string.IsNullOrEmpty(currentId) || string.Equals(currentId, "temp", System.StringComparison.OrdinalIgnoreCase)) &&
                sceneName.IndexOf("Classroom", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                _dialogTrigger.DialogID = "morerooms.door";
            }

            _dialogTrigger.ReloadDialogData();
        }

        _hasPlayed = true;
        _activePlayer = player;
        player.StopMovement();

        // Capture initial orientation before rotating so we can optionally restore it after the dialogue ends
        _initialYaw = player.transform.eulerAngles.y;
        _initialPitch = player.CameraPitch;
        _hasCapturedInitialAngles = true;

        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.RegisterDialogTriggerRead(UniqueId);
        }

        // Start dialogue via DialogTrigger if assigned and has valid non-placeholder content;
        // otherwise still rotate the camera towards the look target.
        if (_dialogTrigger != null && HasValidDialogueToPlay())
        {
            _dialogTrigger.OnDialogueFinished -= HandleDialogueFinished;
            _dialogTrigger.OnDialogueFinished += HandleDialogueFinished;

            if (!_dialogTrigger.IsCurrentDialogue)
            {
                // Ensure _dialogTrigger can play even if it had a transient hasPlayed flag from a shared ID
                _dialogTrigger.HasPlayed = false;
                _dialogTrigger.StartDialogue(player);
            }

            _isDialogueActive = _dialogTrigger.IsCurrentDialogue;
        }
        else
        {
            _isDialogueActive = false;
        }

        // Start smooth camera rotation towards target
        if (_rotationCoroutine != null)
        {
            StopCoroutine(_rotationCoroutine);
        }
        _rotationCoroutine = StartCoroutine(RotateTowardsTargetRoutine(player));
    }

    private Vector3 GetTargetWorldPosition()
    {
        if (_lookAtTarget != null)
        {
            return _lookAtTarget.position;
        }

        if (_targetPosition.sqrMagnitude > 0.0001f)
        {
            return _targetPosition;
        }

        return transform.position;
    }

    private static bool StepLookAngles(PlayerController player, float targetYaw, float targetPitch, float step)
    {
        float currentYaw = player.transform.eulerAngles.y;
        float currentPitch = player.CameraPitch;

        float yawDiff = Mathf.Abs(Mathf.DeltaAngle(currentYaw, targetYaw));
        float pitchDiff = Mathf.Abs(targetPitch - currentPitch);

        if (yawDiff <= 0.1f && pitchDiff <= 0.1f)
        {
            player.SetLookAngles(targetYaw, targetPitch);
            return true;
        }

        float nextYaw = Mathf.MoveTowardsAngle(currentYaw, targetYaw, step);
        float nextPitch = Mathf.MoveTowards(currentPitch, targetPitch, step);
        player.SetLookAngles(nextYaw, nextPitch);
        return false;
    }

    private IEnumerator RotateTowardsTargetRoutine(PlayerController player)
    {
        if (player == null) yield break;

        player.IsExternalCameraRotationActive = true;
        float speed = Mathf.Max(15f, _rotationSpeed);
        float elapsed = 0f;
        const float maxDuration = 3.0f;

        while (player != null && elapsed < maxDuration)
        {
            Vector3 targetWorldPos = GetTargetWorldPosition();
            if (!player.TryCalculateLookAnglesToPoint(targetWorldPos, out float targetYaw, out float targetPitch))
            {
                break;
            }

            float step = speed * Time.deltaTime;
            elapsed += Time.deltaTime;

            if (StepLookAngles(player, targetYaw, targetPitch, step))
            {
                break;
            }

            yield return null;
        }

        // Release external camera control if no dialogue is currently active waiting to finish/restore
        if (!_isDialogueActive && player != null)
        {
            player.IsExternalCameraRotationActive = false;
        }

        _rotationCoroutine = null;
    }

    private void HandleDialogueFinished()
    {
        if (_dialogTrigger != null)
        {
            _dialogTrigger.OnDialogueFinished -= HandleDialogueFinished;
        }

        _isDialogueActive = false;

        if (_activePlayer == null)
        {
            _activePlayer = PlayerController.Instance;
        }

        if (_restoreCameraOnDialogueEnd && _hasCapturedInitialAngles && _activePlayer != null && isActiveAndEnabled)
        {
            if (_rotationCoroutine != null)
            {
                StopCoroutine(_rotationCoroutine);
            }
            _rotationCoroutine = StartCoroutine(RestoreCameraRoutine(_activePlayer, _initialYaw, _initialPitch));
        }
        else
        {
            // If still rotating towards target, let RotateTowardsTargetRoutine finish and release IsExternalCameraRotationActive
            if (_rotationCoroutine == null && _activePlayer != null)
            {
                _activePlayer.IsExternalCameraRotationActive = false;
            }
        }
    }

    private IEnumerator RestoreCameraRoutine(PlayerController player, float targetYaw, float targetPitch)
    {
        if (player == null) yield break;

        player.IsExternalCameraRotationActive = true;
        float speed = Mathf.Max(15f, _rotationSpeed);
        float elapsed = 0f;
        const float maxDuration = 3.0f;

        while (player != null && elapsed < maxDuration)
        {
            float step = speed * Time.deltaTime;
            elapsed += Time.deltaTime;

            if (StepLookAngles(player, targetYaw, targetPitch, step))
            {
                break;
            }

            yield return null;
        }

        if (player != null)
        {
            player.IsExternalCameraRotationActive = false;
        }

        _rotationCoroutine = null;
    }

    private void CleanupActiveState()
    {
        if (_dialogTrigger != null)
        {
            _dialogTrigger.OnDialogueFinished -= HandleDialogueFinished;
        }

        if (_rotationCoroutine != null)
        {
            StopCoroutine(_rotationCoroutine);
            _rotationCoroutine = null;
        }

        if (_activePlayer != null)
        {
            _activePlayer.IsExternalCameraRotationActive = false;
        }

        _isDialogueActive = false;
    }

    #region ISaveable Implementation
    public void SaveData(GameSaveData data)
    {
        if (data == null) return;

        if (_hasPlayed)
        {
            if (data.readDialogTriggerIds == null)
            {
                data.readDialogTriggerIds = new System.Collections.Generic.List<string>();
            }

            if (!data.readDialogTriggerIds.Contains(UniqueId))
            {
                data.readDialogTriggerIds.Add(UniqueId);
            }
        }
    }

    public void LoadData(GameSaveData data)
    {
        if (data == null || data.readDialogTriggerIds == null) return;

        if (data.readDialogTriggerIds.Contains(UniqueId))
        {
            _hasPlayed = true;
        }
    }
    #endregion

    private void OnDrawGizmosSelected()
    {
        Vector3 targetPos = GetTargetWorldPosition();
        Gizmos.color = new Color(1f, 0.75f, 0.2f, 0.9f);
        Gizmos.DrawLine(transform.position, targetPos);
        Gizmos.DrawWireSphere(targetPos, 0.2f);
    }
}

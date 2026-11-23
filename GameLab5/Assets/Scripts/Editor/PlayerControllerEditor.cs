using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;

/// <summary>
/// Custom inspector for PlayerController.
/// </summary>
[CustomEditor(typeof(PlayerController))]
public class PlayerControllerEditor : GameEditorBase
{
    [MenuItem("Tools/Setup Dormitory Spawn Points")]
    public static void EnsureSceneSpawnObjectsOnLoad()
    {
        if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode || Application.isBatchMode || AssetDatabase.IsAssetImportWorkerProcess() || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage() != null) return;

        PlayerController player = Object.FindAnyObjectByType<PlayerController>();
        if (player == null || !player.gameObject.scene.IsValid() || PrefabUtility.IsPartOfPrefabAsset(player)) return;

        player.EnsureDefaultSceneSpawns();
        if (player.SpawnPoints == null || player.SpawnPoints.Count == 0) return;

        bool anyCreatedOrLinked = false;
        GameObject container = GameObject.Find("SpawnPoints");

        for (int i = 0; i < player.SpawnPoints.Count; i++)
        {
            SceneSpawnEntry entry = player.SpawnPoints[i];
            if (entry == null || entry.spawnTransform != null) continue;

            if (container == null)
            {
                container = new GameObject("SpawnPoints");
                Undo.RegisterCreatedObjectUndo(container, "Create SpawnPoints Container");
            }

            string cleanName = string.IsNullOrWhiteSpace(entry.fromSceneName)
                ? $"Spawn_{i + 1}"
                : $"Spawn_From_{entry.fromSceneName.Replace(" ", "")}";

            Transform existing = container.transform.Find(cleanName);
            if (existing == null)
            {
                GameObject spawnGo = new GameObject(cleanName);
                spawnGo.transform.SetParent(container.transform);
                spawnGo.transform.position = entry.fallbackPosition;
                spawnGo.transform.rotation = Quaternion.Euler(0f, entry.fallbackYawRotation, 0f);
                existing = spawnGo.transform;
            }

            entry.spawnTransform = existing;
            anyCreatedOrLinked = true;
        }

        if (anyCreatedOrLinked)
        {
            EditorUtility.SetDirty(player);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
        }
    }
    private PlayerController _controller;

    // References
    private SerializedProperty _characterControllerProp;
    private SerializedProperty _cameraHolderProp;

    // Movement Speeds
    private SerializedProperty _walkSpeedProp;
    private SerializedProperty _sprintSpeedProp;
    private SerializedProperty _crouchSpeedProp;
    private SerializedProperty _accelerationProp;
    private SerializedProperty _decelerationProp;

    // Physics & Jumping
    private SerializedProperty _gravityProp;
    private SerializedProperty _jumpHeightProp;

    // Camera Look
    private SerializedProperty _mouseSensitivityProp;
    private SerializedProperty _maxLookAngleProp;
    private SerializedProperty _minLookAngleProp;
    private SerializedProperty _enableCameraSmoothingProp;
    private SerializedProperty _cameraSmoothingSpeedProp;

    // Crouch Configuration
    private SerializedProperty _standingHeightProp;
    private SerializedProperty _crouchingHeightProp;
    private SerializedProperty _crouchTransitionSpeedProp;
    private SerializedProperty _standingCameraPositionProp;
    private SerializedProperty _crouchingCameraPositionProp;

    // Head Bobbing
    private SerializedProperty _enableHeadBobProp;
    private SerializedProperty _bobFrequencyProp;
    private SerializedProperty _bobHorizontalAmplitudeProp;
    private SerializedProperty _bobVerticalAmplitudeProp;

    // Interaction & UI
    private SerializedProperty _interactionDistanceProp;
    private SerializedProperty _interactionRadiusProp;
    private SerializedProperty _knobProp;
    private SerializedProperty _promptTextProp;
    private SerializedProperty _uiFadeDurationProp;
    private SerializedProperty _interactionLayersProp;
    private SerializedProperty _handPositionProp;
    private SerializedProperty _viewPositionProp;

    // Contextual Scene Spawns
    private SerializedProperty _spawnPointsProp;

    // Navigation Tabs
    private int _selectedTab = 0;
    private readonly string[] _tabNames = new string[]
    {
        "Movement",
        "Camera",
        "Crouch",
        "Interaction",
        "Spawns",
        "References"
    };

    private const string PREF_KEY_TAB = "PlayerControllerEditor_SelectedTab";

    protected override void OnEnable()
    {
        base.OnEnable();
        _controller = (PlayerController)target;

        // Restore previously selected tab
        _selectedTab = Mathf.Clamp(EditorPrefs.GetInt(PREF_KEY_TAB, 0), 0, _tabNames.Length - 1);

        // Bind serialized properties
        _characterControllerProp = serializedObject.FindProperty("_characterController");
        _cameraHolderProp = serializedObject.FindProperty("_cameraHolder");

        _walkSpeedProp = serializedObject.FindProperty("_walkSpeed");
        _sprintSpeedProp = serializedObject.FindProperty("_sprintSpeed");
        _crouchSpeedProp = serializedObject.FindProperty("_crouchSpeed");
        _accelerationProp = serializedObject.FindProperty("_acceleration");
        _decelerationProp = serializedObject.FindProperty("_deceleration");

        _gravityProp = serializedObject.FindProperty("_gravity");
        _jumpHeightProp = serializedObject.FindProperty("_jumpHeight");

        _mouseSensitivityProp = serializedObject.FindProperty("_mouseSensitivity");
        _maxLookAngleProp = serializedObject.FindProperty("_maxLookAngle");
        _minLookAngleProp = serializedObject.FindProperty("_minLookAngle");
        _enableCameraSmoothingProp = serializedObject.FindProperty("_enableCameraSmoothing");
        _cameraSmoothingSpeedProp = serializedObject.FindProperty("_cameraSmoothingSpeed");

        _standingHeightProp = serializedObject.FindProperty("_standingHeight");
        _crouchingHeightProp = serializedObject.FindProperty("_crouchingHeight");
        _crouchTransitionSpeedProp = serializedObject.FindProperty("_crouchTransitionSpeed");
        _standingCameraPositionProp = serializedObject.FindProperty("_standingCameraPosition");
        _crouchingCameraPositionProp = serializedObject.FindProperty("_crouchingCameraPosition");

        _enableHeadBobProp = serializedObject.FindProperty("_enableHeadBob");
        _bobFrequencyProp = serializedObject.FindProperty("_bobFrequency");
        _bobHorizontalAmplitudeProp = serializedObject.FindProperty("_bobHorizontalAmplitude");
        _bobVerticalAmplitudeProp = serializedObject.FindProperty("_bobVerticalAmplitude");

        _interactionDistanceProp = serializedObject.FindProperty("_interactionDistance");
        _interactionRadiusProp = serializedObject.FindProperty("_interactionRadius");
        _knobProp = serializedObject.FindProperty("_knob");
        _promptTextProp = serializedObject.FindProperty("_promptText");
        _uiFadeDurationProp = serializedObject.FindProperty("_uiFadeDuration");
        _interactionLayersProp = serializedObject.FindProperty("_interactionLayers");
        _handPositionProp = serializedObject.FindProperty("_handPosition");
        _viewPositionProp = serializedObject.FindProperty("_viewPosition");

        _spawnPointsProp = serializedObject.FindProperty("_spawnPoints");
    }

    private void OnDisable()
    {
        EditorPrefs.SetInt(PREF_KEY_TAB, _selectedTab);
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        DrawHeader("Player Controller", "Exploration & Narrative");

        int previousTab = _selectedTab;
        DrawTabs(ref _selectedTab, _tabNames);
        if (_selectedTab != previousTab)
        {
            EditorPrefs.SetInt(PREF_KEY_TAB, _selectedTab);
        }

        // Render active tab content
        switch (_selectedTab)
        {
            case 0:
                DrawMovementTab();
                break;
            case 1:
                DrawCameraTab();
                break;
            case 2:
                DrawCrouchTab();
                break;
            case 3:
                DrawInteractionTab();
                break;
            case 4:
                DrawSpawnsTab();
                break;
            case 5:
                DrawReferencesAndDebugTab();
                break;
        }

        serializedObject.ApplyModifiedProperties();

        // Smoothly update live status telemetry during Play Mode
        if (Application.isPlaying && (_selectedTab == 4 || _selectedTab == 5))
        {
            Repaint();
        }
    }

    /// <summary>
    /// Tab 1: Movement speeds, acceleration, gravity, and jumping.
    /// </summary>
    private void DrawMovementTab()
    {
        BeginCard("Locomotion Speeds", "Adjust character pacing. Recommended values for slow-paced / narrative exploration.");

        DrawSlider(_walkSpeedProp, 0.5f, 8.0f, "Walk Speed (m/s)", "Default walking speed.");
        DrawSlider(_sprintSpeedProp, 1.0f, 12.0f, "Sprint Speed (m/s)", "Gentle brisk walk/jog speed when holding sprint.");
        DrawSlider(_crouchSpeedProp, 0.2f, 5.0f, "Crouch Speed (m/s)", "Movement speed while crouching.");
        DrawSlider(_accelerationProp, 1.0f, 30.0f, "Acceleration", "How quickly the character reaches target speed.");
        DrawSlider(_decelerationProp, 5.0f, 60.0f, "Deceleration (Braking)", "How quickly the character stops when releasing movement keys. Higher values eliminate sliding.");

        EndCard();

        BeginCard("Physics & Jumping", "Configure gravity force and jump hop height.");

        DrawSlider(_gravityProp, -40.0f, -5.0f, "Gravity", "Downward pull towards the ground. Unity default is -9.81, -16 gives a firmer feel.");
        DrawSlider(_jumpHeightProp, 0.0f, 4.0f, "Jump Height (m)", "Maximum hop height in meters. Set to 0 to disable jumping.");

        EndCard();
    }

    /// <summary>
    /// Tab 2: Camera control, mouse sensitivity, smoothing, and head bobbing.
    /// </summary>
    private void DrawCameraTab()
    {
        BeginCard("Look Sensitivity & Pitch Limits", "Controls how the camera responds to mouse input.");

        DrawSlider(_mouseSensitivityProp, 0.01f, 1.0f, "Mouse Sensitivity", "Look sensitivity multiplier.");
        DrawSlider(_maxLookAngleProp, 45f, 90f, "Max Look Up Angle (deg)", "Maximum vertical angle when looking upwards.");
        DrawSlider(_minLookAngleProp, -90f, -45f, "Max Look Down Angle (deg)", "Maximum vertical angle when looking downwards.");

        EndCard();

        BeginCard("Cinematic Camera Smoothing", "Adds smooth interpolation for a cinematic feel.");

        DrawProperty(_enableCameraSmoothingProp, "Enable Smoothing");
        if (_enableCameraSmoothingProp.boolValue)
        {
            EditorGUI.indentLevel++;
            DrawSlider(_cameraSmoothingSpeedProp, 5f, 50f, "Smoothing Speed", "Higher values respond faster; lower values feel heavier/smoother.");
            EditorGUI.indentLevel--;
        }

        EndCard();

        BeginCard("Head Bobbing (Footsteps)", "Simulates subtle natural head movement while walking to enhance immersion.");

        DrawProperty(_enableHeadBobProp, "Enable Head Bob");
        if (_enableHeadBobProp.boolValue)
        {
            EditorGUI.indentLevel++;
            DrawSlider(_bobFrequencyProp, 0.5f, 4.0f, "Step Frequency", "Cadence or rhythm of footsteps.");
            DrawSlider(_bobHorizontalAmplitudeProp, 0.0f, 0.1f, "Horizontal Amplitude", "Side-to-side camera sway while walking.");
            DrawSlider(_bobVerticalAmplitudeProp, 0.0f, 0.1f, "Vertical Amplitude", "Up-and-down head dip upon taking a step.");
            EditorGUI.indentLevel--;
        }

        EndCard();
    }

    /// <summary>
    /// Tab 3: Standing and crouching dimensions and camera offsets.
    /// </summary>
    private void DrawCrouchTab()
    {
        BeginCard("Collider Dimensions", "Adjust CharacterController height when standing vs crouching.");

        DrawSlider(_standingHeightProp, 1.2f, 2.5f, "Standing Height", "Collider height while upright (standard human ~1.8m).");
        DrawSlider(_crouchingHeightProp, 0.5f, 1.5f, "Crouching Height", "Collider height while crouching.");
        DrawSlider(_crouchTransitionSpeedProp, 1.0f, 15.0f, "Transition Speed", "Smoothness of posture transition.");

        EndCard();

        BeginCard("Camera Local Positions", "Eye-level local camera offsets for each posture.");

        DrawProperty(_standingCameraPositionProp, "Standing Camera Position", "Local camera offset while standing.");
        DrawProperty(_crouchingCameraPositionProp, "Crouching Camera Position", "Local camera offset while crouching.");

        EndCard();
    }

    /// <summary>
    /// Tab 4: Inspection raycast distance, LayerMask, UI elements, and hand/view sockets.
    /// </summary>
    private void DrawInteractionTab()
    {
        BeginCard("Object Detection", "Inspection raycast configuration.");

        DrawSlider(_interactionDistanceProp, 0.5f, 6.0f, "Interaction Distance (m)", "Maximum distance to examine or interact with objects.");
        DrawSlider(_interactionRadiusProp, 0.0f, 0.6f, "Interaction Radius (m)", "Volumetric detection thickness for forgiving interaction with small items (e.g., notes, keys).");
        DrawProperty(_interactionLayersProp, "Interaction Layers (LayerMask)", "Physics layer mask for interactable objects.");

        EndCard();

        BeginCard("User Interface (UI)", "On-screen reticle and interaction prompt elements.");

        DrawReferenceField(_knobProp, "Reticle Image (Knob)", "Missing UI Image component indicating an interactable object.");
        DrawReferenceField(_promptTextProp, "Prompt Text (TMP)", "Missing TextMeshPro component showing interaction action text.");
        DrawSlider(_uiFadeDurationProp, 0.05f, 1.0f, "UI Fade Duration (s)", "Fade in/out animation transition time.");

        EndCard();

        BeginCard("Attachment Sockets", "Reference transforms for holding or inspecting items.");

        DrawProperty(_handPositionProp, "Hand Socket (Transform)", "Transform socket where inspected objects are held.");
        DrawProperty(_viewPositionProp, "View Socket (Transform)", "Transform socket where inspected objects are brought close to the eyes.");

        EndCard();
    }

    /// <summary>
    /// Tab 5: Modular scene spawn points depending on origin scene.
    /// </summary>
    private void DrawSpawnsTab()
    {
        BeginCard("Contextual Scene Spawns", "Define where the player spawns in this scene depending on which scene they came from (e.g. 'Temp Classroom' -> Door, 'CutSceneIntroDemo' -> Bedroom).");

        if (Application.isPlaying)
        {
            string prevName = string.IsNullOrEmpty(PlayerController.PreviousSceneName) ? "(None / Direct Play)" : PlayerController.PreviousSceneName;
            DrawLiveStatusRow("Previous Scene", $"{prevName} (Index: {PlayerController.PreviousSceneBuildIndex})", ElectricBlue);
            EditorGUILayout.Space(4);
        }

        if (_spawnPointsProp == null)
        {
            EndCard();
            return;
        }

        // Gather scene names from Build Settings for quick selection
        EditorBuildSettingsScene[] buildScenes = EditorBuildSettings.scenes;
        List<string> sceneOptions = new List<string> { "Select Scene from Build Settings..." };
        List<string> rawSceneNames = new List<string>();
        List<int> rawBuildIndices = new List<int>();

        int buildIdx = 0;
        for (int s = 0; s < buildScenes.Length; s++)
        {
            if (!buildScenes[s].enabled) continue;
            string sName = Path.GetFileNameWithoutExtension(buildScenes[s].path);
            sceneOptions.Add($"[{buildIdx}] {sName}");
            rawSceneNames.Add(sName);
            rawBuildIndices.Add(buildIdx);
            buildIdx++;
        }

        for (int i = 0; i < _spawnPointsProp.arraySize; i++)
        {
            SerializedProperty entryProp = _spawnPointsProp.GetArrayElementAtIndex(i);
            SerializedProperty fromNameProp = entryProp.FindPropertyRelative("fromSceneName");
            SerializedProperty fromIndexProp = entryProp.FindPropertyRelative("fromSceneBuildIndex");
            SerializedProperty transformProp = entryProp.FindPropertyRelative("spawnTransform");
            SerializedProperty fallbackPosProp = entryProp.FindPropertyRelative("fallbackPosition");
            SerializedProperty fallbackYawProp = entryProp.FindPropertyRelative("fallbackYawRotation");

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUILayout.BeginHorizontal();
            string title = !string.IsNullOrEmpty(fromNameProp.stringValue)
                ? $"Spawn #{i + 1}  —  From: {fromNameProp.stringValue}"
                : $"Spawn #{i + 1}  —  (Unassigned Scene)";
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);

            GUI.backgroundColor = new Color(0.9f, 0.35f, 0.35f);
            if (GUILayout.Button("X", GUILayout.Width(26), GUILayout.Height(20)))
            {
                _spawnPointsProp.DeleteArrayElementAtIndex(i);
                GUI.backgroundColor = Color.white;
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
                break;
            }
            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(2);

            // Quick scene picker dropdown
            int selectedPopup = EditorGUILayout.Popup("Quick Pick Origin Scene", 0, sceneOptions.ToArray());
            if (selectedPopup > 0 && selectedPopup - 1 < rawSceneNames.Count)
            {
                fromNameProp.stringValue = rawSceneNames[selectedPopup - 1];
                fromIndexProp.intValue = rawBuildIndices[selectedPopup - 1];
            }

            EditorGUILayout.PropertyField(fromNameProp, new GUIContent("From Scene Name", "Exact or partial name of the scene the player comes from."));
            EditorGUILayout.PropertyField(fromIndexProp, new GUIContent("From Build Index", "Build Settings index of the origin scene (-1 to match by name only)."));
            EditorGUILayout.PropertyField(transformProp, new GUIContent("Spawn Transform", "Transform in the scene marking where the player appears and looks."));

            if (transformProp.objectReferenceValue == null)
            {
                EditorGUILayout.PropertyField(fallbackPosProp, new GUIContent("Fallback Position"));
                EditorGUILayout.PropertyField(fallbackYawProp, new GUIContent("Fallback Yaw (deg)"));

                if (GUILayout.Button("Create Spawn Transform at Current Player Position"))
                {
                    CreateSpawnTransformForEntry(fromNameProp.stringValue, transformProp, i);
                }
            }
            else
            {
                Transform t = (Transform)transformProp.objectReferenceValue;
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Move Transform to Player"))
                {
                    Undo.RecordObject(t, "Move Spawn Transform to Player");
                    t.position = _controller.transform.position;
                    t.rotation = Quaternion.Euler(0f, _controller.transform.eulerAngles.y, 0f);
                    EditorUtility.SetDirty(t);
                }
                if (GUILayout.Button("Preview: Move Player Here"))
                {
                    Undo.RecordObject(_controller.transform, "Move Player to Spawn Transform");
                    _controller.transform.position = t.position;
                    _controller.transform.rotation = Quaternion.Euler(0f, t.eulerAngles.y, 0f);
                    EditorUtility.SetDirty(_controller.transform);
                }
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(4);
        }

        EditorGUILayout.Space(4);
        GUI.backgroundColor = ElectricBlue;
        if (GUILayout.Button("+ Add New Spawn Point", GUILayout.Height(28)))
        {
            int newIdx = _spawnPointsProp.arraySize;
            _spawnPointsProp.InsertArrayElementAtIndex(newIdx);
            SerializedProperty newEntry = _spawnPointsProp.GetArrayElementAtIndex(newIdx);
            newEntry.FindPropertyRelative("fromSceneName").stringValue = "";
            newEntry.FindPropertyRelative("fromSceneBuildIndex").intValue = -1;
            newEntry.FindPropertyRelative("spawnTransform").objectReferenceValue = null;
            newEntry.FindPropertyRelative("fallbackPosition").vector3Value = _controller.transform.position;
            newEntry.FindPropertyRelative("fallbackYawRotation").floatValue = _controller.transform.eulerAngles.y;
        }
        GUI.backgroundColor = Color.white;

        if (!Application.isPlaying && GUILayout.Button("Setup Default Dormitory Spawn Points", GUILayout.Height(24)))
        {
            EnsureSceneSpawnObjectsOnLoad();
            serializedObject.Update();
        }

        EndCard();
    }

    private void CreateSpawnTransformForEntry(string sceneName, SerializedProperty transformProp, int index)
    {
        GameObject container = GameObject.Find("SpawnPoints");
        if (container == null)
        {
            container = new GameObject("SpawnPoints");
            Undo.RegisterCreatedObjectUndo(container, "Create SpawnPoints Container");
        }

        string cleanName = string.IsNullOrWhiteSpace(sceneName) ? $"Spawn_{index + 1}" : $"Spawn_From_{sceneName.Replace(" ", "")}";
        GameObject spawnGo = new GameObject(cleanName);
        Undo.RegisterCreatedObjectUndo(spawnGo, "Create Spawn Point Transform");
        spawnGo.transform.SetParent(container.transform);
        spawnGo.transform.position = _controller.transform.position;
        spawnGo.transform.rotation = Quaternion.Euler(0f, _controller.transform.eulerAngles.y, 0f);

        transformProp.objectReferenceValue = spawnGo.transform;
    }

    /// <summary>
    /// Tab 6: Critical references, auto-detect button, and real-time Play Mode telemetry.
    /// </summary>
    private void DrawReferencesAndDebugTab()
    {
        BeginCard("Core References", "Essential components required for the player to function.");

        DrawReferenceField(_characterControllerProp, "Character Controller", "CharacterController component is required to move the character.");
        DrawReferenceField(_cameraHolderProp, "Camera Holder", "Transform of camera or pivot required for pitch rotation.");

        EditorGUILayout.Space(6);

        // Friendly auto-detect button
        GUI.backgroundColor = ElectricBlue;
        if (GUILayout.Button("Auto-Detect Missing References", GUILayout.Height(30)))
        {
            AutoDetectReferences();
        }
        GUI.backgroundColor = Color.white;

        EndCard();

        BeginCard("Live Telemetry (Play Mode)", "Real-time player state monitoring during gameplay.");

        if (Application.isPlaying)
        {
            Color activeColor = SuccessGreen;
            Color inactiveColor = new Color(0.6f, 0.6f, 0.6f);

            DrawLiveStatusRow("Grounded?", _controller.IsGrounded ? "YES" : "AIRBORNE", _controller.IsGrounded ? activeColor : WarningOrange);
            DrawLiveStatusRow("Moving?", _controller.IsMoving ? "YES" : "IDLE", _controller.IsMoving ? activeColor : inactiveColor);
            DrawLiveStatusRow("Sprinting?", _controller.IsSprinting ? "YES" : "NO", _controller.IsSprinting ? activeColor : inactiveColor);
            DrawLiveStatusRow("Crouching?", _controller.IsCrouching ? "YES" : "NO", _controller.IsCrouching ? activeColor : inactiveColor);
            DrawLiveStatusRow("Current Speed", $"{_controller.CurrentSpeed:F2} m/s", activeColor);

            string interactableName = _controller.CurrentInteractable != null ? _controller.CurrentInteractable.PromptMessage : "None";
            DrawLiveStatusRow("Focused Object", interactableName, _controller.CurrentInteractable != null ? ElectricBlue : inactiveColor);
            DrawLiveStatusRow("Is Interacting?", _controller.IsInteracting ? "YES" : "NO", _controller.IsInteracting ? activeColor : inactiveColor);
        }
        else
        {
            DrawInfoNote("Enter Play Mode to monitor real-time speed, movement states, and focused interactables here.");
        }

        EndCard();
    }

    /// <summary>
    /// Automatically searches and assigns missing references from the GameObject or scene.
    /// </summary>
    private void AutoDetectReferences()
    {
        Undo.RecordObject(_controller, "Auto-detect PlayerController References");

        bool modified = false;

        if (_characterControllerProp.objectReferenceValue == null)
        {
            CharacterController cc = _controller.GetComponent<CharacterController>();
            if (cc != null)
            {
                _characterControllerProp.objectReferenceValue = cc;
                modified = true;
            }
        }

        if (_cameraHolderProp.objectReferenceValue == null)
        {
            // Try to find child camera first
            Camera childCam = _controller.GetComponentInChildren<Camera>();
            if (childCam != null)
            {
                _cameraHolderProp.objectReferenceValue = childCam.transform;
                modified = true;
            }
            else if (Camera.main != null)
            {
                _cameraHolderProp.objectReferenceValue = Camera.main.transform;
                modified = true;
            }
        }

        if (modified)
        {
            serializedObject.ApplyModifiedProperties();
            Debug.Log("<color=#0A78FF><b>[PlayerControllerEditor]</b></color> References auto-detected and assigned successfully.");
        }
        else
        {
            Debug.Log("<color=#FFA500><b>[PlayerControllerEditor]</b></color> References were already assigned or compatible components were not found automatically.");
        }
    }
}

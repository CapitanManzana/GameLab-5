using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Custom Inspector for DialogLoader allowing one-click CSV import into Unity Localization
/// and automatic assignment of DialogData chains to all DialogTriggers in the scene without Play Mode.
/// </summary>
[CustomEditor(typeof(DialogLoader))]
public class DialogLoaderEditor : GameEditorBase
{
    private SerializedProperty _dialogCSVProp;
    private SerializedProperty _stringTableCollectionProp;

    protected override void OnEnable()
    {
        base.OnEnable();
        _dialogCSVProp = serializedObject.FindProperty("dialogCSV");
        _stringTableCollectionProp = serializedObject.FindProperty("stringTableCollection");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        DrawHeader("Dialog Loader", "CSV & Localization Importer");

        BeginCard("Data Configuration", "Assign the dialogue CSV file and the target Unity Localization StringTableCollection.");
        DrawReferenceField(_dialogCSVProp, "Dialogue CSV", "Assign the Dialogue.csv file (Assets/GameLoc/Dialogue.csv).");
        DrawReferenceField(_stringTableCollectionProp, "String Table Collection", "Assign the StringTableCollection asset (Assets/GameLoc/Dialogs.asset).");
        EndCard();

        serializedObject.ApplyModifiedProperties();

        DialogLoader loader = (DialogLoader)target;

        BeginCard("Editor Actions (Edit Mode)", "Import translations into Unity Localization tables and assign DialogData node chains to all DialogTriggers in the scene by Dialog ID.");

        GUI.backgroundColor = ElectricBlue;
        GUIStyle buttonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            fixedHeight = 34
        };

        if (GUILayout.Button("Load Dialogues & Update Scene", buttonStyle))
        {
            loader.LoadDialoguesInEditor();
        }
        GUI.backgroundColor = Color.white;

        EditorGUILayout.Space(4);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Update Localization Tables Only", GUILayout.Height(24)))
        {
            int count = loader.UpdateLocalizationTables();
            AssetDatabase.SaveAssets();
            Debug.Log($"[DialogLoader] {count} entries updated in StringTableCollection.");
        }

        if (GUILayout.Button("Assign to Scene Triggers Only", GUILayout.Height(24)))
        {
            int count = loader.AssignDialoguesToSceneTriggers(markDirtyInEditor: true);
            Debug.Log($"[DialogLoader] {count} DialogTrigger(s) updated in the scene.");
        }
        EditorGUILayout.EndHorizontal();

        EndCard();
    }

    [MenuItem("Tools/Eclipse/Load Dialogues from CSV")]
    private static void LoadDialoguesFromMenu()
    {
        DialogLoader loader = Object.FindAnyObjectByType<DialogLoader>(FindObjectsInactive.Include);
        if (loader != null)
        {
            loader.LoadDialoguesInEditor();
        }
        else
        {
            Debug.LogWarning("[DialogLoader] No GameObject with DialogLoader was found in the active scene.");
        }
    }
}

/// <summary>
/// Custom Inspector for DialogTrigger supporting Character (NPC) and Object (Interactable / Puzzle) modes.
/// </summary>
[CustomEditor(typeof(DialogTrigger))]
public class DialogTriggerEditor : GameEditorBase
{
    private static readonly string[] ModeTabLabels = { "Character (NPC)", "Object / Puzzle" };

    private SerializedProperty _triggerModeProp;
    private SerializedProperty _dialogIDProp;
    private SerializedProperty _speakerSpriteProp;
    private SerializedProperty _promptMessageProp;
    private SerializedProperty _localizedPromptProp;
    private SerializedProperty _conversationDistanceProp;
    private SerializedProperty _triggerOnEnterProp;
    private SerializedProperty _playOnceProp;
    private SerializedProperty _uniqueIdProp;

    protected override void OnEnable()
    {
        base.OnEnable();
        _triggerModeProp = serializedObject.FindProperty("_triggerMode");
        _dialogIDProp = serializedObject.FindProperty("_dialogID");
        _speakerSpriteProp = serializedObject.FindProperty("_speakerSprite");
        _promptMessageProp = serializedObject.FindProperty("_promptMessage");
        _localizedPromptProp = serializedObject.FindProperty("_localizedPrompt");
        _conversationDistanceProp = serializedObject.FindProperty("_conversationDistance");
        _triggerOnEnterProp = serializedObject.FindProperty("_triggerOnEnter");
        _playOnceProp = serializedObject.FindProperty("_playOnce");
        _uniqueIdProp = serializedObject.FindProperty("_uniqueId");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        DrawHeader("Dialog Trigger", "Interactive Dialogue Source");

        DialogTrigger trigger = (DialogTrigger)target;
        DialogLoader sceneLoader = Object.FindAnyObjectByType<DialogLoader>(FindObjectsInactive.Include);

        // Mode selector tabs: Character (NPC) vs Object / Puzzle
        int currentMode = _triggerModeProp != null ? _triggerModeProp.enumValueIndex : 0;
        DrawTabs(ref currentMode, ModeTabLabels);
        if (_triggerModeProp != null && _triggerModeProp.enumValueIndex != currentMode)
        {
            _triggerModeProp.enumValueIndex = currentMode;
        }

        BeginCard("Save System", "Persistent identification to track whether this dialogue was triggered/read across saves.");
        DrawString(_uniqueIdProp, "Unique ID", "Auto-generated unique ID for save game tracking.");
        if (Application.isPlaying)
        {
            EditorGUILayout.LabelField("Is Read / Has Played", trigger.IsRead ? "Yes" : "No", EditorStyles.boldLabel);
        }
        EndCard();

        BeginCard("Dialogue Content", "Dialogue identifier from the CSV, optional speaker portrait, and playback behavior.");
        DrawString(_dialogIDProp, "Dialog ID", "Conversation identifier matching the 'Dialog ID' column in the CSV (e.g. 'letter.dorm.3').");

        // Quick dropdown selector if a DialogLoader with a CSV is present in the scene
        if (sceneLoader != null && sceneLoader.DialogCSV != null && sceneLoader.EnsureParsed())
        {
            var availableIds = sceneLoader.DialogueParser.ConversationsLocID.Keys.ToList();
            if (availableIds.Count > 0)
            {
                int currentIndex = availableIds.IndexOf(_dialogIDProp.stringValue);
                string[] options = new string[availableIds.Count + 1];
                options[0] = "-- Select Dialog ID from CSV --";
                for (int i = 0; i < availableIds.Count; i++)
                {
                    options[i + 1] = availableIds[i];
                }

                int selected = EditorGUILayout.Popup("Pick from CSV", currentIndex + 1, options);
                if (selected > 0 && selected - 1 != currentIndex)
                {
                    _dialogIDProp.stringValue = availableIds[selected - 1];
                }
            }
        }

        DrawProperty(_speakerSpriteProp, "Speaker Sprite (Optional)", "Portrait image displayed when this dialogue plays.");
        DrawProperty(_playOnceProp, "Play Once", "If enabled, this conversation can only be triggered once.");

        EditorGUILayout.Space(4);
        if (GUILayout.Button("Sync This Trigger with CSV", GUILayout.Height(26)))
        {
            serializedObject.ApplyModifiedProperties();
            SyncSingleTrigger(trigger, sceneLoader);
            serializedObject.Update();
        }
        EndCard();

        if (currentMode == (int)DialogTriggerMode.Character)
        {
            BeginCard("Character Interaction Settings", "Direct interaction settings for NPCs and standalone trigger zones.");
            if (_localizedPromptProp != null)
            {
                EditorGUILayout.PropertyField(
                    _localizedPromptProp,
                    new GUIContent("Localized Prompt", "Select a LocalizedString from the table to display on screen when aiming at this object."),
                    true);
            }
            DrawString(_promptMessageProp, "Fallback Prompt Message", "Fallback text displayed on the HUD if no Localized Prompt is assigned.");
            DrawSlider(_conversationDistanceProp, 1f, 25f, "Conversation Distance", "Maximum distance before the dialogue automatically ends.");
            DrawProperty(_triggerOnEnterProp, "Trigger On Enter", "If enabled, automatically starts the dialogue when the player enters the Trigger collider.");

            if (trigger.GetComponent<DialogueCameraLookTrigger>() == null)
            {
                EditorGUILayout.Space(4);
                if (GUILayout.Button("Add Camera Look Trigger Component", GUILayout.Height(24)))
                {
                    var lookTrigger = Undo.AddComponent<DialogueCameraLookTrigger>(trigger.gameObject);
                    lookTrigger.DialogTrigger = trigger;
                    EditorUtility.SetDirty(trigger.gameObject);
                }
            }
            else
            {
                DrawInfoNote("A DialogueCameraLookTrigger component is attached to this object and will handle camera look-at rotation on trigger entry.");
            }

            EndCard();
        }
        else
        {
            BeginCard("Object Mode Behavior", "Attached to an item, note, or puzzle that already has its own IInteractable script.");
            DrawInfoNote("Interaction raycasts and HUD prompts are handled by the object's own script (e.g. Note, PickUpable, PuzzlePickableObject, StitchesPuzzle). Distance cancellation is disabled so thoughts can continue while moving.");
            EndCard();
        }

        serializedObject.ApplyModifiedProperties();
    }

    private static void SyncSingleTrigger(DialogTrigger trigger, DialogLoader loader)
    {
        if (loader == null)
        {
            Debug.LogWarning("[DialogTriggerEditor] No DialogLoader found in the scene to read the CSV.");
            return;
        }

        if (loader.TryGetDialogData(trigger.DialogID?.Trim(), out DialogData data))
        {
            Undo.RecordObject(trigger, "Sync Single DialogTrigger from CSV");
            trigger.SetDialogData(data);
            EditorUtility.SetDirty(trigger);
            Debug.Log($"[DialogTrigger] DialogData synced for '{trigger.name}' (DialogID: '{trigger.DialogID}').", trigger);
        }
        else
        {
            Debug.LogWarning($"[DialogTrigger] DialogID '{trigger.DialogID}' was not found in the CSV.", trigger);
        }
    }
}

/// <summary>
/// Custom Inspector for DialogueCameraLookTrigger.
/// </summary>
[CustomEditor(typeof(DialogueCameraLookTrigger))]
public class DialogueCameraLookTriggerEditor : GameEditorBase
{
    private SerializedProperty _uniqueIdProp;
    private SerializedProperty _dialogTriggerProp;
    private SerializedProperty _lookAtTargetProp;
    private SerializedProperty _targetPositionProp;
    private SerializedProperty _rotationSpeedProp;
    private SerializedProperty _playOnceProp;
    private SerializedProperty _restoreCameraOnDialogueEndProp;

    protected override void OnEnable()
    {
        base.OnEnable();
        _uniqueIdProp = serializedObject.FindProperty("_uniqueId");
        _dialogTriggerProp = serializedObject.FindProperty("_dialogTrigger");
        _lookAtTargetProp = serializedObject.FindProperty("_lookAtTarget");
        _targetPositionProp = serializedObject.FindProperty("_targetPosition");
        _rotationSpeedProp = serializedObject.FindProperty("_rotationSpeed");
        _playOnceProp = serializedObject.FindProperty("_playOnce");
        _restoreCameraOnDialogueEndProp = serializedObject.FindProperty("_restoreCameraOnDialogueEnd");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        DrawHeader("Dialogue Camera Look Trigger", "Trigger Volume with Smooth Camera Turn");

        DialogueCameraLookTrigger comp = (DialogueCameraLookTrigger)target;

        BeginCard("Save System", "Persistent identification to track whether this trigger has already activated across saves.");
        DrawString(_uniqueIdProp, "Unique ID", "Auto-generated unique ID for save game tracking.");
        if (Application.isPlaying)
        {
            EditorGUILayout.LabelField("Has Played", comp.HasPlayed ? "Yes" : "No", EditorStyles.boldLabel);
        }
        EndCard();

        BeginCard("Dialogue Reference", "Associated DialogTrigger that starts when the player enters this trigger volume.");
        DrawReferenceField(_dialogTriggerProp, "Dialog Trigger", "Reference to the DialogTrigger component (auto-detects if on the same GameObject).");
        EndCard();

        BeginCard("Camera Look Target", "Point of interest towards which the player's camera smoothly rotates.");
        DrawProperty(_lookAtTargetProp, "Look At Target (Transform)", "Optional Transform target to look at. Takes priority over Target Position.");
        if (_lookAtTargetProp.objectReferenceValue == null)
        {
            DrawProperty(_targetPositionProp, "Target Position (Fallback)", "World-space target coordinates used when no Transform is assigned.");
        }
        EndCard();

        BeginCard("Rotation & Playback Options", "Configure rotation speed, one-shot behavior, and post-dialogue camera restoration.");
        DrawSlider(_rotationSpeedProp, 10f, 360f, "Rotation Speed (deg/s)", "Angular velocity in degrees per second for the camera look interpolation.");
        DrawProperty(_playOnceProp, "Play Once", "If enabled, only triggers the dialogue and camera turn once.");
        DrawProperty(_restoreCameraOnDialogueEndProp, "Restore Camera On Dialogue End", "If enabled, smoothly returns the camera to its original orientation after the dialogue finishes.");
        EndCard();

        serializedObject.ApplyModifiedProperties();
    }
}

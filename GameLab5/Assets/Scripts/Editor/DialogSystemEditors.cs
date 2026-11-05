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
            DrawString(_promptMessageProp, "Prompt Message", "Prompt text displayed on the HUD when aiming at this character.");
            DrawSlider(_conversationDistanceProp, 1f, 25f, "Conversation Distance", "Maximum distance before the dialogue automatically ends.");
            DrawProperty(_triggerOnEnterProp, "Trigger On Enter", "If enabled, automatically starts the dialogue when the player enters the Trigger collider.");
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

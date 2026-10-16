using UnityEngine;
using UnityEditor;

/// <summary>
/// Editor script for the Note class, providing a custom inspector in the Unity Editor.
/// </summary>
[CustomEditor(typeof(Note))]
public class NoteEditor : GameEditorBase
{
    private SerializedProperty _promptMessageProp;
    private SerializedProperty _noteTextProp;
    private SerializedProperty _tmpTextProp;
    private SerializedProperty _dialogTriggerProp;
    private SerializedProperty _onInteractionStartedEventProp;
    private SerializedProperty _onInteractionExitEventProp;
    private SerializedProperty _transitionDurationProp;
    private SerializedProperty _inspectionRotationProp;

    private bool _eventsFoldout = false;

    protected override void OnEnable()
    {
        base.OnEnable();
        _promptMessageProp = serializedObject.FindProperty("_promptMessage");
        _noteTextProp = serializedObject.FindProperty("_noteText");
        _tmpTextProp = serializedObject.FindProperty("_tmpText");
        _dialogTriggerProp = serializedObject.FindProperty("_dialogTrigger");
        _onInteractionStartedEventProp = serializedObject.FindProperty("OnInteractionStartedEvent");
        _onInteractionExitEventProp = serializedObject.FindProperty("OnInteractionExitEvent");
        _transitionDurationProp = serializedObject.FindProperty("_transitionDuration");
        _inspectionRotationProp = serializedObject.FindProperty("_inspectionRotation");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        DrawHeader("Note", "Interactive Element");

        BeginCard("Note Content", "Parameters for the note text, display, and optional dialogue trigger.");
        DrawString(_promptMessageProp, "Prompt Message", "The interaction prompt displayed when looking at this note (e.g. 'Examine Note').");
        DrawTextBox(_noteTextProp, "Note Text", "The narrative text content written on the note.", minLines: 5);
        DrawReferenceField(_tmpTextProp, "TMP Text Component", "Assign the TextMeshPro component where the note text is displayed.");
        DrawProperty(_dialogTriggerProp, "Dialogue Trigger (Optional)", "Optional DialogTrigger triggered when inspecting this note.");
        EndCard();

        BeginCard("Inspection Settings", "Parameters for examining and viewing the note.");
        DrawSlider(_transitionDurationProp, 0.1f, 3.0f, "Transition Duration", "Duration in seconds for the examination transition.");
        DrawProperty(_inspectionRotationProp, "Inspection Rotation", "Local Euler angles applied to the note relative to the camera socket.");
        EndCard();

        if (BeginFoldoutCard(ref _eventsFoldout, "Events", "Callbacks fired when entering or exiting inspection."))
        {
            DrawEventProperty(_onInteractionStartedEventProp, "On Interaction Started Event");
            DrawEventProperty(_onInteractionExitEventProp, "On Interaction Exit Event");
        }

        EndFoldoutCard();

        if (serializedObject.ApplyModifiedProperties())
        {
            ((Note)target).UpdateNoteText();
        }
    }
}

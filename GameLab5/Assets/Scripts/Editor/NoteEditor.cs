using UnityEngine;
using UnityEditor;

/// <summary>
/// Editor script for the Note class, providing a custom inspector in the Unity Editor.
/// </summary>
[CustomEditor(typeof(Note))]
public class NoteEditor : GameEditorBase
{
    private SerializedProperty _promtMessageProp;
    private SerializedProperty _onInteractionStartedEventProp;
    private SerializedProperty _onInteractionExitEventProp;
    private SerializedProperty _transitionDurationProp;

    private bool _eventsFoldout = false;

    protected override void OnEnable()
    {
        base.OnEnable();
        _promtMessageProp = serializedObject.FindProperty("PromptMessage");
        _onInteractionStartedEventProp = serializedObject.FindProperty("OnInteractionStartedEvent");
        _onInteractionExitEventProp = serializedObject.FindProperty("OnInteractionExitEvent");
        _transitionDurationProp = serializedObject.FindProperty("_transitionDuration");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawHeader("Note", "Interactive Element");

        BeginCard("Inspection Settings", "Parameters for examining and viewing the note.");
        DrawSlider(_transitionDurationProp, 0.1f, 3.0f, "Transition Duration", "Duration in seconds for the examination transition.");
        EndCard();

        if (BeginFoldoutCard(ref _eventsFoldout, "Events", "Callbacks fired when entering or exiting inspection."))
        {
            DrawEventProperty(_onInteractionStartedEventProp, "On Interaction Started Event");
            DrawEventProperty(_onInteractionExitEventProp, "On Interaction Exit Event");
        }

        EndFoldoutCard();

        serializedObject.ApplyModifiedProperties();

    }
}

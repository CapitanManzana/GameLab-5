using UnityEditor;
using UnityEngine;

/// <summary>
/// Custom editor for the InteractableRotator component, following the project's visual design system.
/// </summary>
[CustomEditor(typeof(InteractableRotator))]
public class InteractableRotatorEditor : GameEditorBase
{
    private SerializedProperty _rotationSpeedProp;
    private SerializedProperty _smoothSpeedProp;
    private SerializedProperty _invertXProp;
    private SerializedProperty _invertYProp;
    private SerializedProperty _requireClickToDragProp;
    private SerializedProperty _keepDragWhileHoldingProp;
    private SerializedProperty _hoverLayersProp;

    private SerializedProperty _onHoverEnterProp;
    private SerializedProperty _onHoverExitProp;
    private SerializedProperty _onDragStartProp;
    private SerializedProperty _onDragEndProp;

    private bool _eventsFoldout = false;

    protected override void OnEnable()
    {
        base.OnEnable();
        _rotationSpeedProp = serializedObject.FindProperty("_rotationSpeed");
        _smoothSpeedProp = serializedObject.FindProperty("_smoothSpeed");
        _invertXProp = serializedObject.FindProperty("_invertX");
        _invertYProp = serializedObject.FindProperty("_invertY");
        _requireClickToDragProp = serializedObject.FindProperty("_requireClickToDrag");
        _keepDragWhileHoldingProp = serializedObject.FindProperty("_keepDragWhileHolding");
        _hoverLayersProp = serializedObject.FindProperty("_hoverLayers");

        _onHoverEnterProp = serializedObject.FindProperty("OnHoverEnter");
        _onHoverExitProp = serializedObject.FindProperty("OnHoverExit");
        _onDragStartProp = serializedObject.FindProperty("OnDragStart");
        _onDragEndProp = serializedObject.FindProperty("OnDragEnd");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        DrawHeader("Interactable Rotator", "Inspection System");

        BeginCard("Rotation Physics & Feel", "Configure rotation responsiveness, speed, and axis orientation.");
        DrawSlider(_rotationSpeedProp, 0.05f, 1.0f, "Sensitivity (Speed)", "Controls how fast the object turns relative to mouse movement.");
        DrawSlider(_smoothSpeedProp, 2.0f, 30.0f, "Smoothing Speed", "Interpolation rate. Lower values produce a silkier, heavier feel; higher values are snappier.");
        
        EditorGUILayout.Space(3);
        EditorGUILayout.BeginHorizontal();
        DrawProperty(_invertXProp, "Invert Horizontal (X)");
        DrawProperty(_invertYProp, "Invert Vertical (Y)");
        EditorGUILayout.EndHorizontal();
        EndCard();

        BeginCard("Pointer & Hover Rules", "Settings for cursor interaction and mouse bounds detection.");
        DrawProperty(_requireClickToDragProp, "Require Click To Drag", "If enabled, the user must click and drag over the object to rotate it.");
        DrawProperty(_keepDragWhileHoldingProp, "Keep Drag Outside Bounds", "If enabled, dragging continues smoothly even if the cursor leaves the object edges while holding the mouse button.");
        DrawProperty(_hoverLayersProp, "Hover Layers", "LayerMask used to detect when the mouse is over this object.");
        EndCard();

        if (EditorApplication.isPlaying)
        {
            InteractableRotator rotator = (InteractableRotator)target;
            BeginCard("Live Telemetry");
            DrawLiveStatusRow("Active", rotator.IsEnabled ? "ENABLED" : "IDLE", rotator.IsEnabled ? SuccessGreen : Color.gray);
            DrawLiveStatusRow("Pointer Hovering", rotator.IsHovered ? "YES" : "NO", rotator.IsHovered ? SuccessGreen : Color.gray);
            DrawLiveStatusRow("Dragging", rotator.IsDragging ? "ACTIVE" : "INACTIVE", rotator.IsDragging ? ElectricBlue : Color.gray);
            EndCard();
        }

        if (BeginFoldoutCard(ref _eventsFoldout, "Events", "Optional Callbacks"))
        {
            DrawEventProperty(_onHoverEnterProp, "On mouse enters the object collider.");
            DrawEventProperty(_onHoverExitProp, "On mouse leaves the object collider.");
            DrawEventProperty(_onDragStartProp, "Triggered when rotation drag begins.");
            DrawEventProperty(_onDragEndProp, "Triggered when rotation drag ends.");
        }

        EndFoldoutCard();

        serializedObject.ApplyModifiedProperties();
    }
}

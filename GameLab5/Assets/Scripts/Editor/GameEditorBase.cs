using UnityEngine;
using UnityEditor;

/// <summary>
/// Base class for all custom editors in the project.
/// Provides a unified, modern, and designer-friendly aesthetic specifically tailored
/// for team members without programming experience.
/// </summary>
public abstract class GameEditorBase : Editor
{
    // Base color palette
    protected static readonly Color ElectricBlue = new Color(0.04f, 0.47f, 1.0f, 1.0f);        // Vibrant electric blue (#0A78FF)
    protected static readonly Color ElectricBlueDark = new Color(0.02f, 0.25f, 0.65f, 1.0f);    // Blue border / shadow
    protected static readonly Color ElectricBlueGlow = new Color(0.35f, 0.72f, 1.0f, 1.0f);    // Top glow highlight
    protected static readonly Color CardBackgroundColor = new Color(0.18f, 0.18f, 0.20f, 0.55f); // Card background
    protected static readonly Color CardBorderColor = new Color(0.28f, 0.28f, 0.32f, 0.6f);     // Card border
    protected static readonly Color SuccessGreen = new Color(0.22f, 0.8f, 0.44f, 1.0f);         // Status active green
    protected static readonly Color WarningOrange = new Color(1.0f, 0.65f, 0.15f, 1.0f);        // Alert orange

    // Cached GUI styles
    private GUIStyle _headerTitleStyle;
    private GUIStyle _headerSubtitleStyle;
    private GUIStyle _sectionHeaderStyle;
    private GUIStyle _tabButtonStyle;
    private GUIStyle _activeTabButtonStyle;
    private GUIStyle _cardStyle;

    protected virtual void OnEnable()
    {
        // Override in derived classes to cache SerializedProperties
    }

    /// <summary>
    /// Automatic overload that derives the script title directly from the target component.
    /// </summary>
    protected void DrawElectricBlueHeader()
    {
        string defaultName = target != null ? target.GetType().Name : "SCRIPT";
        DrawElectricBlueHeader(defaultName, null);
    }

    /// <summary>
    /// Draws the mandatory electric blue header at the top, centered,
    /// with the script name in bold uppercase white lettering.
    /// </summary>
    /// <param name="scriptName">Name of the script or component.</param>
    /// <param name="categorySubtitle">Optional category or thematic subtitle.</param>
    protected void DrawElectricBlueHeader(string scriptName, string categorySubtitle = null)
    {
        InitStyles();

        EditorGUILayout.Space(6);

        // Main banner rectangle
        float height = string.IsNullOrEmpty(categorySubtitle) ? 50f : 60f;
        Rect totalRect = EditorGUILayout.GetControlRect(false, height);

        // Add subtle horizontal margin for visual breathing room inside the inspector
        Rect bannerRect = new Rect(totalRect.x + 2, totalRect.y, totalRect.width - 4, totalRect.height);

        // Draw the large electric blue rectangle
        EditorGUI.DrawRect(bannerRect, ElectricBlue);

        // Top glow and bottom shadow for depth and polish
        Rect topGlow = new Rect(bannerRect.x, bannerRect.y, bannerRect.width, 2.5f);
        EditorGUI.DrawRect(topGlow, ElectricBlueGlow);

        Rect bottomShadow = new Rect(bannerRect.x, bannerRect.y + bannerRect.height - 2.5f, bannerRect.width, 2.5f);
        EditorGUI.DrawRect(bottomShadow, ElectricBlueDark);

        // Centered uppercase white typography
        string upperTitle = scriptName.ToUpper();
        if (string.IsNullOrEmpty(categorySubtitle))
        {
            GUI.Label(bannerRect, upperTitle, _headerTitleStyle);
        }
        else
        {
            Rect titleRect = new Rect(bannerRect.x, bannerRect.y + 8, bannerRect.width, 24);
            Rect subtitleRect = new Rect(bannerRect.x, bannerRect.y + 32, bannerRect.width, 18);

            GUI.Label(titleRect, upperTitle, _headerTitleStyle);
            GUI.Label(subtitleRect, categorySubtitle.ToUpper(), _headerSubtitleStyle);
        }

        EditorGUILayout.Space(6);
    }

    /// <summary>
    /// Draws a subtle divider line to visually separate extensive sections.
    /// </summary>
    protected void DrawSeparator()
    {
        EditorGUILayout.Space(4);
        Rect lineRect = EditorGUILayout.GetControlRect(false, 1);
        EditorGUI.DrawRect(lineRect, CardBorderColor);
        EditorGUILayout.Space(4);
    }

    /// <summary>
    /// Draws a modern, intuitive tab navigation bar.
    /// </summary>
    /// <param name="currentTab">Index of the active tab.</param>
    /// <param name="tabLabels">Display labels for each tab.</param>
    protected void DrawTabs(ref int currentTab, string[] tabLabels)
    {
        InitStyles();

        EditorGUILayout.Space(2);
        EditorGUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();

        for (int i = 0; i < tabLabels.Length; i++)
        {
            bool isActive = (currentTab == i);
            GUIStyle style = isActive ? _activeTabButtonStyle : _tabButtonStyle;

            if (GUILayout.Button(tabLabels[i], style, GUILayout.Height(28), GUILayout.MinWidth(80)))
            {
                if (currentTab != i)
                {
                    GUI.FocusControl(null); // Release focus from active input fields when changing tabs
                    currentTab = i;
                }
            }
        }

        GUILayout.FlexibleSpace();
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Space(6);
    }

    /// <summary>
    /// Begins a visual card block to group related parameters together.
    /// </summary>
    /// <param name="title">Section title.</param>
    /// <param name="description">Brief description or guidance for team members.</param>
    protected void BeginCard(string title, string description = null)
    {
        InitStyles();

        EditorGUILayout.BeginVertical(_cardStyle);

        // Section header with vertical accent bar
        EditorGUILayout.BeginHorizontal();
        Rect accentRect = EditorGUILayout.GetControlRect(false, 18, GUILayout.Width(4));
        EditorGUI.DrawRect(accentRect, ElectricBlue);
        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField(title, _sectionHeaderStyle);
        EditorGUILayout.EndHorizontal();

        if (!string.IsNullOrEmpty(description))
        {
            EditorGUILayout.Space(2);
            GUIStyle descStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                wordWrap = true,
                normal = { textColor = new Color(0.75f, 0.75f, 0.78f) }
            };
            EditorGUILayout.LabelField(description, descStyle);
        }

        EditorGUILayout.Space(4);
    }

    /// <summary>
    /// Ends the current card container.
    /// </summary>
    protected void EndCard()
    {
        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(6);
    }

    /// <summary>
    /// Draws a serialized property with an explicit readable label and helpful tooltip.
    /// </summary>
    protected void DrawProperty(SerializedProperty property, string customLabel = null, string tooltip = null)
    {
        if (property == null) return;

        GUIContent content = new GUIContent(
            string.IsNullOrEmpty(customLabel) ? property.displayName : customLabel,
            string.IsNullOrEmpty(tooltip) ? property.tooltip : tooltip
        );

        EditorGUILayout.PropertyField(property, content);
    }

    /// <summary>
    /// Draws a slider with a predefined range, allowing easy tuning without breaking physics.
    /// </summary>
    protected void DrawSlider(SerializedProperty property, float min, float max, string customLabel, string tooltip = null)
    {
        if (property == null) return;

        GUIContent content = new GUIContent(customLabel, tooltip ?? property.tooltip);
        EditorGUILayout.Slider(property, min, max, content);
    }

    /// <summary>
    /// Draws a reference field and displays an alert box if the reference is unassigned.
    /// Helps prevent teammates from forgetting required scene objects or assets.
    /// </summary>
    protected void DrawReferenceField(SerializedProperty property, string customLabel, string warningIfNull)
    {
        if (property == null) return;

        DrawProperty(property, customLabel);

        if (property.objectReferenceValue == null)
        {
            EditorGUILayout.Space(2);
            EditorGUILayout.HelpBox($"⚠️ {warningIfNull}", MessageType.Warning);
        }
    }

    /// <summary>
    /// Draws an informative box to provide contextual guidance on a section.
    /// </summary>
    protected void DrawInfoNote(string message)
    {
        EditorGUILayout.HelpBox(message, MessageType.Info);
    }

    /// <summary>
    /// Draws a live telemetry row in Play Mode with color-coded status indicators.
    /// </summary>
    protected void DrawLiveStatusRow(string label, string value, Color statusColor)
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField(label, GUILayout.Width(150));

        GUIStyle tagStyle = new GUIStyle(EditorStyles.boldLabel)
        {
            normal = { textColor = statusColor }
        };
        EditorGUILayout.LabelField(value, tagStyle);
        EditorGUILayout.EndHorizontal();
    }

    /// <summary>
    /// Initializes and caches all GUIStyles for optimal performance.
    /// </summary>
    private void InitStyles()
    {
        if (_headerTitleStyle == null)
        {
            _headerTitleStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
        }

        if (_headerSubtitleStyle == null)
        {
            _headerSubtitleStyle = new GUIStyle(EditorStyles.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.85f, 0.93f, 1.0f, 0.9f) }
            };
        }

        if (_sectionHeaderStyle == null)
        {
            _sectionHeaderStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.95f, 0.95f, 0.98f) }
            };
        }

        if (_tabButtonStyle == null)
        {
            _tabButtonStyle = new GUIStyle(EditorStyles.miniButton)
            {
                fontSize = 11,
                fontStyle = FontStyle.Normal,
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(10, 10, 6, 6)
            };
        }

        if (_activeTabButtonStyle == null)
        {
            _activeTabButtonStyle = new GUIStyle(EditorStyles.miniButtonMid)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(10, 10, 6, 6),
                normal = { textColor = ElectricBlue }
            };
        }

        if (_cardStyle == null)
        {
            _cardStyle = new GUIStyle(EditorStyles.helpBox)
            {
                padding = new RectOffset(12, 12, 10, 10),
                margin = new RectOffset(4, 4, 4, 4)
            };
        }
    }
}

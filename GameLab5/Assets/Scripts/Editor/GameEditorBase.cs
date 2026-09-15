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
    private GUIStyle _foldoutHeaderStyle;
    private GUIStyle _tabButtonStyle;
    private GUIStyle _activeTabButtonStyle;
    private GUIStyle _cardStyle;
    private GUIStyle _textAreaStyle;
    private GUIStyle _charCountStyle;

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
        DrawHeader(defaultName, null);
    }

    /// <summary>
    /// Explicit overload of DrawElectricBlueHeader matching DrawHeader.
    /// </summary>
    protected void DrawElectricBlueHeader(string scriptName, string categorySubtitle = null)
    {
        DrawHeader(scriptName, categorySubtitle);
    }

    /// <summary>
    /// Draws the blue header at the top, centered,
    /// with the script name in bold uppercase white lettering.
    /// </summary>
    /// <param name="scriptName">Name of the script or component.</param>
    /// <param name="categorySubtitle">Optional category or thematic subtitle.</param>
    protected void DrawHeader(string scriptName, string categorySubtitle = null)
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
        //EditorGUILayout.Space(4);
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
    /// Begins a foldout card container with GUIContent (supporting icons and tooltips).
    /// Displays a prominent foldout arrow indicator and accent bar.
    /// Usage:
    /// <code>
    /// if (BeginFoldoutCard(ref _isExpanded, "Section Title", "Optional description"))
    /// {
    ///     // Draw foldout content
    /// }
    /// EndFoldoutCard();
    /// </code>
    /// </summary>
    /// <param name="isExpanded">Reference to the boolean tracking expanded state.</param>
    /// <param name="content">GUIContent for the header title and optional icon/tooltip.</param>
    /// <param name="description">Optional description displayed when expanded.</param>
    /// <returns>True if the card is expanded and its body should be rendered.</returns>
    protected bool BeginFoldoutCard(ref bool isExpanded, GUIContent content, string description = null)
    {
        InitStyles();

        EditorGUILayout.BeginVertical(_cardStyle);

        EditorGUILayout.BeginHorizontal();

        // Accent bar on the left indicating active/expanded state
        Rect accentRect = EditorGUILayout.GetControlRect(false, 18, GUILayout.Width(4));
        EditorGUI.DrawRect(accentRect, isExpanded ? ElectricBlue : CardBorderColor);
        EditorGUILayout.Space(1);

        // Native foldout with arrow and title
        bool newState = EditorGUILayout.Foldout(isExpanded, content, true, _foldoutHeaderStyle);
        if (newState != isExpanded)
        {
            isExpanded = newState;
            GUI.FocusControl(null);
        }

        EditorGUILayout.EndHorizontal();

        // Add link cursor over the header row to indicate interactivity
        Rect headerRect = GUILayoutUtility.GetLastRect();
        EditorGUIUtility.AddCursorRect(headerRect, MouseCursor.Link);

        if (!isExpanded)
        {
            return false;
        }

        if (!string.IsNullOrEmpty(description))
        {
            EditorGUILayout.Space(3);
            GUIStyle descStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                wordWrap = true,
                normal = { textColor = new Color(0.75f, 0.75f, 0.78f) }
            };
            EditorGUILayout.LabelField(description, descStyle);
        }

        EditorGUILayout.Space(4);
        return true;
    }

    /// <summary>
    /// Begins a foldout card container that can be expanded or collapsed.
    /// Displays a prominent foldout arrow indicator and accent bar.
    /// Usage:
    /// <code>
    /// if (BeginFoldoutCard(ref _isExpanded, "Section Title", "Optional description"))
    /// {
    ///     // Draw foldout content
    /// }
    /// EndFoldoutCard();
    /// </code>
    /// </summary>
    /// <param name="isExpanded">Reference to the boolean tracking expanded state.</param>
    /// <param name="title">Header title.</param>
    /// <param name="description">Optional description displayed when expanded.</param>
    /// <returns>True if the card is expanded and its body should be rendered.</returns>
    protected bool BeginFoldoutCard(ref bool isExpanded, string title, string description = null)
    {
        return BeginFoldoutCard(ref isExpanded, new GUIContent(title), description);
    }

    /// <summary>
    /// Begins a foldout card container with an out parameter for the new expanded state.
    /// </summary>
    protected bool BeginFoldoutCard(bool isExpanded, out bool newExpandedState, string title, string description = null)
    {
        newExpandedState = isExpanded;
        return BeginFoldoutCard(ref newExpandedState, title, description);
    }

    /// <summary>
    /// Closes the foldout card container. Always call this after the if (BeginFoldoutCard(...)) block.
    /// </summary>
    protected void EndFoldoutCard()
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
    /// Draws a single-line text input field for simple strings with full serialization and Undo/Redo support.
    /// </summary>
    /// <param name="property">The SerializedProperty to bind.</param>
    /// <param name="customLabel">Optional custom label.</param>
    /// <param name="tooltip">Optional tooltip text.</param>
    protected void DrawString(SerializedProperty property, string customLabel = null, string tooltip = null)
    {
        if (property == null) return;

        GUIContent content = new GUIContent(
            string.IsNullOrEmpty(customLabel) ? property.displayName : customLabel,
            string.IsNullOrEmpty(tooltip) ? property.tooltip : tooltip
        );

        EditorGUI.BeginChangeCheck();
        string currentVal = property.stringValue ?? string.Empty;
        string newVal = EditorGUILayout.TextField(content, currentVal);
        if (EditorGUI.EndChangeCheck())
        {
            property.stringValue = newVal;
        }
    }

    /// <summary>
    /// Alias for DrawString. Draws a single-line text input field for simple strings.
    /// </summary>
    protected void DrawTextField(SerializedProperty property, string customLabel = null, string tooltip = null)
    {
        DrawString(property, customLabel, tooltip);
    }

    /// <summary>
    /// Draws an expansive multi-line text box for long strings, dialogue, notes, or narrative content.
    /// Includes a label, live character count badge, word wrapping, and full serialization support.
    /// </summary>
    /// <param name="property">The SerializedProperty to bind.</param>
    /// <param name="customLabel">Optional custom label.</param>
    /// <param name="tooltip">Optional tooltip text.</param>
    /// <param name="minLines">Minimum number of text lines for height sizing.</param>
    protected void DrawTextBox(SerializedProperty property, string customLabel = null, string tooltip = null, int minLines = 4)
    {
        if (property == null) return;

        InitStyles();

        string labelText = string.IsNullOrEmpty(customLabel) ? property.displayName : customLabel;
        string currentVal = property.stringValue ?? string.Empty;

        // Header row with label and live character counter
        GUIStyle charStyle = _charCountStyle ?? EditorStyles.miniLabel;
        GUIStyle areaStyle = _textAreaStyle ?? EditorStyles.textArea;

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField(new GUIContent(labelText, tooltip ?? property.tooltip), EditorStyles.boldLabel);
        EditorGUILayout.LabelField($"{currentVal.Length} chars", charStyle, GUILayout.Width(70));
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(2);

        // Multiline text area
        float targetHeight = Mathf.Max(50f, minLines * 18f);
        EditorGUI.BeginChangeCheck();
        string newVal = EditorGUILayout.TextArea(currentVal, areaStyle, GUILayout.MinHeight(targetHeight));
        if (EditorGUI.EndChangeCheck())
        {
            property.stringValue = newVal;
        }

        EditorGUILayout.Space(4);
    }

    /// <summary>
    /// Alias for DrawTextBox. Draws an expansive multi-line text box for long strings.
    /// </summary>
    protected void DrawTextArea(SerializedProperty property, string customLabel = null, string tooltip = null, int minLines = 4)
    {
        DrawTextBox(property, customLabel, tooltip, minLines);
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
            EditorGUILayout.HelpBox($"{warningIfNull}", MessageType.Warning);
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

    protected void DrawEventProperty(SerializedProperty eventProperty, string customLabel = null, string tooltip = null)
    {
        if (eventProperty == null) return;

        SerializedProperty persistentCalls = eventProperty.FindPropertyRelative("m_PersistentCalls.m_Calls");
        int listenerCount = persistentCalls != null ? persistentCalls.arraySize : 0;
        bool hasListeners = listenerCount > 0;

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);

        EditorGUILayout.BeginHorizontal();

        string labelText = string.IsNullOrEmpty(customLabel) ? eventProperty.displayName : customLabel;
        GUIContent headerContent = new GUIContent($"{labelText}", tooltip ?? eventProperty.tooltip);
        EditorGUILayout.LabelField(headerContent, EditorStyles.boldLabel);

        GUIStyle tagStyle = new GUIStyle(EditorStyles.miniLabel)
        {
            alignment = TextAnchor.MiddleRight,
            fontStyle = FontStyle.Bold,
            normal = { textColor = hasListeners ? SuccessGreen : new Color(0.6f, 0.6f, 0.6f) }
        };

        string statusText = hasListeners ? $"({listenerCount} listener{(listenerCount > 1 ? "s" : "")})" : "(Empty)";
        EditorGUILayout.LabelField(statusText, tagStyle, GUILayout.Width(90));

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(2);

        EditorGUILayout.PropertyField(eventProperty, GUIContent.none);

        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(4);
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

        if (_foldoutHeaderStyle == null)
        {
            _foldoutHeaderStyle = new GUIStyle(EditorStyles.foldout)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.95f, 0.95f, 0.98f) },
                onNormal = { textColor = new Color(0.95f, 0.95f, 0.98f) },
                focused = { textColor = new Color(0.95f, 0.95f, 0.98f) },
                onFocused = { textColor = new Color(0.95f, 0.95f, 0.98f) },
                hover = { textColor = Color.white },
                onHover = { textColor = Color.white },
                active = { textColor = ElectricBlue },
                onActive = { textColor = ElectricBlue }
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

        if (_textAreaStyle == null)
        {
            _textAreaStyle = new GUIStyle(EditorStyles.textArea)
            {
                wordWrap = true,
                padding = new RectOffset(6, 6, 6, 6),
                fontSize = 12
            };
        }

        if (_charCountStyle == null)
        {
            _charCountStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.MiddleRight,
                normal = { textColor = new Color(0.6f, 0.6f, 0.6f) }
            };
        }
    }
}

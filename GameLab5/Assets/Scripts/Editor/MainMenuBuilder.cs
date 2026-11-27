using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;

public static class MainMenuBuilder
{
    [MenuItem("Tools/Build Main Menu and Update Pause Menu")]
    public static void BuildAll()
    {
        BuildMainMenuPrefab();
        CreateMainMenuScene();
        UpdateEscapeMenuPrefab();
        UpdateBuildSettings();
    }

    public static LocalizeStringEvent AttachLocalizeStringEvent(GameObject targetGo, string tableName, string entryKey)
    {
        var tmp = targetGo.GetComponent<TMP_Text>();
        if (tmp == null) return null;

        var lse = targetGo.GetComponent<LocalizeStringEvent>();
        if (lse == null)
        {
            lse = targetGo.AddComponent<LocalizeStringEvent>();
        }

        lse.StringReference.SetReference(tableName, entryKey);

        while (lse.OnUpdateString.GetPersistentEventCount() > 0)
        {
            UnityEditor.Events.UnityEventTools.RemovePersistentListener(lse.OnUpdateString, 0);
        }

        var method = typeof(TMP_Text).GetProperty("text").GetSetMethod();
        var action = (UnityEngine.Events.UnityAction<string>)System.Delegate.CreateDelegate(typeof(UnityEngine.Events.UnityAction<string>), tmp, method);
        UnityEditor.Events.UnityEventTools.AddPersistentListener(lse.OnUpdateString, action);

        return lse;
    }

    public static string BuildMainMenuPrefab()
    {
        var root = new GameObject("MainMenu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Packages/com.unity.ugui/Runtime/TMP Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (fontAsset == null)
        {
            var fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            if (fonts != null && fonts.Length > 0) fontAsset = fonts[0];
        }

        // 1. Background
        var bgGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bgGo.transform.SetParent(root.transform, false);
        var bgRect = bgGo.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;
        var bgImg = bgGo.GetComponent<Image>();
        bgImg.color = new Color(0.05f, 0.07f, 0.11f, 0.98f);

        // 2. Container
        var containerGo = new GameObject("Container", typeof(RectTransform), typeof(Image));
        containerGo.transform.SetParent(root.transform, false);
        var containerRect = containerGo.GetComponent<RectTransform>();
        containerRect.anchorMin = new Vector2(0.5f, 0.5f);
        containerRect.anchorMax = new Vector2(0.5f, 0.5f);
        containerRect.sizeDelta = new Vector2(1300, 750);
        var containerCard = containerGo.GetComponent<Image>();
        containerCard.color = new Color(0.10f, 0.13f, 0.18f, 0.95f);

        // Title
        var titleGo = new GameObject("Txt_Title", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleGo.transform.SetParent(containerGo.transform, false);
        var titleRect = titleGo.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0, 1);
        titleRect.anchorMax = new Vector2(1, 1);
        titleRect.pivot = new Vector2(0.5f, 1);
        titleRect.anchoredPosition = new Vector2(0, -35);
        titleRect.sizeDelta = new Vector2(-80, 60);
        var titleText = titleGo.GetComponent<TextMeshProUGUI>();
        titleText.text = "GAME LAB 5";
        titleText.font = fontAsset;
        titleText.fontSize = 48;
        titleText.fontStyle = FontStyles.Bold;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = new Color(0.95f, 0.95f, 0.98f, 1f);
        AttachLocalizeStringEvent(titleGo, "UI", "ui.menu.title");

        // Divider
        var dividerGo = new GameObject("Divider", typeof(RectTransform), typeof(Image));
        dividerGo.transform.SetParent(containerGo.transform, false);
        var divRect = dividerGo.GetComponent<RectTransform>();
        divRect.anchorMin = new Vector2(0, 1);
        divRect.anchorMax = new Vector2(1, 1);
        divRect.anchoredPosition = new Vector2(0, -110);
        divRect.sizeDelta = new Vector2(-80, 2);
        var divImg = dividerGo.GetComponent<Image>();
        divImg.color = new Color(0.25f, 0.32f, 0.42f, 0.6f);

        // Helper for button creation
        GameObject CreateButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color btnColor, string locKey = null)
        {
            var bGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            bGo.transform.SetParent(parent, false);
            var r = bGo.GetComponent<RectTransform>();
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            var img = bGo.GetComponent<Image>();
            img.color = btnColor;
            var btn = bGo.GetComponent<Button>();
            var cb = btn.colors;
            cb.normalColor = btnColor;
            cb.highlightedColor = btnColor * 1.35f;
            cb.pressedColor = btnColor * 0.75f;
            cb.disabledColor = new Color(0.15f, 0.17f, 0.20f, 0.4f);
            btn.colors = cb;

            var txtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(bGo.transform, false);
            var tr = txtGo.GetComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.sizeDelta = Vector2.zero;
            var t = txtGo.GetComponent<TextMeshProUGUI>();
            t.text = label;
            t.font = fontAsset;
            t.fontSize = 18;
            t.fontStyle = FontStyles.Bold;
            t.alignment = TextAlignmentOptions.Center;
            t.color = Color.white;

            if (!string.IsNullOrEmpty(locKey))
            {
                AttachLocalizeStringEvent(txtGo, "UI", locKey);
            }

            return bGo;
        }

        // Left Column (Actions & Language)
        var leftColGo = new GameObject("LeftColumn", typeof(RectTransform));
        leftColGo.transform.SetParent(containerGo.transform, false);
        var leftRect = leftColGo.GetComponent<RectTransform>();
        leftRect.anchorMin = new Vector2(0, 0);
        leftRect.anchorMax = new Vector2(0.38f, 1);
        leftRect.offsetMin = new Vector2(50, 40);
        leftRect.offsetMax = new Vector2(-20, -130);

        // Start Game button
        var startBtn = CreateButton(leftColGo.transform, "Btn_StartGame", "START GAME", new Vector2(0, 160), new Vector2(360, 64), new Color(0.18f, 0.40f, 0.65f, 1f), "ui.menu.new_game");
        startBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0.5f, 0.5f);
        startBtn.GetComponent<RectTransform>().anchorMax = new Vector2(0.5f, 0.5f);

        // Language Selector
        var langGo = new GameObject("LanguageSelector", typeof(RectTransform));
        langGo.transform.SetParent(leftColGo.transform, false);
        var langRect = langGo.GetComponent<RectTransform>();
        langRect.anchorMin = new Vector2(0.5f, 0.5f);
        langRect.anchorMax = new Vector2(0.5f, 0.5f);
        langRect.anchoredPosition = new Vector2(0, 30);
        langRect.sizeDelta = new Vector2(360, 100);

        var langHeaderGo = new GameObject("Txt_LanguageHeader", typeof(RectTransform), typeof(TextMeshProUGUI));
        langHeaderGo.transform.SetParent(langGo.transform, false);
        var lhRect = langHeaderGo.GetComponent<RectTransform>();
        lhRect.anchorMin = new Vector2(0, 1);
        lhRect.anchorMax = new Vector2(1, 1);
        lhRect.anchoredPosition = new Vector2(0, -12);
        lhRect.sizeDelta = new Vector2(0, 26);
        var lhText = langHeaderGo.GetComponent<TextMeshProUGUI>();
        lhText.text = "LANGUAGE";
        lhText.font = fontAsset;
        lhText.fontSize = 15;
        lhText.alignment = TextAlignmentOptions.Center;
        lhText.color = new Color(0.70f, 0.75f, 0.85f, 0.9f);
        AttachLocalizeStringEvent(langHeaderGo, "UI", "ui.pause.language");

        var langRowGo = new GameObject("Row", typeof(RectTransform));
        langRowGo.transform.SetParent(langGo.transform, false);
        var lrRect = langRowGo.GetComponent<RectTransform>();
        lrRect.anchorMin = new Vector2(0.5f, 0);
        lrRect.anchorMax = new Vector2(0.5f, 0);
        lrRect.anchoredPosition = new Vector2(0, 24);
        lrRect.sizeDelta = new Vector2(360, 48);

        CreateButton(langRowGo.transform, "Btn_PrevLanguage", "<", new Vector2(-155, 0), new Vector2(44, 44), new Color(0.20f, 0.25f, 0.33f, 1f));
        CreateButton(langRowGo.transform, "Btn_CurrentLanguage", "Español", new Vector2(0, 0), new Vector2(245, 44), new Color(0.16f, 0.21f, 0.28f, 1f));
        CreateButton(langRowGo.transform, "Btn_NextLanguage", ">", new Vector2(155, 0), new Vector2(44, 44), new Color(0.20f, 0.25f, 0.33f, 1f));

        // Quit button
        var quitBtn = CreateButton(leftColGo.transform, "Btn_Quit", "QUIT GAME", new Vector2(0, -100), new Vector2(360, 56), new Color(0.35f, 0.16f, 0.18f, 1f), "ui.menu.quit");
        quitBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0.5f, 0.5f);
        quitBtn.GetComponent<RectTransform>().anchorMax = new Vector2(0.5f, 0.5f);

        // Right Column (Slots)
        var rightColGo = new GameObject("RightColumn_Slots", typeof(RectTransform));
        rightColGo.transform.SetParent(containerGo.transform, false);
        var rightRect = rightColGo.GetComponent<RectTransform>();
        rightRect.anchorMin = new Vector2(0.38f, 0);
        rightRect.anchorMax = new Vector2(1f, 1);
        rightRect.offsetMin = new Vector2(20, 40);
        rightRect.offsetMax = new Vector2(-50, -130);

        // Slots Header
        var slotsHGo = new GameObject("Txt_SlotsHeader", typeof(RectTransform), typeof(TextMeshProUGUI));
        slotsHGo.transform.SetParent(rightColGo.transform, false);
        var shRect = slotsHGo.GetComponent<RectTransform>();
        shRect.anchorMin = new Vector2(0, 1);
        shRect.anchorMax = new Vector2(1, 1);
        shRect.anchoredPosition = new Vector2(0, -12);
        shRect.sizeDelta = new Vector2(0, 30);
        var shText = slotsHGo.GetComponent<TextMeshProUGUI>();
        shText.text = "SAVE SLOTS";
        shText.font = fontAsset;
        shText.fontSize = 20;
        shText.fontStyle = FontStyles.Bold;
        shText.alignment = TextAlignmentOptions.Left;
        shText.color = new Color(0.85f, 0.88f, 0.94f, 1f);
        AttachLocalizeStringEvent(slotsHGo, "UI", "ui.menu.slots_title");

        // 3 Slots
        float slotStartY = -55f;
        float slotHeight = 135f;
        float slotGap = 16f;

        for (int i = 1; i <= 3; i++)
        {
            var slotGo = new GameObject($"Slot_{i}", typeof(RectTransform), typeof(Image));
            slotGo.transform.SetParent(rightColGo.transform, false);
            var sr = slotGo.GetComponent<RectTransform>();
            sr.anchorMin = new Vector2(0, 1);
            sr.anchorMax = new Vector2(1, 1);
            sr.anchoredPosition = new Vector2(0, slotStartY - (i - 1) * (slotHeight + slotGap));
            sr.sizeDelta = new Vector2(0, slotHeight);
            sr.pivot = new Vector2(0.5f, 1);
            var sImg = slotGo.GetComponent<Image>();
            sImg.color = new Color(0.14f, 0.17f, 0.23f, 0.85f);

            // Title
            var sTitle = new GameObject($"Txt_Slot{i}_Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            sTitle.transform.SetParent(slotGo.transform, false);
            var str = sTitle.GetComponent<RectTransform>();
            str.anchorMin = new Vector2(0, 1);
            str.anchorMax = new Vector2(1, 1);
            str.pivot = new Vector2(0, 1);
            str.anchoredPosition = new Vector2(20, -14);
            str.sizeDelta = new Vector2(-40, 26);
            var st = sTitle.GetComponent<TextMeshProUGUI>();
            st.text = $"SLOT {i}";
            st.font = fontAsset;
            st.fontSize = 20;
            st.fontStyle = FontStyles.Bold;
            st.color = Color.white;
            st.raycastTarget = false;

            // Status
            var sStatus = new GameObject($"Txt_Slot{i}_Status", typeof(RectTransform), typeof(TextMeshProUGUI));
            sStatus.transform.SetParent(slotGo.transform, false);
            var sstr = sStatus.GetComponent<RectTransform>();
            sstr.anchorMin = new Vector2(0, 0);
            sstr.anchorMax = new Vector2(0.52f, 1);
            sstr.offsetMin = new Vector2(20, 12);
            sstr.offsetMax = new Vector2(0, -44);
            var sst = sStatus.GetComponent<TextMeshProUGUI>();
            sst.text = "<color=#777777>Empty Slot</color>";
            sst.font = fontAsset;
            sst.fontSize = 15;
            sst.color = new Color(0.70f, 0.75f, 0.82f, 1f);
            sst.raycastTarget = false;

            // Actions container inside slot
            var sActions = new GameObject("Actions", typeof(RectTransform));
            sActions.transform.SetParent(slotGo.transform, false);
            var saRect = sActions.GetComponent<RectTransform>();
            saRect.anchorMin = new Vector2(0.52f, 0);
            saRect.anchorMax = new Vector2(1f, 1);
            saRect.offsetMin = new Vector2(0, 10);
            saRect.offsetMax = new Vector2(-15, -10);

            // Load button
            var loadB = CreateButton(sActions.transform, $"Btn_Load_Slot{i}", "LOAD", new Vector2(-175, 0), new Vector2(130, 48), new Color(0.18f, 0.40f, 0.28f, 1f), "ui.pause.load");
            loadB.GetComponent<RectTransform>().anchorMin = new Vector2(1, 0.5f);
            loadB.GetComponent<RectTransform>().anchorMax = new Vector2(1, 0.5f);

            // New Game on Slot button
            var newB = CreateButton(sActions.transform, $"Btn_New_Slot{i}", "NEW", new Vector2(-100, 0), new Vector2(180, 48), new Color(0.18f, 0.30f, 0.45f, 1f), "ui.menu.new_game");
            newB.GetComponent<RectTransform>().anchorMin = new Vector2(1, 0.5f);
            newB.GetComponent<RectTransform>().anchorMax = new Vector2(1, 0.5f);

            // Delete button
            var delB = CreateButton(sActions.transform, $"Btn_Del_Slot{i}", "DELETE", new Vector2(-50, 0), new Vector2(95, 48), new Color(0.40f, 0.16f, 0.18f, 1f), "ui.menu.delete");
            delB.GetComponent<RectTransform>().anchorMin = new Vector2(1, 0.5f);
            delB.GetComponent<RectTransform>().anchorMax = new Vector2(1, 0.5f);
        }

        var controller = root.AddComponent<MainMenuController>();

        // Instantiate existing Fader prefab as child of MainMenu (Canvas)
        var faderPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Fader.prefab");
        if (faderPrefab != null)
        {
            var faderInst = PrefabUtility.InstantiatePrefab(faderPrefab, root.transform) as GameObject;
            faderInst.name = "Fader";
            faderInst.transform.SetAsLastSibling();
            var fRect = faderInst.GetComponent<RectTransform>();
            if (fRect != null)
            {
                fRect.anchorMin = Vector2.zero;
                fRect.anchorMax = Vector2.one;
                fRect.offsetMin = Vector2.zero;
                fRect.offsetMax = Vector2.zero;
            }

            var faderField = typeof(MainMenuController).GetField("_fader", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (faderField != null)
            {
                faderField.SetValue(controller, faderInst.GetComponent<Fader>());
            }
        }

        // Configure Btn_StartGame persistent UnityEvent directly in the Inspector
        var startButton = startBtn.GetComponent<Button>();
        if (startButton != null)
        {
            while (startButton.onClick.GetPersistentEventCount() > 0)
            {
                UnityEditor.Events.UnityEventTools.RemovePersistentListener(startButton.onClick, 0);
            }
            UnityEditor.Events.UnityEventTools.AddPersistentListener(startButton.onClick, controller.StartGame);
        }

        string prefabPath = "Assets/Prefabs/UI/MainMenu.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);

        return $"Successfully created {prefabPath}!";
    }

    public static string CreateMainMenuScene()
    {
        string scenePath = "Assets/Scenes/MainMenu.unity";
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Camera
        var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        var cam = camGo.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.04f, 0.05f, 0.08f, 1f);

        // EventSystem
        var esGo = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));

        // Instantiate MainMenu prefab (includes Fader.prefab and Inspector-wired StartGame UnityEvent)
        var mainMenuPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/MainMenu.prefab");
        if (mainMenuPrefab != null)
        {
            var menuInst = PrefabUtility.InstantiatePrefab(mainMenuPrefab) as GameObject;
            menuInst.name = "MainMenu";
        }

        EditorSceneManager.SaveScene(scene, scenePath);
        return $"Successfully created {scenePath}!";
    }

    public static string UpdateEscapeMenuPrefab()
    {
        string prefabPath = "Assets/Prefabs/UI/EscapeMenu.prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null) return "EscapeMenu.prefab not found";

        var root = PrefabUtility.InstantiatePrefab(prefab) as GameObject;

        var fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Packages/com.unity.ugui/Runtime/TMP Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (fontAsset == null)
        {
            var fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            if (fonts != null && fonts.Length > 0) fontAsset = fonts[0];
        }

        // Adjust Container size for clean, compact pause menu
        var container = root.transform.Find("Container");
        if (container != null)
        {
            var cr = container.GetComponent<RectTransform>();
            cr.sizeDelta = new Vector2(600, 680);

            // Title LocalizeStringEvent
            var title = container.Find("Txt_Title");
            if (title != null)
            {
                AttachLocalizeStringEvent(title.gameObject, "UI", "ui.pause.title");
            }

            // Subtitle / Active Slot Info
            var slotInfo = container.Find("Txt_ActiveSlotInfo");
            if (slotInfo == null)
            {
                var sGo = new GameObject("Txt_ActiveSlotInfo", typeof(RectTransform), typeof(TextMeshProUGUI));
                sGo.transform.SetParent(container, false);
                slotInfo = sGo.transform;
            }
            var sir = slotInfo.GetComponent<RectTransform>();
            sir.anchorMin = new Vector2(0, 1);
            sir.anchorMax = new Vector2(1, 1);
            sir.anchoredPosition = new Vector2(0, -90);
            sir.sizeDelta = new Vector2(-60, 26);
            var sit = slotInfo.GetComponent<TextMeshProUGUI>();
            sit.text = "Active Slot: 1";
            sit.font = fontAsset;
            sit.fontSize = 15;
            sit.alignment = TextAlignmentOptions.Center;
            sit.color = new Color(0.70f, 0.75f, 0.85f, 0.9f);

            // Feedback Text ("¡Partida Guardada!")
            var feedback = container.Find("Txt_SaveFeedback");
            if (feedback == null)
            {
                var fGo = new GameObject("Txt_SaveFeedback", typeof(RectTransform), typeof(TextMeshProUGUI));
                fGo.transform.SetParent(container, false);
                feedback = fGo.transform;
            }
            var fbr = feedback.GetComponent<RectTransform>();
            fbr.anchorMin = new Vector2(0, 1);
            fbr.anchorMax = new Vector2(1, 1);
            fbr.anchoredPosition = new Vector2(0, -118);
            fbr.sizeDelta = new Vector2(-60, 24);
            var fbt = feedback.GetComponent<TextMeshProUGUI>();
            fbt.text = "Game Saved!";
            fbt.font = fontAsset;
            fbt.fontSize = 15;
            fbt.fontStyle = FontStyles.Bold;
            fbt.alignment = TextAlignmentOptions.Center;
            fbt.color = new Color(0.35f, 0.85f, 0.45f, 1f);
            AttachLocalizeStringEvent(feedback.gameObject, "UI", "ui.pause.saved_feedback");
            feedback.gameObject.SetActive(false);

            // Adjust Actions container to center
            var actions = container.Find("LeftColumn_Actions");
            if (actions != null)
            {
                actions.name = "Actions";
            }
            else
            {
                actions = container.Find("Actions");
            }

            if (actions != null)
            {
                var ar = actions.GetComponent<RectTransform>();
                ar.anchorMin = new Vector2(0.5f, 0.5f);
                ar.anchorMax = new Vector2(0.5f, 0.5f);
                ar.pivot = new Vector2(0.5f, 0.5f);
                ar.anchoredPosition = new Vector2(0, -20);
                ar.sizeDelta = new Vector2(460, 440);

                // Helper for buttons
                GameObject SetupPauseButton(string name, string label, Vector2 pos, Vector2 size, Color color, string locKey = null)
                {
                    Transform t = actions.Find(name);
                    GameObject go;
                    if (t == null)
                    {
                        go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
                        go.transform.SetParent(actions, false);
                    }
                    else
                    {
                        go = t.gameObject;
                    }
                    var r = go.GetComponent<RectTransform>();
                    r.anchorMin = new Vector2(0.5f, 0.5f);
                    r.anchorMax = new Vector2(0.5f, 0.5f);
                    r.anchoredPosition = pos;
                    r.sizeDelta = size;

                    var img = go.GetComponent<Image>();
                    img.color = color;
                    var btn = go.GetComponent<Button>();
                    var cb = btn.colors;
                    cb.normalColor = color;
                    cb.highlightedColor = color * 1.35f;
                    cb.pressedColor = color * 0.75f;
                    cb.disabledColor = new Color(0.15f, 0.17f, 0.20f, 0.4f);
                    btn.colors = cb;

                    Transform txtT = go.transform.Find("Text");
                    if (txtT == null) txtT = go.transform.GetComponentInChildren<TextMeshProUGUI>()?.transform;
                    if (txtT == null)
                    {
                        var tg = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                        tg.transform.SetParent(go.transform, false);
                        txtT = tg.transform;
                    }
                    var tr = txtT.GetComponent<RectTransform>();
                    tr.anchorMin = Vector2.zero;
                    tr.anchorMax = Vector2.one;
                    tr.sizeDelta = Vector2.zero;
                    var txt = txtT.GetComponent<TextMeshProUGUI>();
                    txt.text = label;
                    txt.font = fontAsset;
                    txt.fontSize = 18;
                    txt.fontStyle = FontStyles.Bold;
                    txt.alignment = TextAlignmentOptions.Center;
                    txt.color = Color.white;

                    if (!string.IsNullOrEmpty(locKey))
                    {
                        AttachLocalizeStringEvent(txtT.gameObject, "UI", locKey);
                    }

                    return go;
                }

                // Buttons: Resume, Save Game, Load Game, Main Menu
                SetupPauseButton("Btn_Resume", "RESUME", new Vector2(0, 160), new Vector2(420, 56), new Color(0.18f, 0.40f, 0.65f, 1f), "ui.pause.resume");
                SetupPauseButton("Btn_SaveGame", "SAVE GAME", new Vector2(0, 95), new Vector2(420, 56), new Color(0.18f, 0.45f, 0.30f, 1f), "ui.pause.save_game");
                SetupPauseButton("Btn_LoadGame", "LOAD GAME", new Vector2(0, 30), new Vector2(420, 56), new Color(0.20f, 0.28f, 0.42f, 1f), "ui.pause.load_game");
                SetupPauseButton("Btn_MainMenu", "MAIN MENU", new Vector2(0, -35), new Vector2(420, 56), new Color(0.35f, 0.18f, 0.22f, 1f), "ui.pause.main_menu");

                // Hide restart button if present
                var restartT = actions.Find("Btn_RestartNoSave");
                if (restartT != null) restartT.gameObject.SetActive(false);

                // Language selector
                var langT = actions.Find("LanguageSelector");
                if (langT != null)
                {
                    var lr = langT.GetComponent<RectTransform>();
                    lr.anchoredPosition = new Vector2(0, -145);
                    lr.sizeDelta = new Vector2(420, 90);

                    var lh = langT.Find("Txt_LanguageHeader");
                    if (lh != null)
                    {
                        AttachLocalizeStringEvent(lh.gameObject, "UI", "ui.pause.language");
                    }
                }
            }

            // Hide the old RightColumn_Slots so pause menu is clean and uncluttered!
            var slotsCol = container.Find("RightColumn_Slots");
            if (slotsCol != null)
            {
                slotsCol.gameObject.SetActive(false);
            }
        }

        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);

        return $"Successfully updated {prefabPath}!";
    }

    public static string UpdateBuildSettings()
    {
        string[] desiredOrder = new string[]
        {
            "Assets/Scenes/Demoscenes/CutSceneIntroDemo.unity",
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/Dormitory/DormitoryV2.unity",
            "Assets/Scenes/Gamescenes/PunishmentRoom.unity",
            "Assets/Scenes/Classroom/ClassroomV2.unity",
            "Assets/Scenes/BookLevelSelector.unity",
            "Assets/Scenes/EndScene.unity"
        };

        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>();
        foreach (string p in desiredOrder)
        {
            if (p != "Assets/Scenes/EndScene.unity" || System.IO.File.Exists(p))
            {
                list.Add(new EditorBuildSettingsScene(p, true));
            }
        }

        EditorBuildSettings.scenes = list.ToArray();
        return "Build Settings updated (0: CutSceneIntroDemo, 1: MainMenu, 2: DormitoryV2, 3: PunishmentRoom, 4: ClassroomV2, 5: BookLevelSelector, 6: EndScene if created).";
    }
}

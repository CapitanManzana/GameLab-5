using System.Collections.Generic;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

/// <summary>
/// Custom Inspector and automated scene/prefab builder for <see cref="SamiNotePuzzle"/>.
/// Populates Unity Localization tables ('UI' and 'Dialogs') and constructs the complete
/// 3D Note + CinemachineCamera + DOTween UI hierarchy with the floating 3-option Sámi word bar.
/// </summary>
[CustomEditor(typeof(SamiNotePuzzle))]
public class SamiNotePuzzleEditor : GameEditorBase
{
    private SerializedProperty _puzzleIdProp;
    private SerializedProperty _cameraProp;
    private SerializedProperty _worldObjectsToHideProp;
    private SerializedProperty _puzzleUIProp;
    private SerializedProperty _uiCanvasGroupProp;
    private SerializedProperty _notePaperRectProp;
    private SerializedProperty _optionsBannerRectProp;
    private SerializedProperty _optionsBannerCanvasGroupProp;
    private SerializedProperty _optionButtonsProp;
    private SerializedProperty _bannerVerticalOffsetProp;
    private SerializedProperty _blankSlotsProp;
    private SerializedProperty _progressTextProp;
    private SerializedProperty _statusHintTextProp;
    private SerializedProperty _enterAnimationDurationProp;
    private SerializedProperty _completionDelayProp;
    private SerializedProperty _exitAnimationDurationProp;
    private SerializedProperty _introDialogTriggerProp;
    private SerializedProperty _playIntroOnlyOnceProp;
    private SerializedProperty _completionDialogTriggerProp;
    private SerializedProperty _onPuzzleCompletedProp;

    protected override void OnEnable()
    {
        base.OnEnable();
        _puzzleIdProp = serializedObject.FindProperty("_puzzleId");
        _cameraProp = serializedObject.FindProperty("_camera");
        _worldObjectsToHideProp = serializedObject.FindProperty("_worldObjectsToHide");
        _puzzleUIProp = serializedObject.FindProperty("_puzzleUI");
        _uiCanvasGroupProp = serializedObject.FindProperty("_uiCanvasGroup");
        _notePaperRectProp = serializedObject.FindProperty("_notePaperRect");
        _optionsBannerRectProp = serializedObject.FindProperty("_optionsBannerRect");
        _optionsBannerCanvasGroupProp = serializedObject.FindProperty("_optionsBannerCanvasGroup");
        _optionButtonsProp = serializedObject.FindProperty("_optionButtons");
        _bannerVerticalOffsetProp = serializedObject.FindProperty("_bannerVerticalOffset");
        _blankSlotsProp = serializedObject.FindProperty("_blankSlots");
        _progressTextProp = serializedObject.FindProperty("_progressText");
        _statusHintTextProp = serializedObject.FindProperty("_statusHintText");
        _enterAnimationDurationProp = serializedObject.FindProperty("_enterAnimationDuration");
        _completionDelayProp = serializedObject.FindProperty("_completionDelay");
        _exitAnimationDurationProp = serializedObject.FindProperty("_exitAnimationDuration");
        _introDialogTriggerProp = serializedObject.FindProperty("_introDialogTrigger");
        _playIntroOnlyOnceProp = serializedObject.FindProperty("_playIntroOnlyOnce");
        _completionDialogTriggerProp = serializedObject.FindProperty("_completionDialogTrigger");
        _onPuzzleCompletedProp = serializedObject.FindProperty("OnPuzzleCompleted");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        DrawHeader("Sámi Note Puzzle", "Fill-in-the-Blanks with Hover Transcription");

        BeginCard("Puzzle Identity", "Unique save identifier for this puzzle.");
        if (_puzzleIdProp != null) DrawString(_puzzleIdProp, "Puzzle ID", "Unique ID used by SaveManager.");
        EndCard();

        BeginCard("Camera & 3D World Props", "Cinemachine camera and 3D Note hidden once the camera blend finishes.");
        if (_cameraProp != null) DrawReferenceField(_cameraProp, "Puzzle Camera", "Assign the CinemachineCamera for the note view.");
        if (_worldObjectsToHideProp != null) EditorGUILayout.PropertyField(_worldObjectsToHideProp, new GUIContent("3D Objects To Hide"), true);
        EndCard();

        BeginCard("UI, Blank Slots & Floating Sámi Banner", "References for the note UI, blank slots, and the floating 3-word Sámi banner.");
        if (_puzzleUIProp != null) DrawReferenceField(_puzzleUIProp, "Puzzle UI Root", "Assign the root UI GameObject.");
        if (_uiCanvasGroupProp != null) DrawReferenceField(_uiCanvasGroupProp, "UI Canvas Group", "Assign the CanvasGroup on the UI root.");
        if (_notePaperRectProp != null) DrawReferenceField(_notePaperRectProp, "Note Paper Rect", "Assign the RectTransform of the note paper.");
        if (_optionsBannerRectProp != null) DrawReferenceField(_optionsBannerRectProp, "Options Banner Rect", "Assign the floating 3-choice banner RectTransform.");
        if (_optionsBannerCanvasGroupProp != null) DrawReferenceField(_optionsBannerCanvasGroupProp, "Banner Canvas Group", "Assign the CanvasGroup on the floating banner.");
        if (_bannerVerticalOffsetProp != null) EditorGUILayout.PropertyField(_bannerVerticalOffsetProp);
        if (_optionButtonsProp != null) EditorGUILayout.PropertyField(_optionButtonsProp, new GUIContent("3 Option Buttons"), true);
        if (_blankSlotsProp != null) EditorGUILayout.PropertyField(_blankSlotsProp, new GUIContent("Blank Slots"), true);
        if (_progressTextProp != null) DrawReferenceField(_progressTextProp, "Progress Text", "Assign the TMP_Text displaying progress.");
        if (_statusHintTextProp != null) DrawReferenceField(_statusHintTextProp, "Status Hint Text", "Assign the TMP_Text displaying hints.");
        EndCard();

        BeginCard("Dialogues & Timing", "Introductory explanation dialogue, completion dialogue, and transition timings.");
        if (_introDialogTriggerProp != null) DrawReferenceField(_introDialogTriggerProp, "Intro Dialog Trigger", "Assign the introductory DialogTrigger.");
        if (_playIntroOnlyOnceProp != null) EditorGUILayout.PropertyField(_playIntroOnlyOnceProp, new GUIContent("Play Intro Once"));
        if (_completionDialogTriggerProp != null) DrawReferenceField(_completionDialogTriggerProp, "Completion Dialog Trigger", "Assign the completion DialogTrigger.");
        if (_enterAnimationDurationProp != null) EditorGUILayout.PropertyField(_enterAnimationDurationProp);
        if (_completionDelayProp != null) EditorGUILayout.PropertyField(_completionDelayProp);
        if (_exitAnimationDurationProp != null) EditorGUILayout.PropertyField(_exitAnimationDurationProp);
        if (_onPuzzleCompletedProp != null) EditorGUILayout.PropertyField(_onPuzzleCompletedProp);
        EndCard();

        serializedObject.ApplyModifiedProperties();

        SamiNotePuzzle puzzle = (SamiNotePuzzle)target;

        BeginCard("Quick Setup Actions", "Auto-link references or populate Localization tables.");
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Auto-Link References", GUILayout.Height(26)))
        {
            Undo.RecordObject(puzzle, "Auto-Link SamiNotePuzzle References");
            puzzle.AutoDiscoverReferences();
            EditorUtility.SetDirty(puzzle);
        }
        if (GUILayout.Button("Sync Localization Tables", GUILayout.Height(26)))
        {
            PopulateSamiNoteLocalizationTables();
        }
        EditorGUILayout.EndHorizontal();
        EndCard();
    }

    [InitializeOnLoadMethod]
    private static void AutoCreatePrefabAndLocalizationOnFirstLoad()
    {
        if (Application.isBatchMode || AssetDatabase.IsAssetImportWorkerProcess()) return;

        EditorApplication.delayCall += () =>
        {
            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode || Application.isBatchMode || AssetDatabase.IsAssetImportWorkerProcess() || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            const string prefabPath = "Assets/Prefabs/Interactables/SamiNotePuzzleStation.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
            {
                PopulateSamiNoteLocalizationTables();
                BuildSamiNotePuzzleStationInScene();
            }
        };
    }

    [MenuItem("Tools/Eclipse/Create Sami Note Puzzle Setup")]
    public static GameObject CreateSamiNotePuzzleSetupFromMenu()
    {
        PopulateSamiNoteLocalizationTables();
        GameObject station = BuildSamiNotePuzzleStationInScene();
        Selection.activeGameObject = station;
        return station;
    }

    /// <summary>
    /// Populates the 'UI' and 'Dialogs' StringTableCollections in Assets/GameLoc with English, Norwegian Bokmål, and Spanish entries.
    /// </summary>
    public static void PopulateSamiNoteLocalizationTables()
    {
        StringTableCollection uiCollection = AssetDatabase.LoadAssetAtPath<StringTableCollection>("Assets/GameLoc/UI.asset");
        if (uiCollection != null)
        {
            StringTable enUI = uiCollection.GetTable("en") as StringTable;
            StringTable nbUI = uiCollection.GetTable("nb") as StringTable;
            StringTable esUI = uiCollection.GetTable("es-ES") as StringTable;

            var entries = new List<(string key, string en, string nb, string es)>
            {
                // Prompts & HUD
                ("prompt.saminote_interact", "Examine Prayer Note", "Undersøk bønnelapp", "Examinar nota de oración"),
                ("prompt.saminote_solved", "Prayer Note Completed", "Bønnelapp fullført", "Nota de oración completada"),
                ("saminote.ui.progress", "Words Restored: {0} / {1}", "Ord gjenopprettet: {0} / {1}", "Palabras completadas: {0} / {1}"),
                ("saminote.ui.hint", "Click on a blank line in the note to recall the Sámi words.", "Klikk på et tomt felt i lappen for å huske de samiske ordene.", "Haz clic en un espacio en blanco de la nota para recordar las palabras en sámi."),
                ("saminote.ui.hint_hover", "Hover the mouse over each Sámi word to transcribe its meaning, then click the right word.", "Hold musepekeren over hvert samiske ord for å se betydningen, og klikk på det rette ordet.", "Pasa el ratón por encima de cada palabra en sámi para transcribir su significado y haz clic en la correcta."),

                // Poem / Prayer line segments (matching the reference image)
                ("saminote.line1.prefix", "I raise my eyes towards ", "Jeg løfter mine øyne mot ", "Alzo mis ojos hacia "),
                ("saminote.line2.prefix", "and fold my ", "og folder mine ", "y junto mis "),
                ("saminote.line3.full", "to you, oh God, the children's friend,", "til deg, å Gud, barnas venn,", "hacia ti, oh Dios, amigo de los niños,"),
                ("saminote.line4.prefix", "I turn my <u>mind</u> and ", "vender jeg mitt <u>sinn</u> og ", "dirijo mi <u>mente</u> y "),
                ("saminote.line5.prefix", "For I want to thank and ", "For jeg vil takke og ", "Porque quiero agradecerte y "),
                ("saminote.line5.suffix", " you,", " deg,", ","),
                ("saminote.line6.full", "and I do so willingly;", "og det gjør jeg gjerne;", "y lo hago de todo corazón;"),
                ("saminote.line7.prefix", "I know it is certain that you ", "Jeg vet det er sikkert at du ", "Sé con certeza que tú "),
                ("saminote.line8.prefix", "I know that you want to ", "Jeg vet at du vil ", "Sé que tú quieres "),
                ("saminote.line8.suffix", " me.", " meg.", "."),

                // Blank 1 hover transcriptions: Eallit (animals), Albmi (sky/heaven - correct), Várit (mountains)
                ("saminote.word.animals", "the animals", "dyra", "los animales"),
                ("saminote.word.sky", "heaven / the sky", "himmelen", "el cielo"),
                ("saminote.word.mountains", "the mountains", "fjellene", "las montañas"),

                // Blank 2 hover transcriptions: Gieđat (hands - correct), Juolggit (feet), Čalmmit (eyes)
                ("saminote.word.hands", "hands", "hender", "manos"),
                ("saminote.word.feet", "feet", "føtter", "pies"),
                ("saminote.word.eyes", "eyes", "øyne", "ojos"),

                // Blank 3 hover transcriptions: Geaidnu (path), Váibmu (heart - correct), Jietna (voice)
                ("saminote.word.path", "path", "vei", "camino"),
                ("saminote.word.heart", "heart", "hjerte", "corazón"),
                ("saminote.word.voice", "voice", "stemme", "voz"),

                // Blank 4 hover transcriptions: Vajálduhttit (forget), Máidnut (praise - correct), Čiehkat (hide)
                ("saminote.word.forget", "forget", "glemme", "olvidar"),
                ("saminote.word.praise", "praise", "prise", "alabarte"),
                ("saminote.word.hide", "hide", "gjemme", "esconder"),

                // Blank 5 hover transcriptions: Gulat mu (hear me - correct), Oađát (are sleeping), Manat eret (walk away)
                ("saminote.word.hearme", "hear me", "hører meg", "me escuchas"),
                ("saminote.word.sleep", "are sleeping", "sover", "duermes"),
                ("saminote.word.walkaway", "walk away", "går bort", "te alejas"),

                // Blank 6 hover transcriptions: Rángggáštit (punish), Buressivdnidit (bless - correct), Guorrasit (ignore)
                ("saminote.word.punish", "punish", "straffe", "castigarme"),
                ("saminote.word.bless", "bless", "velsigne", "bendecirme"),
                ("saminote.word.ignore", "ignore", "ignorere", "ignorarme")
            };

            Undo.RecordObject(uiCollection, "Update SamiNote UI Localization");
            Undo.RecordObject(uiCollection.SharedData, "Update SamiNote UI SharedData");
            if (enUI != null) Undo.RecordObject(enUI, "Update EN UI Table");
            if (nbUI != null) Undo.RecordObject(nbUI, "Update NB UI Table");
            if (esUI != null) Undo.RecordObject(esUI, "Update ES UI Table");

            foreach (var item in entries)
            {
                SetTableEntry(enUI, item.key, item.en);
                SetTableEntry(nbUI, item.key, item.nb);
                SetTableEntry(esUI, item.key, item.es);
            }

            EditorUtility.SetDirty(uiCollection);
            EditorUtility.SetDirty(uiCollection.SharedData);
            if (enUI != null) EditorUtility.SetDirty(enUI);
            if (nbUI != null) EditorUtility.SetDirty(nbUI);
            if (esUI != null) EditorUtility.SetDirty(esUI);
        }

        // Update Dialogs StringTableCollection from Dialogue.csv
        DialogLoader tempLoader = Object.FindAnyObjectByType<DialogLoader>(FindObjectsInactive.Include);
        bool createdTemp = false;
        GameObject tempGO = null;
        if (tempLoader == null)
        {
            tempGO = new GameObject("_TempDialogLoader");
            tempLoader = tempGO.AddComponent<DialogLoader>();
            createdTemp = true;
        }

        tempLoader.UpdateLocalizationTables();
        tempLoader.AssignDialoguesToSceneTriggers(markDirtyInEditor: true);

        if (createdTemp && tempGO != null)
        {
            Object.DestroyImmediate(tempGO);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[SamiNotePuzzleEditor] Localization tables ('UI' and 'Dialogs') updated with Sámi Note Puzzle entries (EN, NB, ES).");
    }

    private static void SetTableEntry(StringTable table, string key, string value)
    {
        if (table == null || string.IsNullOrEmpty(key)) return;
        StringTableEntry entry = table.GetEntry(key);
        if (entry != null)
        {
            entry.Value = value;
        }
        else
        {
            table.AddEntry(key, value);
        }
    }

    public static GameObject BuildSamiNotePuzzleStationInScene()
    {
        Camera mainCam = Camera.main;
        if (mainCam != null && !mainCam.TryGetComponent<CinemachineBrain>(out _))
        {
            Undo.AddComponent<CinemachineBrain>(mainCam.gameObject);
        }

        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
        }

        GameObject existing = GameObject.Find("SamiNotePuzzleStation");
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing);
        }

        int interactableLayer = LayerMask.NameToLayer("Interactable");
        if (interactableLayer < 0) interactableLayer = 3;

        GameObject stationGO = new GameObject("SamiNotePuzzleStation");
        Undo.RegisterCreatedObjectUndo(stationGO, "Create SamiNotePuzzleStation");
        stationGO.layer = interactableLayer;
        stationGO.transform.position = new Vector3(1.2f, 0.85f, 1.5f);

        BoxCollider interactionCollider = stationGO.AddComponent<BoxCollider>();
        interactionCollider.center = new Vector3(0f, 0.06f, 0f);
        interactionCollider.size = new Vector3(0.55f, 0.20f, 0.55f);

        SamiNotePuzzle puzzle = stationGO.AddComponent<SamiNotePuzzle>();

        // 1. Create 3D World Prop (Physical Note on the desk that deactivates when UI appears)
        GameObject worldPropsRoot = new GameObject("WorldProps");
        worldPropsRoot.transform.SetParent(stationGO.transform, false);
        worldPropsRoot.layer = interactableLayer;

        Material noteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Placeholders/PaperNote.mat")
                           ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Placeholders/Paper.mat");

        GameObject note3D = GameObject.CreatePrimitive(PrimitiveType.Cube);
        note3D.name = "PrayerNote3D";
        note3D.transform.SetParent(worldPropsRoot.transform, false);
        note3D.transform.localPosition = new Vector3(0f, 0.015f, 0f);
        note3D.transform.localRotation = Quaternion.Euler(0f, -4f, 0f);
        note3D.transform.localScale = new Vector3(0.32f, 0.01f, 0.40f);
        note3D.layer = interactableLayer;
        if (noteMat != null && note3D.TryGetComponent<MeshRenderer>(out var noteRenderer))
        {
            noteRenderer.sharedMaterial = noteMat;
        }

        // 2. Create Cinemachine Camera looking down at the 3D Note
        GameObject camGO = new GameObject("NotePuzzleCinemachineCamera");
        camGO.transform.SetParent(stationGO.transform, false);
        camGO.transform.localPosition = new Vector3(0f, 0.78f, -0.06f);
        camGO.transform.localRotation = Quaternion.Euler(85f, 0f, 0f);

        CinemachineCamera cmCam = camGO.AddComponent<CinemachineCamera>();
        cmCam.Priority = 20;
        cmCam.enabled = false;

        // 3. Create Intro & Completion DialogTriggers (Object mode)
        GameObject introTriggerGO = new GameObject("IntroDialogTrigger");
        introTriggerGO.transform.SetParent(stationGO.transform, false);
        DialogTrigger introTrigger = introTriggerGO.AddComponent<DialogTrigger>();
        introTrigger.TriggerMode = DialogTriggerMode.Object;

        SerializedObject introSO = new SerializedObject(introTrigger);
        introSO.FindProperty("_dialogID").stringValue = "saminote.puzzle.intro";
        introSO.FindProperty("_playOnce").boolValue = false;
        introSO.ApplyModifiedPropertiesWithoutUndo();

        GameObject completeTriggerGO = new GameObject("CompletionDialogTrigger");
        completeTriggerGO.transform.SetParent(stationGO.transform, false);
        DialogTrigger completeTrigger = completeTriggerGO.AddComponent<DialogTrigger>();
        completeTrigger.TriggerMode = DialogTriggerMode.Object;

        SerializedObject completeSO = new SerializedObject(completeTrigger);
        completeSO.FindProperty("_dialogID").stringValue = "saminote.puzzle.complete";
        completeSO.FindProperty("_playOnce").boolValue = false;
        completeSO.ApplyModifiedPropertiesWithoutUndo();

        CSVParser parser = new CSVParser(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/GameLoc/Dialogue.csv").text);
        parser.Parse();
        if (parser.ConversationsLocID.TryGetValue("saminote.puzzle.intro", out DialogData introData))
        {
            introTrigger.SetDialogData(introData);
        }
        if (parser.ConversationsLocID.TryGetValue("saminote.puzzle.complete", out DialogData completeData))
        {
            completeTrigger.SetDialogData(completeData);
        }

        // 4. Create the Puzzle UI Hierarchy
        GameObject uiRoot = BuildSamiNoteUIHierarchy(
            stationGO.transform,
            out CanvasGroup uiCanvasGroup,
            out RectTransform notePaperRect,
            out RectTransform optionsBannerRect,
            out CanvasGroup optionsBannerCanvasGroup,
            out List<SamiNoteOptionButton> optionButtons,
            out List<SamiNoteBlankSlot> blankSlots,
            out TMP_Text progressText,
            out TMP_Text hintText);

        // 5. Wire all references onto SamiNotePuzzle
        SerializedObject puzzleSO = new SerializedObject(puzzle);
        puzzleSO.FindProperty("_puzzleId").stringValue = "SamiNotePuzzle_Prayer";
        puzzleSO.FindProperty("_camera").objectReferenceValue = cmCam;

        SerializedProperty worldObjsProp = puzzleSO.FindProperty("_worldObjectsToHide");
        worldObjsProp.ClearArray();
        worldObjsProp.InsertArrayElementAtIndex(0);
        worldObjsProp.GetArrayElementAtIndex(0).objectReferenceValue = note3D;

        puzzleSO.FindProperty("_puzzleUI").objectReferenceValue = uiRoot;
        puzzleSO.FindProperty("_uiCanvasGroup").objectReferenceValue = uiCanvasGroup;
        puzzleSO.FindProperty("_notePaperRect").objectReferenceValue = notePaperRect;
        puzzleSO.FindProperty("_optionsBannerRect").objectReferenceValue = optionsBannerRect;
        puzzleSO.FindProperty("_optionsBannerCanvasGroup").objectReferenceValue = optionsBannerCanvasGroup;

        SerializedProperty optBtnsProp = puzzleSO.FindProperty("_optionButtons");
        optBtnsProp.ClearArray();
        for (int i = 0; i < optionButtons.Count; i++)
        {
            optBtnsProp.InsertArrayElementAtIndex(i);
            optBtnsProp.GetArrayElementAtIndex(i).objectReferenceValue = optionButtons[i];
        }

        SerializedProperty slotsProp = puzzleSO.FindProperty("_blankSlots");
        slotsProp.ClearArray();
        for (int i = 0; i < blankSlots.Count; i++)
        {
            slotsProp.InsertArrayElementAtIndex(i);
            slotsProp.GetArrayElementAtIndex(i).objectReferenceValue = blankSlots[i];
        }

        puzzleSO.FindProperty("_progressText").objectReferenceValue = progressText;
        puzzleSO.FindProperty("_statusHintText").objectReferenceValue = hintText;
        puzzleSO.FindProperty("_introDialogTrigger").objectReferenceValue = introTrigger;
        puzzleSO.FindProperty("_completionDialogTrigger").objectReferenceValue = completeTrigger;
        puzzleSO.ApplyModifiedPropertiesWithoutUndo();

        uiRoot.SetActive(false);

        string prefabPath = "Assets/Prefabs/Interactables/SamiNotePuzzleStation.prefab";
        PrefabUtility.SaveAsPrefabAssetAndConnect(stationGO, prefabPath, InteractionMode.AutomatedAction);
        EditorUtility.SetDirty(stationGO);

        Debug.Log($"[SamiNotePuzzleEditor] Created SamiNotePuzzleStation in scene and saved prefab to '{prefabPath}'.");
        return stationGO;
    }

    private static GameObject BuildSamiNoteUIHierarchy(
        Transform parent,
        out CanvasGroup uiCanvasGroup,
        out RectTransform notePaperRect,
        out RectTransform optionsBannerRect,
        out CanvasGroup optionsBannerCanvasGroup,
        out List<SamiNoteOptionButton> optionButtons,
        out List<SamiNoteBlankSlot> blankSlots,
        out TMP_Text progressText,
        out TMP_Text hintText)
    {
        Sprite paperSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Letter/FullLetter.png")
                             ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Book UI/Paper.png");

        GameObject canvasGO = new GameObject("SamiNotePuzzleUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        canvasGO.transform.SetParent(parent, false);
        canvasGO.layer = 5;

        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 26;

        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        uiCanvasGroup = canvasGO.GetComponent<CanvasGroup>();

        // Backdrop
        GameObject backdropGO = new GameObject("Backdrop", typeof(RectTransform), typeof(Image));
        backdropGO.transform.SetParent(canvasGO.transform, false);
        RectTransform backdropRect = backdropGO.GetComponent<RectTransform>();
        backdropRect.anchorMin = Vector2.zero;
        backdropRect.anchorMax = Vector2.one;
        backdropRect.offsetMin = Vector2.zero;
        backdropRect.offsetMax = Vector2.zero;
        backdropGO.GetComponent<Image>().color = new Color(0.05f, 0.04f, 0.04f, 0.48f);

        // Top HUD Header
        GameObject hudHeader = new GameObject("HUDHeader", typeof(RectTransform), typeof(Image));
        hudHeader.transform.SetParent(canvasGO.transform, false);
        RectTransform hudRect = hudHeader.GetComponent<RectTransform>();
        hudRect.anchorMin = new Vector2(0.5f, 1f);
        hudRect.anchorMax = new Vector2(0.5f, 1f);
        hudRect.pivot = new Vector2(0.5f, 1f);
        hudRect.anchoredPosition = new Vector2(0f, -24f);
        hudRect.sizeDelta = new Vector2(1240f, 90f);
        hudHeader.GetComponent<Image>().color = new Color(0.12f, 0.10f, 0.14f, 0.88f);

        progressText = CreateLocalizedTMP(hudHeader.transform, "ProgressText", "UI", "saminote.ui.progress",
            "Words Restored: 0 / 6", 25f, FontStyles.Bold, new Color(0.92f, 0.84f, 0.98f, 1f), TextAlignmentOptions.Center);
        RectTransform progRect = progressText.GetComponent<RectTransform>();
        progRect.anchorMin = new Vector2(0f, 0.5f);
        progRect.anchorMax = new Vector2(1f, 1f);
        progRect.offsetMin = new Vector2(20f, 2f);
        progRect.offsetMax = new Vector2(-20f, -8f);

        hintText = CreateLocalizedTMP(hudHeader.transform, "StatusHintText", "UI", "saminote.ui.hint",
            "Click on a blank line in the note to recall the Sámi words.", 19f, FontStyles.Italic, new Color(0.88f, 0.86f, 0.92f, 1f), TextAlignmentOptions.Center);
        RectTransform hintRect = hintText.GetComponent<RectTransform>();
        hintRect.anchorMin = new Vector2(0f, 0f);
        hintRect.anchorMax = new Vector2(1f, 0.52f);
        hintRect.offsetMin = new Vector2(20f, 8f);
        hintRect.offsetMax = new Vector2(-20f, -2f);

        // Note Paper Panel
        GameObject notePaperGO = new GameObject("NotePaperPanel", typeof(RectTransform), typeof(Image));
        notePaperGO.transform.SetParent(canvasGO.transform, false);
        notePaperRect = notePaperGO.GetComponent<RectTransform>();
        notePaperRect.anchorMin = new Vector2(0.5f, 0.5f);
        notePaperRect.anchorMax = new Vector2(0.5f, 0.5f);
        notePaperRect.pivot = new Vector2(0.5f, 0.5f);
        notePaperRect.anchoredPosition = new Vector2(0f, -35f);
        notePaperRect.sizeDelta = new Vector2(1060f, 780f);

        Image paperImg = notePaperGO.GetComponent<Image>();
        if (paperSprite != null) paperImg.sprite = paperSprite;
        paperImg.color = new Color(0.98f, 0.97f, 0.94f, 1f);

        // Poem Lines Container
        GameObject linesContainer = new GameObject("PoemLinesContainer", typeof(RectTransform), typeof(VerticalLayoutGroup));
        linesContainer.transform.SetParent(notePaperRect, false);
        RectTransform linesRect = linesContainer.GetComponent<RectTransform>();
        linesRect.anchorMin = new Vector2(0.08f, 0.10f);
        linesRect.anchorMax = new Vector2(0.92f, 0.84f);
        linesRect.offsetMin = Vector2.zero;
        linesRect.offsetMax = Vector2.zero;

        VerticalLayoutGroup vlg = linesContainer.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 14f;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        blankSlots = new List<SamiNoteBlankSlot>();

        // Line 1: "I raise my eyes towards _______"
        blankSlots.Add(CreateLineWithBlank(
            linesContainer.transform,
            "Line1_EyesTowards",
            prefixKey: "saminote.line1.prefix", prefixFallback: "I raise my eyes towards ",
            suffixKey: null, suffixFallback: "",
            new List<SamiNoteOptionData>
            {
                new SamiNoteOptionData("Eallit", "UI", "saminote.word.animals", "the animals", false),
                new SamiNoteOptionData("Albmi", "UI", "saminote.word.sky", "heaven / the sky", true),
                new SamiNoteOptionData("Várit", "UI", "saminote.word.mountains", "the mountains", false)
            }));

        // Line 2: "and fold my _____;"
        blankSlots.Add(CreateLineWithBlank(
            linesContainer.transform,
            "Line2_FoldMy",
            prefixKey: "saminote.line2.prefix", prefixFallback: "and fold my ",
            suffixKey: null, suffixFallback: ";",
            new List<SamiNoteOptionData>
            {
                new SamiNoteOptionData("Gieđat", "UI", "saminote.word.hands", "hands", true),
                new SamiNoteOptionData("Juolggit", "UI", "saminote.word.feet", "feet", false),
                new SamiNoteOptionData("Čalmmit", "UI", "saminote.word.eyes", "eyes", false)
            }));

        // Line 3 (Fixed): "to you, oh God, the children's friend,"
        CreateFixedLine(linesContainer.transform, "Line3_Fixed", "saminote.line3.full", "to you, oh God, the children's friend,");

        // Line 4: "I turn my mind and _______."
        blankSlots.Add(CreateLineWithBlank(
            linesContainer.transform,
            "Line4_MindAnd",
            prefixKey: "saminote.line4.prefix", prefixFallback: "I turn my <u>mind</u> and ",
            suffixKey: null, suffixFallback: ".",
            new List<SamiNoteOptionData>
            {
                new SamiNoteOptionData("Geaidnu", "UI", "saminote.word.path", "path", false),
                new SamiNoteOptionData("Váibmu", "UI", "saminote.word.heart", "heart", true),
                new SamiNoteOptionData("Jietna", "UI", "saminote.word.voice", "voice", false)
            }));

        // Stanza Spacer
        GameObject spacer = new GameObject("StanzaSpacer", typeof(RectTransform), typeof(LayoutElement));
        spacer.transform.SetParent(linesContainer.transform, false);
        spacer.GetComponent<LayoutElement>().minHeight = 24f;

        // Line 5: "For I want to thank and _______ you,"
        blankSlots.Add(CreateLineWithBlank(
            linesContainer.transform,
            "Line5_ThankAnd",
            prefixKey: "saminote.line5.prefix", prefixFallback: "For I want to thank and ",
            suffixKey: "saminote.line5.suffix", suffixFallback: " you,",
            new List<SamiNoteOptionData>
            {
                new SamiNoteOptionData("Vajálduhttit", "UI", "saminote.word.forget", "forget", false),
                new SamiNoteOptionData("Máidnut", "UI", "saminote.word.praise", "praise", true),
                new SamiNoteOptionData("Čiehkat", "UI", "saminote.word.hide", "hide", false)
            }));

        // Line 6 (Fixed): "and I do so willingly;"
        CreateFixedLine(linesContainer.transform, "Line6_Fixed", "saminote.line6.full", "and I do so willingly;");

        // Line 7: "I know it is certain that you ____________;"
        blankSlots.Add(CreateLineWithBlank(
            linesContainer.transform,
            "Line7_CertainThatYou",
            prefixKey: "saminote.line7.prefix", prefixFallback: "I know it is certain that you ",
            suffixKey: null, suffixFallback: ";",
            new List<SamiNoteOptionData>
            {
                new SamiNoteOptionData("Gulat mu", "UI", "saminote.word.hearme", "hear me", true),
                new SamiNoteOptionData("Oađát", "UI", "saminote.word.sleep", "are sleeping", false),
                new SamiNoteOptionData("Manat eret", "UI", "saminote.word.walkaway", "walk away", false)
            }));

        // Line 8: "I know that you want to _____ me."
        blankSlots.Add(CreateLineWithBlank(
            linesContainer.transform,
            "Line8_WantTo",
            prefixKey: "saminote.line8.prefix", prefixFallback: "I know that you want to ",
            suffixKey: "saminote.line8.suffix", suffixFallback: " me.",
            new List<SamiNoteOptionData>
            {
                new SamiNoteOptionData("Rángggáštit", "UI", "saminote.word.punish", "punish", false),
                new SamiNoteOptionData("Buressivdnidit", "UI", "saminote.word.bless", "bless", true),
                new SamiNoteOptionData("Guorrasit", "UI", "saminote.word.ignore", "ignore", false)
            }));

        // Floating 3-Option Sámi Banner (styled like the purple strip in the reference image)
        GameObject bannerGO = new GameObject("FloatingOptionsBanner", typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(HorizontalLayoutGroup));
        bannerGO.transform.SetParent(notePaperRect, false);
        optionsBannerRect = bannerGO.GetComponent<RectTransform>();
        optionsBannerRect.anchorMin = new Vector2(0.5f, 0.5f);
        optionsBannerRect.anchorMax = new Vector2(0.5f, 0.5f);
        optionsBannerRect.pivot = new Vector2(0.5f, 0.5f);
        optionsBannerRect.sizeDelta = new Vector2(720f, 84f);

        optionsBannerCanvasGroup = bannerGO.GetComponent<CanvasGroup>();

        Image bannerBg = bannerGO.GetComponent<Image>();
        bannerBg.color = new Color(0.89f, 0.85f, 0.94f, 0.97f);

        HorizontalLayoutGroup bannerLayout = bannerGO.GetComponent<HorizontalLayoutGroup>();
        bannerLayout.spacing = 24f;
        bannerLayout.padding = new RectOffset(24, 24, 10, 10);
        bannerLayout.childAlignment = TextAnchor.MiddleCenter;
        bannerLayout.childControlWidth = true;
        bannerLayout.childControlHeight = true;
        bannerLayout.childForceExpandWidth = true;
        bannerLayout.childForceExpandHeight = true;

        optionButtons = new List<SamiNoteOptionButton>();
        for (int i = 1; i <= 3; i++)
        {
            GameObject optGO = new GameObject($"SamiOption_{i}", typeof(RectTransform), typeof(Image), typeof(LayoutElement), typeof(SamiNoteOptionButton));
            optGO.transform.SetParent(bannerGO.transform, false);

            Image optBg = optGO.GetComponent<Image>();
            optBg.color = new Color(1f, 0.92f, 0.25f, 0f);
            optBg.raycastTarget = true;

            LayoutElement optLE = optGO.GetComponent<LayoutElement>();
            optLE.minWidth = 190f;
            optLE.minHeight = 60f;
            optLE.flexibleWidth = 1f;

            GameObject txtGO = new GameObject("WordText", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGO.transform.SetParent(optGO.transform, false);
            RectTransform txtRect = txtGO.GetComponent<RectTransform>();
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.offsetMin = new Vector2(8f, 4f);
            txtRect.offsetMax = new Vector2(-8f, -4f);

            TextMeshProUGUI tmp = txtGO.GetComponent<TextMeshProUGUI>();
            tmp.text = "Albmi";
            tmp.fontSize = 30f;
            tmp.fontStyle = FontStyles.Bold | FontStyles.Italic;
            tmp.color = new Color(0.38f, 0.22f, 0.58f, 1f);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;

            optionButtons.Add(optGO.GetComponent<SamiNoteOptionButton>());
        }

        bannerGO.SetActive(false);

        return canvasGO;
    }

    private static void CreateFixedLine(Transform parent, string name, string locKey, string fallback)
    {
        GameObject rowGO = new GameObject(name, typeof(RectTransform), typeof(LayoutElement));
        rowGO.transform.SetParent(parent, false);
        rowGO.GetComponent<LayoutElement>().minHeight = 46f;

        TMP_Text tmp = CreateLocalizedTMP(rowGO.transform, "LineText", "UI", locKey,
            fallback, 28f, FontStyles.Normal, new Color(0.24f, 0.22f, 0.20f, 1f), TextAlignmentOptions.Center);
        tmp.raycastTarget = false;
        RectTransform rt = tmp.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static SamiNoteBlankSlot CreateLineWithBlank(
        Transform parent,
        string name,
        string prefixKey,
        string prefixFallback,
        string suffixKey,
        string suffixFallback,
        List<SamiNoteOptionData> options)
    {
        GameObject rowGO = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        rowGO.transform.SetParent(parent, false);
        rowGO.GetComponent<LayoutElement>().minHeight = 52f;

        HorizontalLayoutGroup hlg = rowGO.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 6f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        // Prefix
        if (!string.IsNullOrEmpty(prefixFallback))
        {
            TMP_Text prefixTmp = CreateLocalizedTMP(rowGO.transform, "PrefixText", "UI", prefixKey,
                prefixFallback, 28f, FontStyles.Normal, new Color(0.24f, 0.22f, 0.20f, 1f), TextAlignmentOptions.Right);
            prefixTmp.raycastTarget = false;
            prefixTmp.textWrappingMode = TextWrappingModes.NoWrap;
        }

        // Blank Slot Button
        GameObject slotGO = new GameObject("BlankSlot", typeof(RectTransform), typeof(Image), typeof(LayoutElement), typeof(SamiNoteBlankSlot));
        slotGO.transform.SetParent(rowGO.transform, false);

        Image slotBg = slotGO.GetComponent<Image>();
        slotBg.color = new Color(0.55f, 0.38f, 0.78f, 0.08f);
        slotBg.raycastTarget = true;

        LayoutElement slotLE = slotGO.GetComponent<LayoutElement>();
        slotLE.minWidth = 210f;
        slotLE.minHeight = 44f;

        GameObject slotTxtGO = new GameObject("SlotText", typeof(RectTransform), typeof(TextMeshProUGUI));
        slotTxtGO.transform.SetParent(slotGO.transform, false);
        RectTransform slotTxtRect = slotTxtGO.GetComponent<RectTransform>();
        slotTxtRect.anchorMin = Vector2.zero;
        slotTxtRect.anchorMax = Vector2.one;
        slotTxtRect.offsetMin = new Vector2(8f, 2f);
        slotTxtRect.offsetMax = new Vector2(-8f, -2f);

        TextMeshProUGUI slotTmp = slotTxtGO.GetComponent<TextMeshProUGUI>();
        slotTmp.text = "___________";
        slotTmp.fontSize = 28f;
        slotTmp.color = new Color(0.25f, 0.22f, 0.20f, 0.85f);
        slotTmp.alignment = TextAlignmentOptions.Center;
        slotTmp.raycastTarget = false;
        slotTmp.textWrappingMode = TextWrappingModes.NoWrap;

        SamiNoteBlankSlot blankSlot = slotGO.GetComponent<SamiNoteBlankSlot>();
        blankSlot.ConfigureOptions(options);

        // Suffix
        if (!string.IsNullOrEmpty(suffixFallback))
        {
            TMP_Text suffixTmp;
            if (!string.IsNullOrEmpty(suffixKey))
            {
                suffixTmp = CreateLocalizedTMP(rowGO.transform, "SuffixText", "UI", suffixKey,
                    suffixFallback, 28f, FontStyles.Normal, new Color(0.24f, 0.22f, 0.20f, 1f), TextAlignmentOptions.Left);
            }
            else
            {
                GameObject sufGO = new GameObject("SuffixText", typeof(RectTransform), typeof(TextMeshProUGUI));
                sufGO.transform.SetParent(rowGO.transform, false);
                suffixTmp = sufGO.GetComponent<TextMeshProUGUI>();
                suffixTmp.text = suffixFallback;
                suffixTmp.fontSize = 28f;
                suffixTmp.color = new Color(0.24f, 0.22f, 0.20f, 1f);
                suffixTmp.alignment = TextAlignmentOptions.Left;
            }
            suffixTmp.raycastTarget = false;
            suffixTmp.textWrappingMode = TextWrappingModes.NoWrap;
        }

        return blankSlot;
    }

    private static TMP_Text CreateLocalizedTMP(
        Transform parent,
        string name,
        string tableName,
        string entryKey,
        string fallbackText,
        float fontSize,
        FontStyles fontStyle,
        Color color,
        TextAlignmentOptions alignment)
    {
        GameObject textGO = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LocalizeStringEvent));
        textGO.transform.SetParent(parent, false);

        TextMeshProUGUI tmp = textGO.GetComponent<TextMeshProUGUI>();
        tmp.text = fallbackText;
        tmp.fontSize = fontSize;
        tmp.fontStyle = fontStyle;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.textWrappingMode = TextWrappingModes.Normal;

        LocalizeStringEvent lse = textGO.GetComponent<LocalizeStringEvent>();
        if (!string.IsNullOrEmpty(entryKey))
        {
            lse.StringReference = new LocalizedString(tableName, entryKey);
        }

        return tmp;
    }
}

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
/// Custom Inspector and automated scene/prefab builder for <see cref="FactCheckPuzzle"/>.
/// Populates Unity Localization tables ('UI' and 'Dialogs') and constructs the complete
/// 3D + Cinemachine + DOTween UI hierarchy in one click.
/// </summary>
[CustomEditor(typeof(FactCheckPuzzle))]
public class FactCheckPuzzleEditor : GameEditorBase
{
    private SerializedProperty _puzzleIdProp;
    private SerializedProperty _falseClaimsToFindProp;
    private SerializedProperty _cameraProp;
    private SerializedProperty _worldObjectsToHideProp;
    private SerializedProperty _puzzleUIProp;
    private SerializedProperty _uiCanvasGroupProp;
    private SerializedProperty _documentsContainerProp;
    private SerializedProperty _newspaperDocumentProp;
    private SerializedProperty _letterDocumentProp;
    private SerializedProperty _startWithNewspaperFocusedProp;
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
        _falseClaimsToFindProp = serializedObject.FindProperty("_falseClaimsToFind");
        _cameraProp = serializedObject.FindProperty("_camera");
        _worldObjectsToHideProp = serializedObject.FindProperty("_worldObjectsToHide");
        _puzzleUIProp = serializedObject.FindProperty("_puzzleUI");
        _uiCanvasGroupProp = serializedObject.FindProperty("_uiCanvasGroup");
        _documentsContainerProp = serializedObject.FindProperty("_documentsContainer");
        _newspaperDocumentProp = serializedObject.FindProperty("_newspaperDocument");
        _letterDocumentProp = serializedObject.FindProperty("_letterDocument");
        _startWithNewspaperFocusedProp = serializedObject.FindProperty("_startWithNewspaperFocused");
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

        DrawHeader("Fact-Check Puzzle", "Newspaper vs. Letter Correlation");

        BeginCard("Puzzle Rules & Save ID", "Configure unique save identifier and how many false claims must be debunked.");
        if (_puzzleIdProp != null) DrawString(_puzzleIdProp, "Puzzle ID", "Unique save identifier for this puzzle.");
        if (_falseClaimsToFindProp != null) EditorGUILayout.PropertyField(_falseClaimsToFindProp, new GUIContent("False Claims Count", "How many false phrases must be debunked (0 = auto-count all false claims)."));
        if (_startWithNewspaperFocusedProp != null) EditorGUILayout.PropertyField(_startWithNewspaperFocusedProp, new GUIContent("Start Focused on Newspaper", "If enabled, the Newspaper starts in front; otherwise the Letter starts in front."));
        EndCard();

        BeginCard("Camera & 3D World Props", "Cinemachine camera and real 3D objects hidden once the camera blend finishes.");
        if (_cameraProp != null) DrawReferenceField(_cameraProp, "Puzzle Camera", "CinemachineCamera activated when entering the puzzle.");
        if (_worldObjectsToHideProp != null) EditorGUILayout.PropertyField(_worldObjectsToHideProp, new GUIContent("3D Objects To Hide"), true);
        EndCard();

        BeginCard("UI & DOTween Documents", "UI references for the Newspaper and Teacher's Letter views.");
        if (_puzzleUIProp != null) DrawReferenceField(_puzzleUIProp, "Puzzle UI Root", "Assign the root UI GameObject for the Fact-Check puzzle.");
        if (_uiCanvasGroupProp != null) DrawReferenceField(_uiCanvasGroupProp, "UI Canvas Group", "Assign the CanvasGroup on the puzzle UI root.");
        if (_documentsContainerProp != null) DrawReferenceField(_documentsContainerProp, "Documents Container", "Assign the RectTransform holding both document panels.");
        if (_newspaperDocumentProp != null) DrawReferenceField(_newspaperDocumentProp, "Newspaper Document", "Assign the Newspaper FactCheckDocumentView.");
        if (_letterDocumentProp != null) DrawReferenceField(_letterDocumentProp, "Letter Document", "Assign the Letter FactCheckDocumentView.");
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

        FactCheckPuzzle puzzle = (FactCheckPuzzle)target;

        BeginCard("Quick Setup Actions", "Auto-link references or populate Localization tables.");
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Auto-Link References", GUILayout.Height(26)))
        {
            Undo.RecordObject(puzzle, "Auto-Link FactCheckPuzzle References");
            puzzle.AutoDiscoverReferences();
            EditorUtility.SetDirty(puzzle);
        }
        if (GUILayout.Button("Sync Localization Tables", GUILayout.Height(26)))
        {
            PopulateFactCheckLocalizationTables();
        }
        EditorGUILayout.EndHorizontal();
        EndCard();
    }

    [MenuItem("Tools/Eclipse/Create Fact-Check Puzzle Setup")]
    public static GameObject CreateFactCheckPuzzleSetupFromMenu()
    {
        PopulateFactCheckLocalizationTables();
        GameObject station = BuildFactCheckPuzzleStationInScene();
        Selection.activeGameObject = station;
        return station;
    }

    /// <summary>
    /// Populates both the 'UI' and 'Dialogs' StringTableCollections in Assets/GameLoc with English, Norwegian Bokmål, and Spanish entries.
    /// </summary>
    public static void PopulateFactCheckLocalizationTables()
    {
        // 1. Update UI StringTableCollection (Assets/GameLoc/UI.asset)
        StringTableCollection uiCollection = AssetDatabase.LoadAssetAtPath<StringTableCollection>("Assets/GameLoc/UI.asset");
        if (uiCollection != null)
        {
            StringTable enUI = uiCollection.GetTable("en") as StringTable;
            StringTable nbUI = uiCollection.GetTable("nb") as StringTable;
            StringTable esUI = uiCollection.GetTable("es-ES") as StringTable;

            var entries = new List<(string key, string en, string nb, string es)>
            {
                ("prompt.factcheck_interact", "Examine Newspaper & Letter", "Undersøk avis og brev", "Examinar periódico y carta"),
                ("prompt.factcheck_solved", "Documents Verified", "Dokumenter bekreftet", "Documentos verificados"),
                ("factcheck.ui.newspaper_title", "FINNMARKEN CHRONICLE", "FINNMARKEN KRØNIKE", "CRÓNICA DE FINNMARK"),
                ("factcheck.ui.newspaper_date", "November 14 — Municipal Inspection Report", "14. november — Kommunal inspeksjonsrapport", "14 de noviembre — Informe de inspección municipal"),
                ("factcheck.ui.letter_title", "Official Report to the Ministry", "Offisiell rapport til departementet", "Informe oficial para el Ministerio"),
                ("factcheck.ui.letter_salutation", "Dear Ministry Inspector,", "Kjære departementsinspektør,", "Estimado inspector del Ministerio:"),
                ("factcheck.ui.letter_signoff", "Sincerely,\nMs. Berg, Headmistress", "Med vennlig hilsen,\nFrøken Berg, Bestyrerinne", "Atentamente,\nSrta. Berg, Directora"),
                ("factcheck.ui.progress", "Lies Debunked: {0} / {1}", "Løgner avslørt: {0} / {1}", "Mentiras desmentidas: {0} / {1}"),
                ("factcheck.ui.hint", "Click a paper to focus it. Click a lie in the Teacher's Letter, then click the contradicting fact in the Newspaper.", "Klikk på et dokument for å fokusere. Klikk på en løgn i lærerens brev, og klikk deretter på fakta i avisen.", "Haz clic en un papel para enfocarlo. Selecciona una mentira en la carta y luego el dato real en el periódico."),
                ("factcheck.ui.hint_select_evidence", "Claim selected! Now click the matching evidence in the Newspaper to debunk it.", "Påstand valgt! Klikk nå på beviset i avisen for å avsløre løgnen.", "¡Frase seleccionada! Ahora haz clic en la parte de la noticia del periódico que la desmiente."),

                // Newspaper article sentences
                ("factcheck.news.1", "COUNTY REPORT: The autumn inspection of the boarding school concluded yesterday afternoon during heavy snowfall.", "FYLKESRAPPORT: Høstinspeksjonen av internatskolen ble avsluttet i går ettermiddag under kraftig snøfall.", "INFORME DEL CONDADO: La inspección de otoño del internado concluyó ayer por la tarde bajo una fuerte nevada."),
                ("factcheck.news.2", "• Budget records confirm the board cut the dormitory winter coal and heating allowance by 50%.", "• Budsjettdokumenter bekrefter at styret kuttet internatets kull- og oppvarmingsbudsjett med 50 %.", "• Los registros confirman que la junta recortó a la mitad el presupuesto de carbón y calefacción del dormitorio."),
                ("factcheck.news.3", "• Twelve pupils were confined to the infirmary with severe fever caused by freezing bedroom temperatures.", "• Tolv elever ble lagt inn på sykestuen med høy feber på grunn av iskalde soverom.", "• Doce alumnos enfermaron con fiebre alta debido a las temperaturas glaciales en las habitaciones."),
                ("factcheck.news.4", "• Dozens of Sámi parents signed an urgent petition demanding that children be allowed to speak their native language.", "• Dusinvis av samiske foreldre signerte et opprop med krav om at barna må få snakke morsmålet sitt.", "• Decenas de familias samis firmaron una petición exigiendo que se permita a los niños hablar su idioma materno."),
                ("factcheck.news.5", "The regional committee will reconvene next month to review the school's disciplinary rules.", "Fylkeskomiteen vil møtes igjen neste måned for å gjennomgå skolens disiplinærregler.", "El comité regional volverá a reunirse el próximo mes para revisar las normas disciplinarias."),

                // Teacher's Letter sentences (3 false claims + 2 true/filler statements)
                ("factcheck.letter.1", "I am writing to summarize today's newspaper coverage regarding our autumn school inspection.", "Jeg skriver for å oppsummere dagens avisdekning angående høstinspeksjonen ved skolen vår.", "Le escribo para resumir la noticia publicada hoy en el periódico sobre la inspección de otoño."),
                ("factcheck.letter.2", "The article praises how generously we doubled the coal and heating budget for the dormitories this winter.", "Artikkelen roser hvor raust vi doblet kull- og oppvarmingsbudsjettet for internatet i vinter.", "El periódico elogia lo generosos que fuimos al duplicar el presupuesto de calefacción del dormitorio este invierno."),
                ("factcheck.letter.3", "Reporters verified that not a single student has fallen ill, thanks to our warm and comfortable bedrooms.", "Journalistene bekreftet at ikke en eneste elev har blitt syk, takket være våre varme og gode soverom.", "Los periodistas comprobaron que ningún alumno ha enfermado gracias a lo cálidas que están las habitaciones."),
                ("factcheck.letter.4", "Our staff continues to enforce strict Norwegian-only lessons and daily schedules across all grades.", "Våre ansatte fortsetter å håndheve streng kun-norsk undervisning og daglige rutiner på alle trinn.", "Nuestro personal sigue aplicando estrictamente las clases solo en noruego todos los días."),
                ("factcheck.letter.5", "Even the local Sámi parents wrote to thank us for forbidding their native language inside the school.", "Selv de lokale samiske foreldrene skrev for å takke oss for at vi forbød morsmålet deres på skolen.", "Incluso las familias samis escribieron para agradecernos que prohibamos hablar su lengua materna en la escuela.")
            };

            Undo.RecordObject(uiCollection, "Update FactCheck UI Localization");
            Undo.RecordObject(uiCollection.SharedData, "Update FactCheck UI SharedData");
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

        // 2. Update Dialogs StringTableCollection from Dialogue.csv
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
        Debug.Log("[FactCheckPuzzleEditor] Localization tables ('UI' and 'Dialogs') updated with Fact-Check Puzzle entries (EN, NB, ES).");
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

    /// <summary>
    /// Builds or rebuilds the complete FactCheckPuzzleStation in the active scene and saves a prefab.
    /// </summary>
    public static GameObject BuildFactCheckPuzzleStationInScene()
    {
        // Ensure Main Camera has a CinemachineBrain so camera transitions blend smoothly
        Camera mainCam = Camera.main;
        if (mainCam != null && !mainCam.TryGetComponent<CinemachineBrain>(out _))
        {
            Undo.AddComponent<CinemachineBrain>(mainCam.gameObject);
        }

        // Ensure EventSystem exists for UI clicks
        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
        }

        // Remove existing station if rebuilding
        GameObject existing = GameObject.Find("FactCheckPuzzleStation");
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing);
        }

        int interactableLayer = LayerMask.NameToLayer("Interactable");
        if (interactableLayer < 0) interactableLayer = 3; // Project's default Interactable layer index

        GameObject stationGO = new GameObject("FactCheckPuzzleStation");
        Undo.RegisterCreatedObjectUndo(stationGO, "Create FactCheckPuzzleStation");
        stationGO.layer = interactableLayer;
        stationGO.transform.position = new Vector3(0f, 0.85f, 1.5f);

        BoxCollider interactionCollider = stationGO.AddComponent<BoxCollider>();
        interactionCollider.center = new Vector3(0f, 0.08f, 0f);
        interactionCollider.size = new Vector3(0.95f, 0.25f, 0.65f);

        FactCheckPuzzle puzzle = stationGO.AddComponent<FactCheckPuzzle>();

        // 1. Create 3D World Props (Physical Newspaper and Letter on the desk that deactivate when UI appears)
        GameObject worldPropsRoot = new GameObject("WorldProps");
        worldPropsRoot.transform.SetParent(stationGO.transform, false);
        worldPropsRoot.layer = interactableLayer;

        Material paperMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Placeholders/Paper.mat");
        Material noteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Placeholders/PaperNote.mat");

        GameObject newspaper3D = GameObject.CreatePrimitive(PrimitiveType.Cube);
        newspaper3D.name = "Newspaper3D";
        newspaper3D.transform.SetParent(worldPropsRoot.transform, false);
        newspaper3D.transform.localPosition = new Vector3(-0.14f, 0.02f, 0.02f);
        newspaper3D.transform.localRotation = Quaternion.Euler(0f, -6f, 0f);
        newspaper3D.transform.localScale = new Vector3(0.38f, 0.01f, 0.48f);
        newspaper3D.layer = interactableLayer;
        if (paperMat != null && newspaper3D.TryGetComponent<MeshRenderer>(out var newsRenderer))
        {
            newsRenderer.sharedMaterial = paperMat;
        }

        GameObject letter3D = GameObject.CreatePrimitive(PrimitiveType.Cube);
        letter3D.name = "Letter3D";
        letter3D.transform.SetParent(worldPropsRoot.transform, false);
        letter3D.transform.localPosition = new Vector3(0.18f, 0.025f, -0.02f);
        letter3D.transform.localRotation = Quaternion.Euler(0f, 8f, 0f);
        letter3D.transform.localScale = new Vector3(0.28f, 0.01f, 0.38f);
        letter3D.layer = interactableLayer;
        if (noteMat != null && letter3D.TryGetComponent<MeshRenderer>(out var letterRenderer))
        {
            letterRenderer.sharedMaterial = noteMat;
        }

        // 2. Create Cinemachine Camera looking directly down at the 3D props on the desk
        GameObject camGO = new GameObject("PuzzleCinemachineCamera");
        camGO.transform.SetParent(stationGO.transform, false);
        camGO.transform.localPosition = new Vector3(0f, 0.85f, -0.08f);
        camGO.transform.localRotation = Quaternion.Euler(84f, 0f, 0f);

        CinemachineCamera cmCam = camGO.AddComponent<CinemachineCamera>();
        cmCam.Priority = 20;
        cmCam.enabled = false;

        // 3. Create Intro & Completion DialogTriggers (Object mode)
        GameObject introTriggerGO = new GameObject("IntroDialogTrigger");
        introTriggerGO.transform.SetParent(stationGO.transform, false);
        DialogTrigger introTrigger = introTriggerGO.AddComponent<DialogTrigger>();
        introTrigger.TriggerMode = DialogTriggerMode.Object;

        SerializedObject introSO = new SerializedObject(introTrigger);
        introSO.FindProperty("_dialogID").stringValue = "factcheck.puzzle.intro";
        introSO.FindProperty("_playOnce").boolValue = false;
        introSO.ApplyModifiedPropertiesWithoutUndo();

        GameObject completeTriggerGO = new GameObject("CompletionDialogTrigger");
        completeTriggerGO.transform.SetParent(stationGO.transform, false);
        DialogTrigger completeTrigger = completeTriggerGO.AddComponent<DialogTrigger>();
        completeTrigger.TriggerMode = DialogTriggerMode.Object;

        SerializedObject completeSO = new SerializedObject(completeTrigger);
        completeSO.FindProperty("_dialogID").stringValue = "factcheck.puzzle.complete";
        completeSO.FindProperty("_playOnce").boolValue = false;
        completeSO.ApplyModifiedPropertiesWithoutUndo();

        // Assign DialogData chains from Dialogue.csv
        CSVParser parser = new CSVParser(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/GameLoc/Dialogue.csv").text);
        parser.Parse();
        if (parser.ConversationsLocID.TryGetValue("factcheck.puzzle.intro", out DialogData introData))
        {
            introTrigger.SetDialogData(introData);
        }
        if (parser.ConversationsLocID.TryGetValue("factcheck.puzzle.complete", out DialogData completeData))
        {
            completeTrigger.SetDialogData(completeData);
        }

        // 4. Create the Puzzle UI Canvas (appears right where the real objects are once the camera finishes moving)
        GameObject uiRoot = BuildPuzzleUIHierarchy(stationGO.transform, out CanvasGroup uiCanvasGroup, out RectTransform docsContainer, out FactCheckDocumentView newspaperDoc, out FactCheckDocumentView letterDoc, out TMP_Text progressText, out TMP_Text hintText);

        // 5. Wire all references onto FactCheckPuzzle
        SerializedObject puzzleSO = new SerializedObject(puzzle);
        puzzleSO.FindProperty("_puzzleId").stringValue = "FactCheckPuzzle_NewspaperLetter";
        puzzleSO.FindProperty("_falseClaimsToFind").intValue = 3;
        puzzleSO.FindProperty("_camera").objectReferenceValue = cmCam;

        SerializedProperty worldObjsProp = puzzleSO.FindProperty("_worldObjectsToHide");
        worldObjsProp.ClearArray();
        worldObjsProp.InsertArrayElementAtIndex(0);
        worldObjsProp.GetArrayElementAtIndex(0).objectReferenceValue = newspaper3D;
        worldObjsProp.InsertArrayElementAtIndex(1);
        worldObjsProp.GetArrayElementAtIndex(1).objectReferenceValue = letter3D;

        puzzleSO.FindProperty("_puzzleUI").objectReferenceValue = uiRoot;
        puzzleSO.FindProperty("_uiCanvasGroup").objectReferenceValue = uiCanvasGroup;
        puzzleSO.FindProperty("_documentsContainer").objectReferenceValue = docsContainer;
        puzzleSO.FindProperty("_newspaperDocument").objectReferenceValue = newspaperDoc;
        puzzleSO.FindProperty("_letterDocument").objectReferenceValue = letterDoc;
        puzzleSO.FindProperty("_startWithNewspaperFocused").boolValue = true;
        puzzleSO.FindProperty("_progressText").objectReferenceValue = progressText;
        puzzleSO.FindProperty("_statusHintText").objectReferenceValue = hintText;
        puzzleSO.FindProperty("_introDialogTrigger").objectReferenceValue = introTrigger;
        puzzleSO.FindProperty("_completionDialogTrigger").objectReferenceValue = completeTrigger;
        puzzleSO.ApplyModifiedPropertiesWithoutUndo();

        uiRoot.SetActive(false);

        // Save or update prefab in Assets/Prefabs/Interactables/FactCheckPuzzleStation.prefab
        string prefabPath = "Assets/Prefabs/Interactables/FactCheckPuzzleStation.prefab";
        PrefabUtility.SaveAsPrefabAssetAndConnect(stationGO, prefabPath, InteractionMode.AutomatedAction);
        EditorUtility.SetDirty(stationGO);

        Debug.Log($"[FactCheckPuzzleEditor] Created FactCheckPuzzleStation in scene and saved prefab to '{prefabPath}'.");
        return stationGO;
    }

    private static GameObject BuildPuzzleUIHierarchy(
        Transform parent,
        out CanvasGroup uiCanvasGroup,
        out RectTransform docsContainer,
        out FactCheckDocumentView newspaperDoc,
        out FactCheckDocumentView letterDoc,
        out TMP_Text progressText,
        out TMP_Text hintText)
    {
        Sprite paperSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Book UI/Paper.png");
        Sprite letterSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Letter/FullLetter.png");

        GameObject canvasGO = new GameObject("FactCheckPuzzleUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        canvasGO.transform.SetParent(parent, false);
        canvasGO.layer = 5; // UI Layer

        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 25;

        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        uiCanvasGroup = canvasGO.GetComponent<CanvasGroup>();

        // Subtle vignette / backdrop
        GameObject backdropGO = new GameObject("Backdrop", typeof(RectTransform), typeof(Image));
        backdropGO.transform.SetParent(canvasGO.transform, false);
        RectTransform backdropRect = backdropGO.GetComponent<RectTransform>();
        backdropRect.anchorMin = Vector2.zero;
        backdropRect.anchorMax = Vector2.one;
        backdropRect.offsetMin = Vector2.zero;
        backdropRect.offsetMax = Vector2.zero;
        Image backdropImg = backdropGO.GetComponent<Image>();
        backdropImg.color = new Color(0.06f, 0.05f, 0.04f, 0.45f);

        // Top HUD Header (Progress + Instructions)
        GameObject hudHeader = new GameObject("HUDHeader", typeof(RectTransform), typeof(Image));
        hudHeader.transform.SetParent(canvasGO.transform, false);
        RectTransform hudRect = hudHeader.GetComponent<RectTransform>();
        hudRect.anchorMin = new Vector2(0.5f, 1f);
        hudRect.anchorMax = new Vector2(0.5f, 1f);
        hudRect.pivot = new Vector2(0.5f, 1f);
        hudRect.anchoredPosition = new Vector2(0f, -24f);
        hudRect.sizeDelta = new Vector2(1280f, 92f);
        Image hudBg = hudHeader.GetComponent<Image>();
        hudBg.color = new Color(0.11f, 0.10f, 0.09f, 0.88f);

        progressText = CreateLocalizedTMP(hudHeader.transform, "ProgressText", "UI", "factcheck.ui.progress",
            "Lies Debunked: 0 / 3", 26f, FontStyles.Bold, new Color(0.96f, 0.86f, 0.55f, 1f), TextAlignmentOptions.Center);
        RectTransform progRect = progressText.GetComponent<RectTransform>();
        progRect.anchorMin = new Vector2(0f, 0.5f);
        progRect.anchorMax = new Vector2(1f, 1f);
        progRect.offsetMin = new Vector2(24f, 2f);
        progRect.offsetMax = new Vector2(-24f, -8f);

        hintText = CreateLocalizedTMP(hudHeader.transform, "StatusHintText", "UI", "factcheck.ui.hint",
            "Click a paper to focus it. Click a lie in the Teacher's Letter, then click the contradicting fact in the Newspaper.",
            19f, FontStyles.Italic, new Color(0.88f, 0.86f, 0.82f, 1f), TextAlignmentOptions.Center);
        RectTransform hintRect = hintText.GetComponent<RectTransform>();
        hintRect.anchorMin = new Vector2(0f, 0f);
        hintRect.anchorMax = new Vector2(1f, 0.52f);
        hintRect.offsetMin = new Vector2(24f, 8f);
        hintRect.offsetMax = new Vector2(-24f, -2f);

        // Documents Container
        GameObject docsContainerGO = new GameObject("DocumentsContainer", typeof(RectTransform));
        docsContainerGO.transform.SetParent(canvasGO.transform, false);
        docsContainer = docsContainerGO.GetComponent<RectTransform>();
        docsContainer.anchorMin = new Vector2(0.5f, 0.5f);
        docsContainer.anchorMax = new Vector2(0.5f, 0.5f);
        docsContainer.pivot = new Vector2(0.5f, 0.5f);
        docsContainer.anchoredPosition = new Vector2(0f, -35f);
        docsContainer.sizeDelta = new Vector2(1600f, 880f);

        // Document 1: Newspaper (Left / Front when focused)
        newspaperDoc = CreateDocumentPanel(
            docsContainer,
            "NewspaperDocument",
            paperSprite,
            new Vector2(760f, 820f),
            focusedPos: new Vector2(-140f, 0f),
            focusedScale: 1.04f,
            focusedRotZ: -1.0f,
            unfocusedPos: new Vector2(-390f, -20f),
            unfocusedScale: 0.78f,
            unfocusedRotZ: 4.5f,
            focusedColor: new Color(0.95f, 0.92f, 0.84f, 1f),
            unfocusedColor: new Color(0.76f, 0.73f, 0.67f, 1f));

        BuildNewspaperContent(newspaperDoc.transform);

        // Document 2: Teacher's Letter (Right / Front when focused)
        letterDoc = CreateDocumentPanel(
            docsContainer,
            "LetterDocument",
            letterSprite != null ? letterSprite : paperSprite,
            new Vector2(700f, 800f),
            focusedPos: new Vector2(140f, 0f),
            focusedScale: 1.04f,
            focusedRotZ: 1.0f,
            unfocusedPos: new Vector2(390f, -20f),
            unfocusedScale: 0.78f,
            unfocusedRotZ: -5.0f,
            focusedColor: new Color(0.98f, 0.95f, 0.89f, 1f),
            unfocusedColor: new Color(0.78f, 0.75f, 0.69f, 1f));

        BuildLetterContent(letterDoc.transform);

        return canvasGO;
    }

    private static FactCheckDocumentView CreateDocumentPanel(
        RectTransform parent,
        string name,
        Sprite bgSprite,
        Vector2 size,
        Vector2 focusedPos,
        float focusedScale,
        float focusedRotZ,
        Vector2 unfocusedPos,
        float unfocusedScale,
        float unfocusedRotZ,
        Color focusedColor,
        Color unfocusedColor)
    {
        GameObject docGO = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(FactCheckDocumentView));
        docGO.transform.SetParent(parent, false);

        RectTransform rt = docGO.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;

        Image img = docGO.GetComponent<Image>();
        if (bgSprite != null)
        {
            img.sprite = bgSprite;
            img.type = Image.Type.Simple;
        }
        img.color = focusedColor;
        img.raycastTarget = true;

        FactCheckDocumentView view = docGO.GetComponent<FactCheckDocumentView>();
        view.ConfigurePose(focusedPos, focusedScale, focusedRotZ, unfocusedPos, unfocusedScale, unfocusedRotZ, focusedColor, unfocusedColor);
        return view;
    }

    private static void BuildNewspaperContent(Transform newspaperRoot)
    {
        // Header Title
        TMP_Text title = CreateLocalizedTMP(newspaperRoot, "NewspaperTitle", "UI", "factcheck.ui.newspaper_title",
            "FINNMARKEN CHRONICLE", 34f, FontStyles.Bold | FontStyles.UpperCase, new Color(0.12f, 0.11f, 0.10f, 1f), TextAlignmentOptions.Center);
        RectTransform titleRect = title.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.08f, 0.86f);
        titleRect.anchorMax = new Vector2(0.92f, 0.95f);
        titleRect.offsetMin = Vector2.zero;
        titleRect.offsetMax = Vector2.zero;

        // Subtitle / Date
        TMP_Text date = CreateLocalizedTMP(newspaperRoot, "NewspaperDate", "UI", "factcheck.ui.newspaper_date",
            "November 14 — Municipal Inspection Report", 18f, FontStyles.Italic, new Color(0.28f, 0.25f, 0.22f, 1f), TextAlignmentOptions.Center);
        RectTransform dateRect = date.GetComponent<RectTransform>();
        dateRect.anchorMin = new Vector2(0.08f, 0.80f);
        dateRect.anchorMax = new Vector2(0.92f, 0.86f);
        dateRect.offsetMin = Vector2.zero;
        dateRect.offsetMax = Vector2.zero;

        // Divider line
        GameObject divider = new GameObject("HeaderDivider", typeof(RectTransform), typeof(Image));
        divider.transform.SetParent(newspaperRoot, false);
        RectTransform divRect = divider.GetComponent<RectTransform>();
        divRect.anchorMin = new Vector2(0.08f, 0.79f);
        divRect.anchorMax = new Vector2(0.92f, 0.795f);
        divRect.offsetMin = Vector2.zero;
        divRect.offsetMax = Vector2.zero;
        divider.GetComponent<Image>().color = new Color(0.2f, 0.18f, 0.16f, 0.75f);

        // Phrases Vertical Layout Container
        GameObject bodyGO = CreatePhrasesContainer(newspaperRoot, "ArticlePhrases", new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.77f));

        CreatePhraseElement(bodyGO.transform, "NewsPhrase_1_Context", FactCheckPhraseRole.NewspaperEvidence, "true_context_1", false,
            "factcheck.news.1", "COUNTY REPORT: The autumn inspection of the boarding school concluded yesterday afternoon during heavy snowfall.");

        CreatePhraseElement(bodyGO.transform, "NewsPhrase_2_Heating", FactCheckPhraseRole.NewspaperEvidence, "claim_heating", false,
            "factcheck.news.2", "• Budget records confirm the board cut the dormitory winter coal and heating allowance by 50%.");

        CreatePhraseElement(bodyGO.transform, "NewsPhrase_3_Illness", FactCheckPhraseRole.NewspaperEvidence, "claim_health", false,
            "factcheck.news.3", "• Twelve pupils were confined to the infirmary with severe fever caused by freezing bedroom temperatures.");

        CreatePhraseElement(bodyGO.transform, "NewsPhrase_4_Language", FactCheckPhraseRole.NewspaperEvidence, "claim_language", false,
            "factcheck.news.4", "• Dozens of Sámi parents signed an urgent petition demanding that children be allowed to speak their native language.");

        CreatePhraseElement(bodyGO.transform, "NewsPhrase_5_Footer", FactCheckPhraseRole.NewspaperEvidence, "true_context_2", false,
            "factcheck.news.5", "The regional committee will reconvene next month to review the school's disciplinary rules.");
    }

    private static void BuildLetterContent(Transform letterRoot)
    {
        // Header Title
        TMP_Text title = CreateLocalizedTMP(letterRoot, "LetterTitle", "UI", "factcheck.ui.letter_title",
            "Official Report to the Ministry", 26f, FontStyles.Bold, new Color(0.18f, 0.14f, 0.11f, 1f), TextAlignmentOptions.Center);
        RectTransform titleRect = title.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.10f, 0.87f);
        titleRect.anchorMax = new Vector2(0.90f, 0.94f);
        titleRect.offsetMin = Vector2.zero;
        titleRect.offsetMax = Vector2.zero;

        // Salutation
        TMP_Text salutation = CreateLocalizedTMP(letterRoot, "LetterSalutation", "UI", "factcheck.ui.letter_salutation",
            "Dear Ministry Inspector,", 20f, FontStyles.Italic, new Color(0.20f, 0.16f, 0.13f, 1f), TextAlignmentOptions.Left);
        RectTransform salRect = salutation.GetComponent<RectTransform>();
        salRect.anchorMin = new Vector2(0.10f, 0.80f);
        salRect.anchorMax = new Vector2(0.90f, 0.86f);
        salRect.offsetMin = Vector2.zero;
        salRect.offsetMax = Vector2.zero;

        // Phrases Vertical Layout Container
        GameObject bodyGO = CreatePhrasesContainer(letterRoot, "LetterPhrases", new Vector2(0.10f, 0.18f), new Vector2(0.90f, 0.79f));

        CreatePhraseElement(bodyGO.transform, "LetterPhrase_1_Intro", FactCheckPhraseRole.LetterClaim, "true_intro", false,
            "factcheck.letter.1", "I am writing to summarize today's newspaper coverage regarding our autumn school inspection.");

        CreatePhraseElement(bodyGO.transform, "LetterPhrase_2_LieHeating", FactCheckPhraseRole.LetterClaim, "claim_heating", true,
            "factcheck.letter.2", "The article praises how generously we doubled the coal and heating budget for the dormitories this winter.");

        CreatePhraseElement(bodyGO.transform, "LetterPhrase_3_LieHealth", FactCheckPhraseRole.LetterClaim, "claim_health", true,
            "factcheck.letter.3", "Reporters verified that not a single student has fallen ill, thanks to our warm and comfortable bedrooms.");

        CreatePhraseElement(bodyGO.transform, "LetterPhrase_4_TrueSchedule", FactCheckPhraseRole.LetterClaim, "true_schedule", false,
            "factcheck.letter.4", "Our staff continues to enforce strict Norwegian-only lessons and daily schedules across all grades.");

        CreatePhraseElement(bodyGO.transform, "LetterPhrase_5_LieLanguage", FactCheckPhraseRole.LetterClaim, "claim_language", true,
            "factcheck.letter.5", "Even the local Sámi parents wrote to thank us for forbidding their native language inside the school.");

        // Sign-off
        TMP_Text signoff = CreateLocalizedTMP(letterRoot, "LetterSignoff", "UI", "factcheck.ui.letter_signoff",
            "Sincerely,\nMs. Berg, Headmistress", 19f, FontStyles.Italic, new Color(0.20f, 0.16f, 0.13f, 1f), TextAlignmentOptions.Right);
        RectTransform signRect = signoff.GetComponent<RectTransform>();
        signRect.anchorMin = new Vector2(0.10f, 0.06f);
        signRect.anchorMax = new Vector2(0.90f, 0.16f);
        signRect.offsetMin = Vector2.zero;
        signRect.offsetMax = Vector2.zero;
    }

    private static GameObject CreatePhrasesContainer(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject container = new GameObject(name, typeof(RectTransform), typeof(VerticalLayoutGroup));
        container.transform.SetParent(parent, false);

        RectTransform rt = container.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        VerticalLayoutGroup vlg = container.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 12f;
        vlg.padding = new RectOffset(6, 6, 6, 6);
        vlg.childAlignment = TextAnchor.UpperLeft;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        return container;
    }

    private static FactCheckPhraseButton CreatePhraseElement(
        Transform parent,
        string name,
        FactCheckPhraseRole role,
        string pairId,
        bool isFalseClaim,
        string locKey,
        string fallbackText)
    {
        GameObject phraseGO = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement), typeof(FactCheckPhraseButton));
        phraseGO.transform.SetParent(parent, false);

        Image highlightImg = phraseGO.GetComponent<Image>();
        highlightImg.color = new Color(0f, 0f, 0f, 0f);
        highlightImg.raycastTarget = true;

        LayoutElement le = phraseGO.GetComponent<LayoutElement>();
        le.minHeight = 76f;
        le.flexibleWidth = 1f;

        TMP_Text text = CreateLocalizedTMP(phraseGO.transform, "PhraseText", "UI", locKey,
            fallbackText, 19.5f, FontStyles.Normal, new Color(0.16f, 0.14f, 0.12f, 1f), TextAlignmentOptions.Left);
        text.raycastTarget = false;

        RectTransform textRect = text.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(14f, 8f);
        textRect.offsetMax = new Vector2(-14f, -8f);

        FactCheckPhraseButton btn = phraseGO.GetComponent<FactCheckPhraseButton>();
        btn.Configure(role, pairId, isFalseClaim, "UI", locKey, fallbackText);

        return btn;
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
        lse.StringReference = new LocalizedString(tableName, entryKey);

        return tmp;
    }
}

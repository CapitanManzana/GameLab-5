using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Editor utility that creates the EndScene with Timeline/Video cutscene support,
/// wires ClassroomCompletionManager into ClassroomV2, and registers EndScene in Build Settings.
/// </summary>
public static class EndSceneSetupTool
{
    private const string EndScenePath = "Assets/Scenes/EndScene.unity";
    private const string ClassroomScenePath = "Assets/Scenes/Classroom/ClassroomV2.unity";
    private const string FaderPrefabPath = "Assets/Prefabs/UI/Fader.prefab";

    [MenuItem("Tools/Eclipse/Setup Classroom End Scene Flow")]
    public static void SetupClassroomEndSceneFlow()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        string originalScenePath = SceneManager.GetActiveScene().path;

        bool endSceneCreatedOrUpdated = EnsureEndScene();
        bool classroomUpdated = EnsureClassroomCompletionManager();
        bool buildSettingsUpdated = EnsureBuildSettingsIncludeEndScene();

        if (!string.IsNullOrEmpty(originalScenePath) && File.Exists(originalScenePath))
        {
            EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            $"[EndSceneSetupTool] Setup complete. " +
            $"EndScene ({EndScenePath}): {(endSceneCreatedOrUpdated ? "created/updated" : "kept existing")}, " +
            $"ClassroomV2 ({ClassroomScenePath}): {(classroomUpdated ? "ClassroomCompletionManager added" : "already configured or missing")}, " +
            $"BuildSettings: {(buildSettingsUpdated ? "EndScene added" : "already registered")}.");
    }

    private static bool EnsureEndScene()
    {
        if (File.Exists(EndScenePath))
        {
            bool overwrite = EditorUtility.DisplayDialog(
                "EndScene Already Exists",
                $"'{EndScenePath}' already exists. Do you want to recreate it?\n\nChoose 'Keep Existing' if you already customized a Timeline or cutscene in it.",
                "Recreate",
                "Keep Existing");

            if (!overwrite)
            {
                return false;
            }
        }

        Scene endScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = Color.black;
        }

        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        CreateFaderCanvas();
        CreateEndCutsceneManager();

        string directory = Path.GetDirectoryName(EndScenePath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        EditorSceneManager.SaveScene(endScene, EndScenePath);
        return true;
    }

    private static void CreateFaderCanvas()
    {
        GameObject faderPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FaderPrefabPath);
        if (faderPrefab == null)
        {
            Debug.LogWarning($"[EndSceneSetupTool] Fader prefab not found at '{FaderPrefabPath}'. Skipping Fader instantiation in EndScene.");
            return;
        }

        GameObject canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        GameObject faderInstance = PrefabUtility.InstantiatePrefab(faderPrefab) as GameObject;
        if (faderInstance != null)
        {
            faderInstance.transform.SetParent(canvasGo.transform, false);
            RectTransform rect = faderInstance.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }
        }
    }

    private static void CreateEndCutsceneManager()
    {
        GameObject managerGo = new GameObject("EndCutsceneManager");

        VideoPlayer videoPlayer = managerGo.AddComponent<VideoPlayer>();
        videoPlayer.playOnAwake = false;

        CutSceneHandler cutSceneHandler = managerGo.AddComponent<CutSceneHandler>();
        SerializedObject handlerSo = new SerializedObject(cutSceneHandler);
        SetStringProperty(handlerSo, "_streamingAssetsFileName", "EndCutscene.mp4");
        SetStringProperty(handlerSo, "_nextSceneName", "MainMenu");
        SetIntProperty(handlerSo, "_nextSceneBuildIndex", 1);
        SetBoolProperty(handlerSo, "_playOnStart", false);
        SetBoolProperty(handlerSo, "_allowSkip", true);
        handlerSo.ApplyModifiedPropertiesWithoutUndo();

        PlayableDirector director = managerGo.AddComponent<PlayableDirector>();
        director.playOnAwake = false;

        EndCutsceneController controller = managerGo.AddComponent<EndCutsceneController>();
        SerializedObject controllerSo = new SerializedObject(controller);
        SetObjectProperty(controllerSo, "_playableDirector", director);
        SetObjectProperty(controllerSo, "_videoCutSceneHandler", cutSceneHandler);
        SetStringProperty(controllerSo, "_nextSceneName", "MainMenu");
        SetIntProperty(controllerSo, "_fallbackBuildIndex", 1);
        SetBoolProperty(controllerSo, "_allowSkip", true);
        controllerSo.ApplyModifiedPropertiesWithoutUndo();
    }

    private static bool EnsureClassroomCompletionManager()
    {
        if (!File.Exists(ClassroomScenePath))
        {
            Debug.LogWarning($"[EndSceneSetupTool] Classroom scene not found at '{ClassroomScenePath}'.");
            return false;
        }

        Scene classroomScene = EditorSceneManager.OpenScene(ClassroomScenePath, OpenSceneMode.Single);
        ClassroomCompletionManager existing = Object.FindAnyObjectByType<ClassroomCompletionManager>(FindObjectsInactive.Include);
        if (existing != null)
        {
            return false;
        }

        GameObject managerGo = new GameObject("ClassroomCompletionManager");
        ClassroomCompletionManager manager = managerGo.AddComponent<ClassroomCompletionManager>();

        SerializedObject managerSo = new SerializedObject(manager);
        SetStringProperty(managerSo, "_targetSceneName", "EndScene");
        managerSo.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(classroomScene);
        EditorSceneManager.SaveScene(classroomScene);
        return true;
    }

    private static bool EnsureBuildSettingsIncludeEndScene()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        for (int i = 0; i < scenes.Count; i++)
        {
            if (scenes[i].path == EndScenePath)
            {
                if (!scenes[i].enabled)
                {
                    scenes[i].enabled = true;
                    EditorBuildSettings.scenes = scenes.ToArray();
                    return true;
                }
                return false;
            }
        }

        scenes.Add(new EditorBuildSettingsScene(EndScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        return true;
    }

    private static void SetStringProperty(SerializedObject so, string propName, string value)
    {
        SerializedProperty prop = so.FindProperty(propName);
        if (prop != null) prop.stringValue = value;
    }

    private static void SetIntProperty(SerializedObject so, string propName, int value)
    {
        SerializedProperty prop = so.FindProperty(propName);
        if (prop != null) prop.intValue = value;
    }

    private static void SetBoolProperty(SerializedObject so, string propName, bool value)
    {
        SerializedProperty prop = so.FindProperty(propName);
        if (prop != null) prop.boolValue = value;
    }

    private static void SetObjectProperty(SerializedObject so, string propName, Object value)
    {
        SerializedProperty prop = so.FindProperty(propName);
        if (prop != null) prop.objectReferenceValue = value;
    }
}

using UnityEngine;
using UnityEditor;
using Unity.Cinemachine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TMPro;
public class ToolsMenus
{
    private const string PLAYER_PREFAB = "Assets/Prefabs/Player/PLAYER.prefab";
    private const string INPUT_MANAGER_PREFAB = "Assets/Prefabs/Managers/InputManager.prefab";
    private const string UI_INTERACTION_PREFAB = "Assets/Prefabs/UI/InteractionUI.prefab";
    private const string UI_DIALOG_PREFAB = "Assets/Prefabs/UI/Dialog.prefab";
    private const string UI_BOOK_PREFAB = "Assets/Prefabs/UI/Book.prefab";
    private const string UI_ESCAPE_MENU_PREFAB = "Assets/Prefabs/UI/EscapeMenu.prefab";
    private const string UI_FADER_PREFAB = "Assets/Prefabs/UI/Fader.prefab";

    [MenuItem("Tools/Eclipse/SetUpScene")]
    private static void SetUpScene()
    {
        // CANVAS
        GameObject canvasGO = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

        Canvas canvas = canvasGO.GetComponent(typeof(Canvas)) as Canvas;
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasGO.GetComponent(typeof(CanvasScaler)) as CanvasScaler;
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        UIManager uIManager = canvasGO.AddComponent<UIManager>();

        Undo.RegisterCreatedObjectUndo(canvasGO, "Create Canvas");

        // EVENT SYSTEM
        if (Object.FindAnyObjectByType(typeof(EventSystem)) == null)
        {
            GameObject eventSystemGO = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(eventSystemGO, "Create EventSystem");
        }

        // PREFABS
        InstantiatePrefab(INPUT_MANAGER_PREFAB, "Instantiated InputManager prefab");
        GameObject player = InstantiatePrefab(PLAYER_PREFAB, "Instantiated Player prefab");

        GameObject interactionUI = InstantiatePrefab(UI_INTERACTION_PREFAB, "Instantiated InteractionUI prefab");
        GameObject dialog = InstantiatePrefab(UI_DIALOG_PREFAB, "Instantiated Dialog prefab");
        GameObject book = InstantiatePrefab(UI_BOOK_PREFAB, "Instantiated Book prefab");
        GameObject escapeMenu = InstantiatePrefab(UI_ESCAPE_MENU_PREFAB, "Instantiated EscapeMenu prefab");
        GameObject fader = InstantiatePrefab(UI_FADER_PREFAB, "Instantiated Fader prefab");

        interactionUI.transform.SetParent(canvasGO.transform, false);
        dialog.transform.SetParent(canvasGO.transform, false);
        book.transform.SetParent(canvasGO.transform, false);
        if (escapeMenu != null)
        {
            escapeMenu.transform.SetParent(canvasGO.transform, false);
            escapeMenu.SetActive(false);
        }
        fader.transform.SetParent(canvasGO.transform, false);

        fader.transform.SetAsLastSibling();

        uIManager.AddBook(book);
        if (escapeMenu != null) uIManager.AddEscapeMenu(escapeMenu);
        uIManager.AddFader(fader.GetComponent<Fader>());

        interactionUI.transform.localPosition = Vector3.zero;
        dialog.transform.localPosition = Vector3.zero;
        book.transform.localPosition = Vector3.zero;
        fader.transform.localPosition = Vector3.zero;

        RectTransform faderRect = fader.GetComponent<RectTransform>();
        if (faderRect != null)
        {
            faderRect.anchorMin = Vector2.zero;
            faderRect.anchorMax = Vector2.one;
            faderRect.offsetMin = Vector2.zero;
            faderRect.offsetMax = Vector2.zero;
        }

        Image knob = interactionUI.transform.Find("Knob").GetComponent<Image>();
        TMP_Text promt = interactionUI.transform.Find("InspectPromt").GetComponent<TMP_Text>();
        TMP_Text dialogText = dialog.transform.Find("DialogBox").GetComponent<TMP_Text>();
        TMP_Text name = dialog.transform.Find("Name").GetComponent<TMP_Text>();
        Image sprite = dialog.transform.Find("CharacterSprite").GetComponent<Image>();

        player.GetComponent<PlayerController>().SetReferences(knob, promt);
        player.GetComponent<DialogController>().SetReferences(dialogText, dialog, name, sprite);

        // ADD CINECHINE BRAIN TO MAIN CAMERA
        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            if (!mainCam.TryGetComponent<CinemachineBrain>(out var brain))
            {
                Undo.AddComponent<CinemachineBrain>(mainCam.gameObject);
            }
        }
        else
        {
            Debug.LogWarning("There is no main camera");
        }
    }

    private static GameObject InstantiatePrefab(string path, string undoKey)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);

        if (asset == null)
        {
            Debug.LogError($"Error loading the prefab path {path}");
            return null;
        }

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        instance.transform.position = Vector3.zero;

        Undo.RegisterCreatedObjectUndo(instance, undoKey);

        return instance;
    }

    private static void CreateCanvasAndEventSystem()
    {
        
    }
}

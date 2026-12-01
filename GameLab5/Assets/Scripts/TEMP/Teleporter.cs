using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.SceneManagement;

/// <summary>
/// Scene change trigger on interact.
/// </summary>
public class Teleporter : MonoBehaviour, IInteractable
{
    [SerializeField] private int _index = 0;
    [SerializeField] private string _promtMessage = "Go to";
    [SerializeField] private LocalizedString _localizedPrompt;

    public string PromptMessage => _promtMessage;

    public LocalizedString LocalizedPrompt
    {
        get
        {
            if (_localizedPrompt != null && !_localizedPrompt.IsEmpty) return _localizedPrompt;
            if (!string.IsNullOrEmpty(_promtMessage))
            {
                string lower = _promtMessage.ToLowerInvariant();
                if (lower.Contains("hallway") || lower.Contains("pasillo") || lower.Contains("gang"))
                    return new LocalizedString("UI", "prompt.goto_hallway");
                if (lower.Contains("classroom") || lower.Contains("clase") || lower.Contains("aula") || lower.Contains("klasserom"))
                    return new LocalizedString("UI", "prompt.goto_classroom");
                if (lower.Contains("bedroom") || lower.Contains("habitación") || lower.Contains("habitacion") || lower.Contains("soverom"))
                    return new LocalizedString("UI", "prompt.goto_bedroom");
                if (lower.Contains("dormitory") || lower.Contains("dormitorio") || lower.Contains("sovesalen"))
                    return new LocalizedString("UI", "prompt.goto_dormitory");
                if (lower.Contains("exit") || lower.Contains("salir") || lower.Contains("forlat"))
                    return new LocalizedString("UI", "prompt.exit_dormitory");
            }

            // Fallback context based on destination scene build index
            if (_index == 2)
                return new LocalizedString("UI", "prompt.goto_dormitory");
            if (_index == 4 || _index == 5)
                return new LocalizedString("UI", "prompt.goto_hallway");

            return new LocalizedString("UI", "prompt.goto");
        }
    }

    public void OnInteract(PlayerController player)
    {
        PlayerController.NotifyOutgoingScene();

        int targetIndex = _index;

        // Play the DormToClass exit cutscene only once per playthrough; subsequent transitions go straight to Classroom.
        if (IsDormToClassTarget(targetIndex))
        {
            if (SaveManager.Instance != null)
            {
                if (SaveManager.Instance.HasDormToClassCutscenePlayed)
                {
                    targetIndex = ResolveClassroomBuildIndex(targetIndex);
                }
                else
                {
                    SaveManager.Instance.MarkDormToClassCutscenePlayed();
                }
            }
        }

        // Interacting with the door leading to DormToClass (index 4) or Classroom (index 5) unlocks the Classroom level
        if ((targetIndex == 4 || targetIndex == 5) && SaveManager.Instance != null)
        {
            SaveManager.Instance.UnlockClassroom();
        }

        SaveManager.SaveOnSceneTransition(targetIndex, _promtMessage);

        Fader fader = (UIManager.Instance != null && UIManager.Instance.Fader != null)
            ? UIManager.Instance.Fader
            : (Fader.Instance != null ? Fader.Instance : FindAnyObjectByType<Fader>(FindObjectsInactive.Include));

        if (fader != null)
        {
            fader.FadeAndChangeScene(targetIndex);
        }
        else
        {
            SceneManager.LoadScene(targetIndex);
        }
    }

    private static bool IsDormToClassTarget(int buildIndex)
    {
        if (buildIndex < 0 || buildIndex >= SceneManager.sceneCountInBuildSettings)
        {
            return buildIndex == 4;
        }

        string scenePath = SceneUtility.GetScenePathByBuildIndex(buildIndex);
        if (!string.IsNullOrEmpty(scenePath) &&
            scenePath.IndexOf("DormToClass", System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return true;
        }

        return buildIndex == 4 && string.IsNullOrEmpty(scenePath);
    }

    private static int ResolveClassroomBuildIndex(int fallbackIndex)
    {
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string scenePath = SceneUtility.GetScenePathByBuildIndex(i);
            if (!string.IsNullOrEmpty(scenePath) &&
                scenePath.IndexOf("ClassroomV2", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return i;
            }
        }

        return SceneManager.sceneCountInBuildSettings > 5 ? 5 : fallbackIndex;
    }
}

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
            if (_index == 4)
                return new LocalizedString("UI", "prompt.goto_hallway");

            return new LocalizedString("UI", "prompt.goto");
        }
    }

    public void OnInteract(PlayerController player)
    {
        PlayerController.NotifyOutgoingScene();

        // Interacting with the door leading to Classroom (index 4) unlocks the Classroom level
        if (_index == 4 && SaveManager.Instance != null)
        {
            SaveManager.Instance.UnlockClassroom();
        }

        SaveManager.SaveOnSceneTransition(_index, _promtMessage);

        // Transitions between Dormitory (2) and Classroom (4) go through the BookLevelSelector scene
        if (_index == 2 || _index == 4)
        {
            const string bookSelectorScene = "BookLevelSelector";
            if (UIManager.Instance != null && UIManager.Instance.Fader != null)
            {
                UIManager.Instance.Fader.FadeAndChangeScene(bookSelectorScene);
            }
            else if (Fader.Instance != null)
            {
                Fader.Instance.FadeAndChangeScene(bookSelectorScene);
            }
            else
            {
                SceneManager.LoadScene(bookSelectorScene);
            }
            return;
        }

        if (UIManager.Instance != null && UIManager.Instance.Fader != null)
        {
            UIManager.Instance.Fader.FadeAndChangeScene(_index);
        }
        else if (Fader.Instance != null)
        {
            Fader.Instance.FadeAndChangeScene(_index);
        }
        else
        {
            SceneManager.LoadScene(_index);
        }
    }
}

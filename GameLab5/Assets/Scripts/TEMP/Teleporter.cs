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

        // Interacting with the door leading to DormToClass (index 4) or Classroom (index 5) unlocks the Classroom level
        if ((_index == 4 || _index == 5) && SaveManager.Instance != null)
        {
            SaveManager.Instance.UnlockClassroom();
        }

        SaveManager.SaveOnSceneTransition(_index, _promtMessage);

        Fader fader = (UIManager.Instance != null && UIManager.Instance.Fader != null)
            ? UIManager.Instance.Fader
            : (Fader.Instance != null ? Fader.Instance : FindAnyObjectByType<Fader>(FindObjectsInactive.Include));

        if (fader != null)
        {
            fader.FadeAndChangeScene(_index);
        }
        else
        {
            SceneManager.LoadScene(_index);
        }
    }
}

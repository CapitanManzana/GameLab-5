using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.SceneManagement;

/// <summary>
/// Temporary placeholder for changing scenes on interact.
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
                if (lower.Contains("exit") || lower.Contains("salir") || lower.Contains("forlat"))
                    return new LocalizedString("UI", "prompt.exit_dormitory");
                if (lower.Contains("dormitory") || lower.Contains("dormitorio") || lower.Contains("sovesalen"))
                    return new LocalizedString("UI", "prompt.goto_dormitory");
            }
            return new LocalizedString("UI", "prompt.goto");
        }
    }

    public void OnInteract(PlayerController player)
    {
        PlayerController.NotifyOutgoingScene();
        UIManager.Instance.Fader.FadeAndChangeScene(_index);
    }
}

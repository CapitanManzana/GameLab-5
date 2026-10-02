using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Temporary placeholder for changing scenes on interact.
/// </summary>
public class Teleporter : MonoBehaviour, IInteractable
{
    [SerializeField] private int _index = 0;
    [SerializeField] private string _promtMessage = "Go to";

    public string PromptMessage => _promtMessage;

    public void OnInteract(PlayerController player)
    {
        //UIManager.Instance.Fader.FadeAndChangeScene(_index);
        UIManager.Instance.UIInform("This is a placeholder for scene transition. The scene index is: " + _index);
    }
}

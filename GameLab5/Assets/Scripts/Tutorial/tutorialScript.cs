using UnityEngine;

/// <summary>
/// Controls toggling the on-screen tutorial UI when the player presses the H key.
/// Properly manages subscription to InputManager to avoid event leaks or MissingReferenceExceptions
/// across repeated game loads.
/// </summary>
public class tutorialScript : MonoBehaviour 
{
    private void Start() 
    {
        if (InputManager.Instance != null)
        {
            InputManager.Instance.OnHPressed -= HideUI;
            InputManager.Instance.OnHPressed += HideUI;
        }
    }

    private void OnDestroy() 
    {
        if (InputManager.Instance != null)
        {
            InputManager.Instance.OnHPressed -= HideUI;
        }
    }

    private void HideUI() 
    {
        if (this == null) return;
        gameObject.SetActive(!gameObject.activeSelf);
    }
}

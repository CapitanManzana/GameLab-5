using UnityEngine;
using UnityEngine.InputSystem;

public class tutorialScript : MonoBehaviour {
    private void Start() {
        InputManager.Instance.OnHPressed += HideUI;
    }

    private void OnDestroy()
    {
        InputManager.Instance.OnHPressed -= HideUI;
    }

    private void HideUI() {
        gameObject.SetActive(!gameObject.activeSelf);
    }
}

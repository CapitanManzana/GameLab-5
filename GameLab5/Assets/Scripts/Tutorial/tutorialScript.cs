using UnityEngine;
using UnityEngine.InputSystem;

public class tutorialScript : MonoBehaviour {
    private void Start() {
        InputManager.Instance.OnHPressed += HideUI;
    }

    private void HideUI() {
        InputManager.Instance.OnHPressed -= HideUI;
        Destroy(this.gameObject);
    }
}

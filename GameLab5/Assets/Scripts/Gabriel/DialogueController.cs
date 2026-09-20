using UnityEngine;
using UnityEngine.InputSystem;

public class DialogueController : MonoBehaviour
{
    private bool isTalking = false;
    private Transform playerPosition;
    private DialogueTemplate dialog;
    private InputAction interactAction;
    public string[] DialogueText;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        playerPosition = GameObject.Find("PLAYER").transform;
        dialog = GameObject.Find("PLAYER").GetComponent<DialogueTemplate>();
        interactAction = InputSystem.actions.FindAction("Interact");
    }

    private void FixedUpdate() {
        if (interactAction.IsPressed()) {
            if (Vector3.Distance(playerPosition.position, transform.position) < 7f) {
                dialog.DialogeStart(DialogueText);
                
            }
            else if (Vector3.Distance(playerPosition.position, transform.position) >7f) {
                dialog.DialogeLeft();
                
            }
        }
    }
}

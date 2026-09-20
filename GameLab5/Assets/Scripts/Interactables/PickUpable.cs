using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;


public class PickUpable : MonoBehaviour
{
    [SerializeField] TMP_Text noteText;
    [SerializeField] TMP_Text pickUpText;
    GameObject player;
    [SerializeField] Transform notePlacement;
    [SerializeField] GameObject paperUI;

    //public InputActionReference interactRefrance;

    bool canPickUp;

    private void Start()
    {
        pickUpText.gameObject.SetActive(false);
        player = FindAnyObjectByType<PlayerController>().gameObject;
        paperUI.SetActive(false);

        //interactRefrance.action.Enable();
        //interactRefrance.action.performed += OnClickPerformed;
    }

    private void Update()
    {
        if (InputManager.Instance.InteractTriggered)
        {
            OnClickPerformed();
        }
    }


    private void OnTriggerStay(Collider other)
    {
        pickUpText.gameObject.SetActive(true);
        pickUpText.rectTransform.LookAt(player.transform.position);
        canPickUp = true;
    }

    private void OnTriggerExit(Collider other)
    {
        canPickUp=false;
    }

    void OnClickPerformed()
    {
        Debug.Log("click");
        Debug.Log(canPickUp);
        OnPickUp();
    }

    void OnPickUp()
    {
        if (!canPickUp) return;
        paperUI.SetActive(true);
        gameObject.SetActive(false );

    }

    //private void OnDisable()
    //{
    //    interactRefrance.action.performed -= OnClickPerformed;
    //}
}

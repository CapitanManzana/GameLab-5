using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;


public class PickUpable : MonoBehaviour
{
    [SerializeField] TMP_Text noteText;
    [SerializeField] TMP_Text pickUpText;
    GameObject player;
    [SerializeField] Transform notePlacement;

    //public InputActionReference interactRefrance;

    bool canPickUp;

    private void Start()
    {
        pickUpText.gameObject.SetActive(false);
        player = FindAnyObjectByType<PlayerController>().gameObject;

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

    void OnClickPerformed()
    {
        Debug.Log("click");
        Debug.Log(canPickUp);
        OnPickUp();
    }

    void OnPickUp()
    {
        if (!canPickUp) return;
        transform.position = notePlacement.position;

    }

    //private void OnDisable()
    //{
    //    interactRefrance.action.performed -= OnClickPerformed;
    //}
}

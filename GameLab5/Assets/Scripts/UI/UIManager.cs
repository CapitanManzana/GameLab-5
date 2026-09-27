using UnityEngine;
using UnityEngine.InputSystem;

public class UIManager : MonoBehaviour
{
    [SerializeField] GameObject bookCanvas;
    bool isOpen;

    private void Start()
    {
        bookCanvas.SetActive(false);
        isOpen = false;
    }

    private void Update()
    {
        if (InputManager.Instance.BookOpened)
        {
            OnQPerformed();
        }
    }

    void OnQPerformed()
    {
        Debug.Log("Test");
        bookCanvas.SetActive(isOpen);
        isOpen = !isOpen;
    }

}

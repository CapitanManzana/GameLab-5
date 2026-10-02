using System.Collections;
using UnityEngine;

public class CutSceneHandler : MonoBehaviour
{
    float videoLength = 7.5f;
    [SerializeField] GameObject menu;

    private void Start()
    {
        StartCoroutine (ActivateMenu ());
    }

    IEnumerator ActivateMenu()
    {
        yield return new WaitForSeconds(videoLength);
        menu.SetActive(true);
        gameObject.SetActive(false);
    }
}

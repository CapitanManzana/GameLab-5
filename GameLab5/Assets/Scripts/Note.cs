using DG.Tweening;
using UnityEngine;

public class Note : MonoBehaviour, IInteractable
{
    public string PromptMessage => "Examine Note";

    public void OnInteract(PlayerController player)
    {
        if (player.GetHandTransform() == null || player.GetViewTransform() == null) return;
        InputManager.Instance.DisablePlayerInput();

        Sequence interaccionSecuencia = DOTween.Sequence();
        interaccionSecuencia.Append(transform.DOMove(player.GetViewTransform().position, 1.0f));
        interaccionSecuencia.Append(transform.DOLocalRotate(new Vector3(90,90,0), 1.0f));
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}

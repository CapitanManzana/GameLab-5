
using System.Collections;
using TMPro;
using UnityEngine;

public class DialogueTemplate : MonoBehaviour {
    [SerializeField]
    private bool isTalking = false;
    [SerializeField]
    private TMP_Text textBox;
    [SerializeField]
    private GameObject textBoxParent;
    // holds the text
    [SerializeField]
    private string[] currentDialogue;
    public int currentDialogElement = 0;

    //The speed at which letters appear
    private float typingSpeed = 0.04f;

    [SerializeField]
    private float textSize = 32f;

    [SerializeField]
    private Animator m_animator;

    public void DialogeStart(string[] dialogText) {
        currentDialogue = dialogText;
        if (isTalking == false) {
            StartCoroutine(TypeText(currentDialogue));
        }
    }
    public void DialogeLeft() {
        StopAllCoroutines();
        new WaitForSeconds(0.5f);
        currentDialogElement = 0;
        Debug.LogWarning("Trigger Zone Left");
        textBox.text = "";
        textBoxParent.SetActive(false);
        isTalking = false;
    }

    IEnumerator TypeText(string[] currentDialog) {
        textBox.text = "";
        isTalking = true;
        textBoxParent.SetActive(true);
        foreach (string line in currentDialog) {


            foreach (char c in line) {
                if (c == '+') {
                    textBox.text += "\n";
                    continue;
                }

                //textBox.fontSize = textSize * Random.Range(0.4f, 1.6f);
                textBox.text += c;
                // Randomizes appearance
                float randomizeSpeed = typingSpeed * Random.Range(0.6f, 1.4f);
                yield return new WaitForSeconds(randomizeSpeed);

            }
            currentDialogElement++;
            yield return new WaitForSeconds(2f);
            textBox.text = "";
        }
        if (currentDialogElement >= currentDialog.Length) {
            DialogeLeft();
        }
    }
}


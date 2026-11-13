using NUnit.Framework;
using UnityEngine;

public class DialogueColorController : MonoBehaviour
{
    [Header("Young Sahka")]
    [SerializeField] Color youngSahkaColor;

    [Header("Old Sahka")]
    [SerializeField] Color oldSahkaColor;

    [Header("Juhan")]
    [SerializeField] Color juhanColor;

    [Header("Greta")]
    [SerializeField] Color gretaColor;


    public Color GetColorForCharacter(string character)
    {
        switch (character)
        {
            case "YoungSahka":
                return youngSahkaColor;
            case "OldSahka":
                return oldSahkaColor;
            case "Juhan":
                return juhanColor;
            case "Greta":
                return gretaColor;
            default:
                return Color.white; // Default color if character is not recognized
        }
    }


    public enum Character
    {
        YoungSahka,
        OldSahka,
        Juhan,
        Greta
    }

    public string character;

    //private void Start()
    //{
    //    // Set the color of the dialogue text based on the selected character
    //    switch (character)
    //    {
    //        case Character.YoungSahka:
    //            GetComponent<UnityEngine.UI.Text>().color = youngSahkaColor;
    //            break;
    //        case Character.OldSahka:
    //            GetComponent<UnityEngine.UI.Text>().color = oldSahkaColor;
    //            break;
    //        case Character.Juhan:
    //            GetComponent<UnityEngine.UI.Text>().color = juhanColor;
    //            break;
    //        case Character.Greta:
    //            GetComponent<UnityEngine.UI.Text>().color = gretaColor;
    //            break;
    //    }
    //}
}

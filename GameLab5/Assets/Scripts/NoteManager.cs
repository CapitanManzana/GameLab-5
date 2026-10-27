using System.Collections.Generic;
using UnityEngine;

public class NoteManager : MonoBehaviour
{

    [SerializeField] private List<string> notes = new List<string>();
    [field: SerializeField] public int CurrentNoteIndex { get; private set; } = 0;
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    public string GetNextNoteId()
    {
        string id = notes[CurrentNoteIndex];
        CurrentNoteIndex++;
        return id;
    }
}

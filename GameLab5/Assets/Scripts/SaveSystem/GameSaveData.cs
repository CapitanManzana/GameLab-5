using System;
using System.Collections.Generic;
using UnityEngine;

/* =========================================================================================================
 * GAME SAVE DATA
 * =========================================================================================================
 * Pure serializable DTOs for storing game state into JSON.
 * Compatible with Unity's JsonUtility and fully optimized for WebGL (zero IL2CPP stripping issues).
 * =========================================================================================================
 */

/// <summary>
/// Serializable wrapper for Vector3 to ensure 100% reliable JsonUtility serialization.
/// </summary>
[Serializable]
public class Vector3Data
{
    public float x;
    public float y;
    public float z;

    public Vector3Data() { }

    public Vector3Data(Vector3 vector)
    {
        x = vector.x;
        y = vector.y;
        z = vector.z;
    }

    public Vector3 ToVector3() => new Vector3(x, y, z);
}

/// <summary>
/// Stores player transform and camera look angles.
/// </summary>
[Serializable]
public class PlayerSaveData
{
    public Vector3Data position = new Vector3Data();
    public Vector3Data rotationEuler = new Vector3Data();
    public float cameraPitch;
}

/// <summary>
/// Stores the state of an individual puzzle.
/// </summary>
[Serializable]
public class PuzzleSaveData
{
    public string puzzleId;
    public bool isSolved;
    public int collectedPieces;
    public int totalPieces;
}

/// <summary>
/// Stores custom state for generic world objects (doors, chests, interactables).
/// </summary>
[Serializable]
public class CustomObjectSaveData
{
    public string objectId;
    public bool isActive;
    public string extraState;
}

/// <summary>
/// Root data structure representing the full state of a saved game.
/// </summary>
[Serializable]
public class GameSaveData
{
    [Tooltip("Build index of the saved scene.")]
    public int sceneBuildIndex;

    [Tooltip("Name of the saved scene.")]
    public string sceneName;

    [Tooltip("Timestamp when the save was created.")]
    public string saveTimestamp;

    [Tooltip("Player position and rotation.")]
    public PlayerSaveData player = new PlayerSaveData();

    [Tooltip("List of unique IDs for all pickable objects that have been gathered/removed.")]
    public List<string> collectedObjectIds = new List<string>();

    [Tooltip("List of all puzzle states.")]
    public List<PuzzleSaveData> puzzles = new List<PuzzleSaveData>();

    [Tooltip("List of generic saveable objects in the world.")]
    public List<CustomObjectSaveData> customObjects = new List<CustomObjectSaveData>();

    [Tooltip("List of unique IDs or DialogIDs for dialogue triggers that have already been played/read.")]
    public List<string> readDialogTriggerIds = new List<string>();

    [Tooltip("Whether the Classroom level has been unlocked in this playthrough.")]
    public bool classroomUnlocked;

    [Tooltip("Whether the DormToClass exit cutscene has already been played in this playthrough.")]
    public bool dormToClassCutscenePlayed;
}

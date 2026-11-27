using UnityEngine.Localization;

/// <summary>
/// Interface for objects that can be examined or interacted with (e.g., doors, notes, photos, pickups).
/// Follows narrative exploration mechanics.
/// </summary>
public interface IInteractable
{
    /// <summary>
    /// Text prompt displayed when the player focuses on this interactable (e.g., "Examine note", "Pick up").
    /// </summary>
    string PromptMessage { get; }

    /// <summary>
    /// Optional LocalizedString reference from Unity Localization.
    /// If null or empty, the system falls back to resolving PromptMessage against the "UI" table.
    /// </summary>
    LocalizedString LocalizedPrompt => null;

    /// <summary>
    /// If true, interacting with this object enters an examination state that halts player movement and unlocks the cursor (e.g., examining a 3D note).
    /// If false, the interaction triggers without freezing the player (e.g., picking up an item, flipping a switch, opening a door).
    /// </summary>
    bool FreezePlayer => false;

    /// <summary>
    /// Returns true if the player can currently interact with this object.
    /// </summary>
    bool CanInteract() => true;

    /// <summary>
    /// Executed when the player triggers the interaction.
    /// </summary>
    void OnInteract(PlayerController player);

    /// <summary>
    /// Executed when the player exits the interaction (e.g., closes a note, stops examining an object).
    /// </summary>
    void OnExitInteract() { }
}

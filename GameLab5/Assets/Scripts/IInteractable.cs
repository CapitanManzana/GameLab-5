/// <summary>
/// Interface for objects that can be examined or interacted with (e.g., doors, notes, photos, drawers).
/// Follows narrative exploration mechanics.
/// </summary>
public interface IInteractable
{
    /// <summary>
    /// Text prompt displayed when the player focuses on this interactable (e.g., "Examine note", "Open door").
    /// </summary>
    string PromptMessage { get; }

    /// <summary>
    /// Executed when the player triggers the interaction.
    /// </summary>
    void OnInteract(PlayerController player);

    /// <summary>
    /// Executed when the player exits the interaction (e.g., closes a note, stops examining an object).
    /// </summary>
    void OnExitInteract();
}

# Script Reference (C# API)

This section provides technical documentation for all core C# classes and components in the **GameLab 5** project.

All member descriptions, parameter details, and remarks are extracted automatically from XML documentation comments (`/// <summary>`, `/// <param>`, etc.) written directly in the source code.

---

### Core Gameplay Components

* <xref:GameLab5.Note>
  * MonoBehaviour component for examinable letters, notes, and environmental documents.
* <xref:GameLab5.InteractableRotator>
  * Helper component enabling smooth 3D mouse rotation during inspection.
* <xref:GameLab5.PlayerController>
  * First-person player controller (walk, sprint, crouch, jump, look, and interaction raycasting).
* <xref:GameLab5.InputManager>
  * Global Singleton manager handling action maps and bindings via Unity's New Input System.
* <xref:GameLab5.IInteractable>
  * Base interface implemented by all objects the player can focus on and interact with.

---

### C# Documentation Standard

To document a new script, field, or method so that it appears formatted in this portal, use standard C# XML comments:

```csharp
/// <summary>
/// Clear and concise description of the purpose of this class or method.
/// </summary>
/// <param name="player">Reference to the player controller triggering the interaction.</param>
/// <returns>True if the interaction succeeded; false otherwise.</returns>
```

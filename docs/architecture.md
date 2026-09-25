# Architecture & Class Diagrams

This document is **automatically generated** from the project's C# scripts located in `GameLab5/Assets/Scripts`. It provides a high-level view of system components, class hierarchies, and communication patterns.

> [!TIP]
> This diagram renders interactively with full dark theme support powered by **Mermaid.js** in DocFX.

---

## Complete UML Class Diagram

```mermaid
classDiagram
    direction TB

    %% --- Subsystem: Core ---
    class IInteractable {
        <<interface>>
        +string PromptMessage
        +OnInteract(PlayerController player)
        +OnExitInteract()
    }
    class InputManager {
        +InputManager Instance
        +Vector2 MoveInput
        +Vector2 LookInput
        +bool IsSprinting
        +bool IsCrouching
        +bool InteractTriggered
        +bool InteractHeld
        +bool BookOpened
        +bool BookHeld
        +bool ExitInteractTriggered
        +... (9 more members)
    }
    class InteractableRotator {
        +float RotationSpeed
        +float SmoothSpeed
        +Note Note
        +UnityEvent OnHoverEnter
        +UnityEvent OnHoverExit
        +UnityEvent OnDragStart
        +UnityEvent OnDragEnd
        +bool IsEnabled
        +bool IsHovered
        +bool IsDragging
        +... (11 more members)
    }
    class LevelSwitcher {
        -int nextScene
    }
    class Note {
        +string PromptMessage
        +bool FreezePlayer
        +UnityEvent OnInteractionStartedEvent
        +UnityEvent OnInteractionExitEvent
        -string _promptMessage
        -string _noteText
        -TMP_Text _tmpText
        -float _transitionDuration
        +UpdateNoteText()
        +OnInteract(PlayerController player)
        +... (1 more members)
    }
    class PlayerController {
        +bool IsGrounded
        +bool IsMoving
        +bool IsSprinting
        +bool IsCrouching
        +float CurrentSpeed
        +IInteractable CurrentInteractable
        +bool IsInteracting
        -CharacterController _characterController
        -Transform _cameraHolder
        -float _walkSpeed
        +... (31 more members)
    }

    %% --- Subsystem: Gabriel ---
    class DialogueController {
        +string[] DialogueText
    }
    class DialogueTemplate {
        +int currentDialogElement
        -bool isTalking
        -TMP_Text textBox
        -GameObject textBoxParent
        -string[] currentDialogue
        -float textSize
        -Animator m_animator
        +DialogeStart(string[] dialogText)
        +DialogeLeft()
    }

    %% --- Subsystem: Interactables ---
    class PickUpable {
        +string PromptMessage
        +bool FreezePlayer
        -string _promptMessage
        -GameObject _paperUI
        +OnInteract(PlayerController player)
        +OnExitInteract()
    }

    %% --- Subsystem: UI ---
    class UIManager {
        -GameObject bookCanvas
    }

    %% --- Relationships ---
    IInteractable ..> PlayerController : uses
    InteractableRotator --> Note : references
    Note --> InteractableRotator : references
    Note ..> PlayerController : uses
    IInteractable <|.. Note : implements
    PlayerController --> IInteractable : references
    DialogueController --> DialogueTemplate : references
    PickUpable ..> PlayerController : uses
    IInteractable <|.. PickUpable : implements
```

---

## Subsystem Breakdown

### Subsystem: Core
* **`IInteractable`** (*interface*): Interface for objects that can be examined or interacted with (e.g., doors, notes, photos, pickups). Follows narrative exploration mechanics.
* **`InputManager`** (*class*): Centralized input manager using Unity's new Input System. Implements the Singleton pattern for global access from any script.
* **`InteractableRotator`** (*class*): Reusable component that allows any interactable object with a Collider to be smoothly inspected and rotated with the mouse pointer. Rotates only when the mouse is over the object (or actively dragging after starting on it).
* **`LevelSwitcher`** (*class*): Game component.
* **`Note`** (*class*): Game component.
* **`PlayerController`** (*class*): First-person exploration controller tailored for narrative adventure games (e.g. What Remains of Edith Finch). Emphasizes smooth, immersive movement, deliberate pacing, camera inspection, and contextual interactions.

### Subsystem: Gabriel
* **`DialogueController`** (*class*): Game component.
* **`DialogueTemplate`** (*class*): Game component.

### Subsystem: Interactables
* **`PickUpable`** (*class*): An interactable item that can be picked up without freezing player movement. Implements IInteractable for seamless integration with PlayerController.

### Subsystem: UI
* **`UIManager`** (*class*): Game component.


---

## Component Index

| Type | Kind | Subsystem / Path | Implements / Inherits | Description |
| :--- | :--- | :--- | :--- | :--- |
| **`IInteractable`** | `interface` | `IInteractable.cs` | None | Interface for objects that can be examined or interacted with (e.g., doors, notes, photos, pickups). Follows narrative exploration mechanics. |
| **`InputManager`** | `class` | `InputManager.cs` | MonoBehaviour | Centralized input manager using Unity's new Input System. Implements the Singleton pattern for global access from any script. |
| **`InteractableRotator`** | `class` | `InteractableRotator.cs` | MonoBehaviour | Reusable component that allows any interactable object with a Collider to be smoothly inspected and rotated with the mouse pointer. Rotates only when the mouse is over the object (or actively dragging after starting on it). |
| **`LevelSwitcher`** | `class` | `LevelSwitcher.cs` | MonoBehaviour | Game component. |
| **`Note`** | `class` | `Note.cs` | MonoBehaviour, IInteractable | Game component. |
| **`PlayerController`** | `class` | `PlayerController.cs` | MonoBehaviour | First-person exploration controller tailored for narrative adventure games (e.g. What Remains of Edith Finch). Emphasizes smooth, immersive movement, deliberate pacing, camera inspection, and contextual interactions. |
| **`DialogueController`** | `class` | `Gabriel/DialogueController.cs` | MonoBehaviour | Game component. |
| **`DialogueTemplate`** | `class` | `Gabriel/DialogueTemplate.cs` | MonoBehaviour | Game component. |
| **`PickUpable`** | `class` | `Interactables/PickUpable.cs` | MonoBehaviour, IInteractable | An interactable item that can be picked up without freezing player movement. Implements IInteractable for seamless integration with PlayerController. |
| **`UIManager`** | `class` | `UI/UIManager.cs` | MonoBehaviour | Game component. |

---

*Last auto-generated on: 2026-09-25 14:00:38 UTC via `generate-uml.ps1`*
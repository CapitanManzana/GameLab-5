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
    class LevelSwitcher {
        -int nextScene
    }

    %% --- Subsystem: Gabriel ---
    class DialogueController {
        +string[] DialogueText
        +string PromptMessage
        +bool FreezePlayer
        -string _promptMessage
        -float _conversationDistance
        -bool _triggerOnEnter
        -bool _playOnce
        +OnInteract(PlayerController player)
        +OnExitInteract()
        +StartDialogue()
        +... (1 more members)
    }
    class DialogueTemplate {
        +DialogueTemplate Instance
        +bool IsTalking
        +int currentDialogElement
        -bool isTalking
        -TMP_Text textBox
        -GameObject textBoxParent
        -float typingSpeed
        -float autoAdvanceDelay
        -float textSize
        -Animator m_animator
        +... (5 more members)
    }

    %% --- Subsystem: Interactables ---
    class IInteractable {
        <<interface>>
        +string PromptMessage
        +OnInteract(PlayerController player)
        +OnExitInteract()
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
    class Note {
        +string PromptMessage
        +bool FreezePlayer
        +UnityEvent OnInteractionStartedEvent
        +UnityEvent OnInteractionExitEvent
        -string _promptMessage
        -string _noteText
        -TMP_Text _tmpText
        -float _transitionDuration
        -Vector3 _inspectionRotation
        +UpdateNoteText()
        +... (2 more members)
    }
    class PickUpable {
        +string PromptMessage
        +bool FreezePlayer
        -string _promptMessage
        -GameObject _paperUI
        +OnInteract(PlayerController player)
        +OnExitInteract()
    }

    %% --- Subsystem: Managers_Controllers ---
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
        +... (32 more members)
    }

    %% --- Subsystem: Puzzles ---
    class DressPiecePickup {
        -StitchesPuzzle _targetPuzzle
        -string _pieceName
        -string[] _pickupDialogue
    }
    class Puzzle {
        +PlayerController CurrentPlayer
        +UnityEvent OnPuzzleCompleted
        +bool IsSolved
        -string _promptMessage
        -string _solvedPromptMessage
        -bool _freezePlayer
        +ExitInteraction()
    }
    class PuzzlePickableObject {
        -string _promptMessage
        -AudioClip _pickupSound
        -bool _destroyOnPickup
    }
    class SeamLine {
        +bool IsSewn
        -StitchesPuzzle _stitchesPuzzle
        -UIDraggable _pieceA
        -UIDraggable _pieceB
        -UIDropSlot _slotA
        -UIDropSlot _slotB
        -Graphic _seamGraphic
        -Color _unsewnColor
        -Color _sewnColor
        -Sprite _sewnSprite
        +... (4 more members)
    }
    class StitchesPuzzle {
        +int GatheredPieces
        +int TotalPiecesNeeded
        +bool HasAllPieces
        +int TotalSeamsCount
        -int _totalPiecesNeeded
        -GameObject[] _bedVisualPieces
        -GameObject _tabletopUI
        -SeamLine[] _seams
        -float _completionExitDelay
        -string[] _completionDialogue
        +... (3 more members)
    }

    %% --- Subsystem: UI ---
    class UIDraggable {
        +RectTransform TargetSlot
        +UnityEvent OnSnapped
        +bool IsSnapped
        -RectTransform _targetSlot
        -float _snapDistance
        -bool _lockOnSnap
        -AudioClip _snapSound
        +OnBeginDrag(PointerEventData eventData)
        +OnDrag(PointerEventData eventData)
        +OnEndDrag(PointerEventData eventData)
        +... (2 more members)
    }
    class UIDropSlot {
        +UnityEventUIDraggable OnItemDropped
        +bool IsOccupied
        -bool _singleItemOnly
        +OnDrop(PointerEventData eventData)
        +ClearSlot()
    }
    class UIManager {
        -GameObject bookCanvas
    }

    %% --- Relationships ---
    DialogueController --> DialogueTemplate : references
    DialogueController ..> PlayerController : uses
    IInteractable <|.. DialogueController : implements
    IInteractable ..> PlayerController : uses
    InteractableRotator --> Note : references
    Note --> InteractableRotator : references
    Note ..> PlayerController : uses
    IInteractable <|.. Note : implements
    PickUpable ..> PlayerController : uses
    IInteractable <|.. PickUpable : implements
    PlayerController --> IInteractable : references
    DressPiecePickup --> StitchesPuzzle : references
    DressPiecePickup --> DialogueTemplate : references
    PuzzlePickableObject <|-- DressPiecePickup : inherits
    Puzzle --> PlayerController : references
    IInteractable <|.. Puzzle : implements
    IInteractable <|.. PuzzlePickableObject : implements
    SeamLine --> StitchesPuzzle : references
    SeamLine --> UIDraggable : references
    SeamLine --> UIDropSlot : references
    IPointerClickHandler <|.. SeamLine : implements
    StitchesPuzzle --> DialogueTemplate : references
    Puzzle <|-- StitchesPuzzle : inherits
    IBeginDragHandler <|.. UIDraggable : implements
    IDragHandler <|.. UIDraggable : implements
    IEndDragHandler <|.. UIDraggable : implements
    UIDropSlot --> UIDraggable : references
    IDropHandler <|.. UIDropSlot : implements
```

---

## Subsystem Breakdown

### Subsystem: Core
* **`LevelSwitcher`** (*class*): Game component.

### Subsystem: Gabriel
* **`DialogueController`** (*class*): Interactable dialogue source in the game world (NPC, narrative object, or trigger zone). Implements IInteractable for seamless integration with PlayerController crosshair and prompts.
* **`DialogueTemplate`** (*class*): Centralized dialogue system and UI controller. Handles typewriter effect, dialogue text display, and skipping using TextMeshPro. Can be accessed globally via DialogueTemplate.Instance or directly on the Player.

### Subsystem: Interactables
* **`IInteractable`** (*interface*): Interface for objects that can be examined or interacted with (e.g., doors, notes, photos, pickups). Follows narrative exploration mechanics.
* **`InteractableRotator`** (*class*): Reusable component that allows any interactable object with a Collider to be smoothly inspected and rotated with the mouse pointer. Rotates only when the mouse is over the object (or actively dragging after starting on it).
* **`Note`** (*class*): Represents an interactable world note that transitions smoothly to the player's camera for close inspection. Implements IInteractable for seamless integration with player raycasts and prompt displays.
* **`PickUpable`** (*class*): An interactable item that can be picked up without freezing player movement. Implements IInteractable for seamless integration with PlayerController.

### Subsystem: Managers_Controllers
* **`InputManager`** (*class*): Centralized input manager using Unity's new Input System. Implements the Singleton pattern for global access from any script.
* **`PlayerController`** (*class*): First-person exploration controller tailored for narrative adventure games (e.g. What Remains of Edith Finch). Emphasizes smooth, immersive movement, deliberate pacing, camera inspection, and contextual interactions.

### Subsystem: Puzzles
* **`DressPiecePickup`** (*class*): Interactable dress piece pickup that notifies <see cref="StitchesPuzzle"/> upon collection.
* **`Puzzle`** (*class*): Abstract foundational base class for all environmental and minigame puzzles, implementing <see cref="IInteractable"/>.
* **`PuzzlePickableObject`** (*class*): Abstract base class for puzzle items in the world that can be collected to progress a puzzle.
* **`SeamLine`** (*class*): Clickable seam line or stitch point that appears when adjacent pieces are placed and sews when clicked.
* **`StitchesPuzzle`** (*class*): Puzzle controller for the traditional Sámi dress repair mechanic, inheriting from <see cref="Puzzle"/>.

### Subsystem: UI
* **`UIDraggable`** (*class*): General-purpose component enabling Canvas UI elements to be dragged and snapped to targets.
* **`UIDropSlot`** (*class*): Target drop slot on a Canvas that receives and snaps <see cref="UIDraggable"/> elements.
* **`UIManager`** (*class*): Game component.


---

## Component Index

| Type | Kind | Subsystem / Path | Implements / Inherits | Description |
| :--- | :--- | :--- | :--- | :--- |
| **`LevelSwitcher`** | `class` | `LevelSwitcher.cs` | MonoBehaviour | Game component. |
| **`DialogueController`** | `class` | `Gabriel/DialogueController.cs` | MonoBehaviour, IInteractable | Interactable dialogue source in the game world (NPC, narrative object, or trigger zone). Implements IInteractable for seamless integration with PlayerController crosshair and prompts. |
| **`DialogueTemplate`** | `class` | `Gabriel/DialogueTemplate.cs` | MonoBehaviour | Centralized dialogue system and UI controller. Handles typewriter effect, dialogue text display, and skipping using TextMeshPro. Can be accessed globally via DialogueTemplate.Instance or directly on the Player. |
| **`IInteractable`** | `interface` | `Interactables/IInteractable.cs` | None | Interface for objects that can be examined or interacted with (e.g., doors, notes, photos, pickups). Follows narrative exploration mechanics. |
| **`InteractableRotator`** | `class` | `Interactables/InteractableRotator.cs` | MonoBehaviour | Reusable component that allows any interactable object with a Collider to be smoothly inspected and rotated with the mouse pointer. Rotates only when the mouse is over the object (or actively dragging after starting on it). |
| **`Note`** | `class` | `Interactables/Note.cs` | MonoBehaviour, IInteractable | Represents an interactable world note that transitions smoothly to the player's camera for close inspection. Implements IInteractable for seamless integration with player raycasts and prompt displays. |
| **`PickUpable`** | `class` | `Interactables/PickUpable.cs` | MonoBehaviour, IInteractable | An interactable item that can be picked up without freezing player movement. Implements IInteractable for seamless integration with PlayerController. |
| **`InputManager`** | `class` | `Managers_Controllers/InputManager.cs` | MonoBehaviour | Centralized input manager using Unity's new Input System. Implements the Singleton pattern for global access from any script. |
| **`PlayerController`** | `class` | `Managers_Controllers/PlayerController.cs` | MonoBehaviour | First-person exploration controller tailored for narrative adventure games (e.g. What Remains of Edith Finch). Emphasizes smooth, immersive movement, deliberate pacing, camera inspection, and contextual interactions. |
| **`DressPiecePickup`** | `class` | `Puzzles/DressPiecePickup.cs` | PuzzlePickableObject | Interactable dress piece pickup that notifies <see cref="StitchesPuzzle"/> upon collection. |
| **`Puzzle`** | `class` | `Puzzles/Puzzle.cs` | MonoBehaviour, IInteractable | Abstract foundational base class for all environmental and minigame puzzles, implementing <see cref="IInteractable"/>. |
| **`PuzzlePickableObject`** | `class` | `Puzzles/PuzzlePickableObject.cs` | MonoBehaviour, IInteractable | Abstract base class for puzzle items in the world that can be collected to progress a puzzle. |
| **`SeamLine`** | `class` | `Puzzles/SeamLine.cs` | MonoBehaviour, IPointerClickHandler | Clickable seam line or stitch point that appears when adjacent pieces are placed and sews when clicked. |
| **`StitchesPuzzle`** | `class` | `Puzzles/StitchesPuzzle.cs` | Puzzle | Puzzle controller for the traditional Sámi dress repair mechanic, inheriting from <see cref="Puzzle"/>. |
| **`UIDraggable`** | `class` | `UI/UIDraggable.cs` | MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler | General-purpose component enabling Canvas UI elements to be dragged and snapped to targets. |
| **`UIDropSlot`** | `class` | `UI/UIDropSlot.cs` | MonoBehaviour, IDropHandler | Target drop slot on a Canvas that receives and snaps <see cref="UIDraggable"/> elements. |
| **`UIManager`** | `class` | `UI/UIManager.cs` | MonoBehaviour | Game component. |

---

*Last auto-generated on: 2026-09-27 18:18:19 UTC via `generate-uml.ps1`*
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
    class SceneSwitcher {
        -string[] scenes
        -bool noDestroy
        +Load(int index)
    }

    %% --- Subsystem: Gabriel ---
    class DialogueController {
        +string[] DialogueText
        +string PromptMessage
        +bool FreezePlayer
        -string _name
        -Sprite _sprite
        -string _promptMessage
        -float _conversationDistance
        -bool _triggerOnEnter
        -bool _playOnce
        +OnInteract(PlayerController player)
        +... (3 more members)
    }
    class DialogueTemplate {
        +DialogueTemplate Instance
        +bool IsTalking
        +int currentDialogElement
        -bool isTalking
        -TMP_Text textBox
        -TMP_Text nameText
        -Image characterSprite
        -GameObject textBoxParent
        -float typingSpeed
        -float autoAdvanceDelay
        +... (11 more members)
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
        +... (11 more members)
    }
    class PlayerController {
        +bool IsGrounded
        +bool IsMoving
        +bool IsSprinting
        +bool IsCrouching
        +float CurrentSpeed
        +IInteractable CurrentInteractable
        +PlayerController Instance
        +bool IsInteracting
        -CharacterController _characterController
        -Transform _cameraHolder
        +... (33 more members)
    }

    %% --- Subsystem: Puzzles ---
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
        -string[] _pickupDialogue
        -string _thoughtSpeaker
    }

    %% --- Subsystem: Puzzles/MissingLetters ---
    class MissingLetterPiece {
        -MissingLettersPuzzle _target
        -GameObject _noteUI
    }
    class MissingLettersPuzzle {
        -int _totalPieces
        +PieceTaken()
    }

    %% --- Subsystem: Puzzles/Stitches ---
    class DressPiecePickup {
        -StitchesPuzzle _targetPuzzle
        -string _pieceName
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
        +... (4 more members)
    }

    %% --- Subsystem: TEMP ---
    class CutSceneHandler {
        -GameObject menu
    }
    class Teleporter {
        +string PromptMessage
        -int _index
        -string _promtMessage
        +OnInteract(PlayerController player)
    }

    %% --- Subsystem: Tutorial ---
    class tutorialScript {
    }

    %% --- Subsystem: UI ---
    class Fader {
        +Fader Instance
        +bool IsFading
        +float FadeDuration
        +float BlackScreenDuration
        -float _fadeDuration
        -float _blackScreenDuration
        -bool _fadeInOnStart
        -bool _dontDestroyOnLoad
        +FadeAndChangeScene(int sceneIndex)
        +FadeAndChangeScene(string sceneName)
        +... (2 more members)
    }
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
    class UIInformPopup {
        +bool IsOpen
        -CanvasGroup _canvasGroup
        -RectTransform _panelRect
        -Image _backdrop
        -TMP_Text _titleText
        -TMP_Text _messageText
        -Button _closeButton
        -TMP_Text _buttonText
        -float _fadeInDuration
        -float _fadeOutDuration
        +... (5 more members)
    }
    class UIManager {
        +UIManager Instance
        +bool IsBookOpen
        +Fader Fader
        +UIInformPopup InformPopup
        -GameObject bookCanvas
        -Fader _fader
        -UIInformPopup _informPopup
        +ToggleBook()
        +OpenBook()
        +CloseBook()
        +... (7 more members)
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
    Puzzle --> PlayerController : references
    IInteractable <|.. Puzzle : implements
    PuzzlePickableObject --> DialogueTemplate : references
    IInteractable <|.. PuzzlePickableObject : implements
    MissingLetterPiece --> MissingLettersPuzzle : references
    PuzzlePickableObject <|-- MissingLetterPiece : inherits
    DressPiecePickup --> StitchesPuzzle : references
    PuzzlePickableObject <|-- DressPiecePickup : inherits
    SeamLine --> StitchesPuzzle : references
    SeamLine --> UIDraggable : references
    SeamLine --> UIDropSlot : references
    IPointerClickHandler <|.. SeamLine : implements
    StitchesPuzzle --> DialogueTemplate : references
    Puzzle <|-- StitchesPuzzle : inherits
    Teleporter ..> PlayerController : uses
    IInteractable <|.. Teleporter : implements
    IBeginDragHandler <|.. UIDraggable : implements
    IDragHandler <|.. UIDraggable : implements
    IEndDragHandler <|.. UIDraggable : implements
    UIDropSlot --> UIDraggable : references
    IDropHandler <|.. UIDropSlot : implements
    UIManager --> Fader : references
    UIManager --> UIInformPopup : references
    UIManager ..> Fader : uses
    UIManager ..> UIInformPopup : uses
```

---

## Subsystem Breakdown

### Subsystem: Core
* **`LevelSwitcher`** (*class*): Game component.
* **`SceneSwitcher`** (*class*): Game component.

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
* **`Puzzle`** (*class*): Abstract foundational base class for all environmental and minigame puzzles, implementing <see cref="IInteractable"/>.
* **`PuzzlePickableObject`** (*class*): Abstract base class for puzzle items in the world that can be collected to progress a puzzle.

### Subsystem: Puzzles/MissingLetters
* **`MissingLetterPiece`** (*class*): It is part of the <see cref="MissingLettersPuzzle"/>, representing a collectible letter piece that the player can pick up.
* **`MissingLettersPuzzle`** (*class*): It represents the main puzzle logic for the "Missing Letters" puzzle, where players must find and collect missing letters to complete a word or phrase. This class manages the state of the puzzle, tracks collected letters, and handles interactions with the player. This is not a normal puzzle because you dont need to interact with a surface, it is more like a collection puzzle where you need to find the missing letters and stick them in the book.

### Subsystem: Puzzles/Stitches
* **`DressPiecePickup`** (*class*): Interactable dress piece pickup that notifies <see cref="StitchesPuzzle"/> upon collection.
* **`SeamLine`** (*class*): Clickable seam line or stitch point that appears when adjacent pieces are placed and sews when clicked.
* **`StitchesPuzzle`** (*class*): Puzzle controller for the traditional Sámi dress repair mechanic, inheriting from <see cref="Puzzle"/>.

### Subsystem: TEMP
* **`CutSceneHandler`** (*class*): Game component.
* **`Teleporter`** (*class*): Temporary placeholder for changing scenes on interact.

### Subsystem: Tutorial
* **`tutorialScript`** (*class*): Game component.

### Subsystem: UI
* **`Fader`** (*class*): Handles fading in and out of the screen using a UI Image component. Can fade to black, wait for a specified duration, and then either change scenes or fade back in. Supports persistence across scene loads so transitions are smooth without flickering.
* **`UIDraggable`** (*class*): General-purpose component enabling Canvas UI elements to be dragged and snapped to targets.
* **`UIDropSlot`** (*class*): Target drop slot on a Canvas that receives and snaps <see cref="UIDraggable"/> elements.
* **`UIInformPopup`** (*class*): Informative popup modal with title, message text, and a confirmation button. Includes visual feedback powered by DOTween (scale, fade, punch feedback). All UI references are assigned by the user in the Inspector.
* **`UIManager`** (*class*): Game component.


---

## Component Index

| Type | Kind | Subsystem / Path | Implements / Inherits | Description |
| :--- | :--- | :--- | :--- | :--- |
| **`LevelSwitcher`** | `class` | `LevelSwitcher.cs` | MonoBehaviour | Game component. |
| **`SceneSwitcher`** | `class` | `SceneSwitcher.cs` | MonoBehaviour | Game component. |
| **`DialogueController`** | `class` | `Gabriel/DialogueController.cs` | MonoBehaviour, IInteractable | Interactable dialogue source in the game world (NPC, narrative object, or trigger zone). Implements IInteractable for seamless integration with PlayerController crosshair and prompts. |
| **`DialogueTemplate`** | `class` | `Gabriel/DialogueTemplate.cs` | MonoBehaviour | Centralized dialogue system and UI controller. Handles typewriter effect, dialogue text display, and skipping using TextMeshPro. Can be accessed globally via DialogueTemplate.Instance or directly on the Player. |
| **`IInteractable`** | `interface` | `Interactables/IInteractable.cs` | None | Interface for objects that can be examined or interacted with (e.g., doors, notes, photos, pickups). Follows narrative exploration mechanics. |
| **`InteractableRotator`** | `class` | `Interactables/InteractableRotator.cs` | MonoBehaviour | Reusable component that allows any interactable object with a Collider to be smoothly inspected and rotated with the mouse pointer. Rotates only when the mouse is over the object (or actively dragging after starting on it). |
| **`Note`** | `class` | `Interactables/Note.cs` | MonoBehaviour, IInteractable | Represents an interactable world note that transitions smoothly to the player's camera for close inspection. Implements IInteractable for seamless integration with player raycasts and prompt displays. |
| **`PickUpable`** | `class` | `Interactables/PickUpable.cs` | MonoBehaviour, IInteractable | An interactable item that can be picked up without freezing player movement. Implements IInteractable for seamless integration with PlayerController. |
| **`InputManager`** | `class` | `Managers_Controllers/InputManager.cs` | MonoBehaviour | Centralized input manager using Unity's new Input System. Implements the Singleton pattern for global access from any script. |
| **`PlayerController`** | `class` | `Managers_Controllers/PlayerController.cs` | MonoBehaviour | First-person exploration controller tailored for narrative adventure games (e.g. What Remains of Edith Finch). Emphasizes smooth, immersive movement, deliberate pacing, camera inspection, and contextual interactions. |
| **`Puzzle`** | `class` | `Puzzles/Puzzle.cs` | MonoBehaviour, IInteractable | Abstract foundational base class for all environmental and minigame puzzles, implementing <see cref="IInteractable"/>. |
| **`PuzzlePickableObject`** | `class` | `Puzzles/PuzzlePickableObject.cs` | MonoBehaviour, IInteractable | Abstract base class for puzzle items in the world that can be collected to progress a puzzle. |
| **`MissingLetterPiece`** | `class` | `Puzzles/MissingLetters/MissingLetterPiece.cs` | PuzzlePickableObject | It is part of the <see cref="MissingLettersPuzzle"/>, representing a collectible letter piece that the player can pick up. |
| **`MissingLettersPuzzle`** | `class` | `Puzzles/MissingLetters/MissingLettersPuzzle.cs` | MonoBehaviour | It represents the main puzzle logic for the "Missing Letters" puzzle, where players must find and collect missing letters to complete a word or phrase. This class manages the state of the puzzle, tracks collected letters, and handles interactions with the player. This is not a normal puzzle because you dont need to interact with a surface, it is more like a collection puzzle where you need to find the missing letters and stick them in the book. |
| **`DressPiecePickup`** | `class` | `Puzzles/Stitches/DressPiecePickup.cs` | PuzzlePickableObject | Interactable dress piece pickup that notifies <see cref="StitchesPuzzle"/> upon collection. |
| **`SeamLine`** | `class` | `Puzzles/Stitches/SeamLine.cs` | MonoBehaviour, IPointerClickHandler | Clickable seam line or stitch point that appears when adjacent pieces are placed and sews when clicked. |
| **`StitchesPuzzle`** | `class` | `Puzzles/Stitches/StitchesPuzzle.cs` | Puzzle | Puzzle controller for the traditional Sámi dress repair mechanic, inheriting from <see cref="Puzzle"/>. |
| **`CutSceneHandler`** | `class` | `TEMP/CutSceneHandler.cs` | MonoBehaviour | Game component. |
| **`Teleporter`** | `class` | `TEMP/Teleporter.cs` | MonoBehaviour, IInteractable | Temporary placeholder for changing scenes on interact. |
| **`tutorialScript`** | `class` | `Tutorial/tutorialScript.cs` | MonoBehaviour | Game component. |
| **`Fader`** | `class` | `UI/Fader.cs` | MonoBehaviour | Handles fading in and out of the screen using a UI Image component. Can fade to black, wait for a specified duration, and then either change scenes or fade back in. Supports persistence across scene loads so transitions are smooth without flickering. |
| **`UIDraggable`** | `class` | `UI/UIDraggable.cs` | MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler | General-purpose component enabling Canvas UI elements to be dragged and snapped to targets. |
| **`UIDropSlot`** | `class` | `UI/UIDropSlot.cs` | MonoBehaviour, IDropHandler | Target drop slot on a Canvas that receives and snaps <see cref="UIDraggable"/> elements. |
| **`UIInformPopup`** | `class` | `UI/UIInformPopup.cs` | MonoBehaviour | Informative popup modal with title, message text, and a confirmation button. Includes visual feedback powered by DOTween (scale, fade, punch feedback). All UI references are assigned by the user in the Inspector. |
| **`UIManager`** | `class` | `UI/UIManager.cs` | MonoBehaviour | Game component. |

---

*Last auto-generated on: 2026-10-02 13:53:35 UTC via `generate-uml.ps1`*
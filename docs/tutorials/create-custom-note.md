# Tutorial: How to Create a Custom Interactive Note

This guide explains how to create an interactive note using the `Note` script and the `InteractableRotator` script.

---

## What Does the Note System Do?

When the player approaches a note in the game:
1. An interaction prompt appears on the screen (for example, *"Examine Note"*).
2. When pressing the interaction key (**E** or left-click):
   * The note smoothly moves in front of the player's camera.
   * Player movement and look controls are temporarily locked.
   * The mouse cursor is released so the player can **inspect and rotate the note in 3D** by holding and dragging the mouse.
3. When pressing **Escape** or the exit interaction key, the note smoothly returns to its original position and orientation, and normal player controls are restored.

---

## Prerequisites

Before getting started, make sure you have:
* The Unity scene open.
* The player character GameObject with `PlayerController` present in the scene. (Assets/Prefabs/Player)
* The `InputManager` prefab. (Assets/Prefabs/Managers)
* A canvas with the `InteractionUI` prefab. (Assets/Prefabs/UI)

> [!WARNING]
> Remember to reference the variables of the player's `PlayerController` prefab. Especially the UI, knob, and prompt text.

---

## Step-by-Step Setup

### 1. Create the GameObject
Add the note prefab to the scene. Go to *Assets/Prefabs/Interactables/Note* and drag the prefab into the scene.

> [!TIP]
> Make sure the prefab is on the `Interactable` layer.

---

### 2. Configure the Note
Once the note is added, we can configure it.

![Note Script](note_script.png)

| Parameter | Type | Description | Recommended Example |
| :--- | :--- | :--- | :--- |
| **Prompt Message** | Text | The label shown on the player UI when aiming at the note. | `"Examine Note"` or `"Read Letter"` |
| **Note Text** | Multiline Text | The narrative text written on the note. Supports multiple lines. | `"May 12:\nThe experiment has commenced..."` |
| **Tmp Text** | Component | Reference to a child `TextMeshPro` component if you want the text rendered directly on the 3D paper mesh. | Drag the child text object here |
| **Transition Duration** | Number (seconds) | Duration of the smooth tween animation while moving between the world and the camera. | `0.8` (smooth and responsive) |

> [!WARNING]
> If `Tmp Text` is not assigned, the text will not be visible.

---

### 3. Add Rotation
If you want the object to rotate, add the `InteractableRotator` script. If you do not want the object to rotate, remove the script from the object.

![InteractableRotator Script](rotator_script.png)

| Parameter | Type | Description | Recommended Example |
| :--- | :--- | :--- | :--- |
| **Sensitivity** | Float | The speed at which the object rotates. | `0.22` |
| **Smoothing Speed** | Float | Interpolation smoothing factor. | `14` |
| **Require Click To Drag** | Bool | Whether the player must click to rotate it. | `True` |
| **Keep Drag Outside Bounds** | Bool | Whether the rotation is kept when the mouse leaves the object. | `True` |
| **Hover Layers** | Layers | The layers affected by the rotation. | `Everything` |

---

### 4. Connecting Audio and Event Effects (Optional)

In the lower section of the `Note` component, you have two Unity events (`UnityEvent`) to trigger audiovisual feedback without coding:

* **OnInteractionStartedEvent**: Fires at the exact moment the player starts examining the note.
  * *Common use:* Drag an `AudioSource` from the scene and invoke `AudioSource.PlayOneShot` with a paper rustle sound effect.
* **OnInteractionExitEvent**: Fires when the player cancels examination and puts the note away.
  * *Common use:* Play a paper-stowing sound or trigger a quest or narrative milestone.

---

## Troubleshooting and FAQ

> [!TIP]
> **The note does not react when I look at it.**
> Ensure the note object has a `Collider` and that the GameObject's `Layer` is included in the interaction layer mask on the `PlayerController`.

> [!TIP]
> **The note is backwards or facing the wrong direction when examined.**
> The script aligns the object relative to the camera. If your 3D model's pivot has inverted forward/up axes, rotate the child visual model 180 degrees inside an empty parent container.

# Documentation GameLab 5

Welcome to the official documentation portal for **GameLab 5**.

This site serves as a bridge between the **engineering** team and the **game design, art, and narrative** team, making it easy to understand, configure, and extend in-game mechanics without writing code.

---

## Where to Begin

<div class="row g-3 my-3">
  <div class="col-md-6">
    <div class="card h-100 p-3 shadow-sm border-0">
      <h3 class="h5 text-primary">Tutorials</h3>
      <p class="text-secondary small">Learn how to configure interactive game elements step-by-step directly inside the Unity Inspector.</p>
      <ul class="mb-3">
        <li><a href="tutorials/create-custom-note.md">How to Create an Examinable 3D Note</a></li>
        <li>Setting up Colliders and Narrative Text Content</li>
        <li>Fine-tuning Animation Times and Inspector Properties</li>
      </ul>
      <a href="tutorials/index.md" class="btn btn-sm btn-primary mt-auto">Go to Tutorials and Guides &rarr;</a>
    </div>
  </div>
  <div class="col-md-6">
    <div class="card h-100 p-3 shadow-sm border-0">
      <h3 class="h5 text-info">Scripts Structure</h3>
      <p class="text-secondary small">Technical reference covering classes, public methods, properties, and Unity events generated directly from XML doc comments.</p>
      <ul class="mb-3">
        <li><xref href="GameLab5.Note">Note</xref>: Examination and interaction lifecycle</li>
        <li><xref href="GameLab5.InteractableRotator">InteractableRotator</xref>: Smooth 3D mouse drag rotation</li>
        <li><xref href="GameLab5.PlayerController">PlayerController</xref> and <xref href="GameLab5.InputManager">InputManager</xref></li>
      </ul>
      <a href="api/index.md" class="btn btn-sm btn-outline-info mt-auto">Browse API Reference &rarr;</a>
    </div>
  </div>
</div>

---

## Documenting New Code

When writing or updating C# scripts, use standard triple-slash (`///`) XML documentation comments. DocFX extracts and formats these comments automatically:

```csharp
/// <summary>
/// Interaction prompt displayed when the player looks at this interactable object.
/// </summary>
[SerializeField] private string _promptMessage = "Examine Note";

/// <summary>
/// Synchronizes the serialized note text to the TextMeshPro component.
/// </summary>
public void UpdateNoteText()
{
    // ...
}
```
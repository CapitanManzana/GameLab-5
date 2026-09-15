# Tutorials and Guides

Welcome to the practical guides section for **GameLab 5**.

These tutorials are created specifically for knowing how to use the scripts. The goal is to explain how to set up and configure gameplay mechanics in Unity scenes using without needing to write any C# code.

---

### Available Guides

1. **[How to Create a Custom Interactive Note](create-custom-note.md)**
   * Turn any 3D model or prefab into an examinable letter or document.
   * Customize narrative text, examination camera transition, and mouse rotation.
   * Hook up events for audio effects and mission objectives.

---

### How to Add a New Tutorial

Adding a new tutorial is as simple as creating a Markdown file in `docs/tutorials/`:

1. Create a new `.md` file (for example, `docs/tutorials/door-lock-system.md`).
2. Add the entry to the menu in `docs/tutorials/toc.yml`.
3. Commit and push to `main`. GitHub Actions will automatically update the site.

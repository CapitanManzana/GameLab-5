# Documentation System - GameLab 5

This directory contains the configuration and content for the project technical documentation and manuals, powered by **DocFX** and deployed to **GitHub Pages**.

---

## Local Preview

To preview the documentation locally with hot reloading (auto-updates when files are saved):

1. Open a terminal in this directory or double-click `preview.bat`.
2. Or run:
   ```bash
   dotnet tool run docfx docfx.json --serve
   ```
3. Open your browser at [http://localhost:8080](http://localhost:8080).

---

## Directory Structure

* `docfx.json`: Main DocFX configuration (source script paths, templates, build options).
* `toc.yml`: Top navbar navigation.
* `index.md`: Site homepage.
* `tutorials/`: Markdown guides and tutorials (`.md`).
  * `create-custom-note.md`: Step-by-step guide for creating examinable notes.
  * `toc.yml`: Tutorials sidebar navigation.
* `api/`: Landing page and auto-generated C# API reference.
* `template/`: Custom CSS and JavaScript for the modern **Dark Theme**.
* `_site/`: Output directory containing the compiled static HTML site (ignored in Git).

---

## Automatic Publishing on GitHub Pages

Whenever changes in `docs/` or `GameLab5/Assets/Scripts/` are pushed to the `main` branch:

1. The GitHub Actions workflow (`.github/workflows/deploy-docs.yml`) triggers.
2. Builds the static site in seconds without requiring Unity on the runner.
3. Automatically deploys the site to GitHub Pages.

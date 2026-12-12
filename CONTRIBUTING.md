# Contributing & Collaboration Guide

## 1. Issue & Categorization Policy (English)

All GitHub Issues and labels must be written in **English** for consistent organization across contributors:

- **Type labels**: `bug`, `enhancement`, `documentation`, `refactor`
- **Area labels**: `area:world`, `area:vehicles`, `area:ui`, `area:art`

### Bug & Fix Tracking
1. **One Issue per Problem**: Each distinct defect or feature gets its own GitHub Issue with:
   - Clear description of the observed symptom or goal.
   - Verified root cause (file paths, symbols, or scene elements involved).
   - Acceptance criteria to consider it resolved.
2. **Resolution Policy**:
   - Do **not** close an issue automatically upon committing a fix.
   - An issue is marked as **resolved / closed** only after the user/maintainer explicitly confirms the fix works in the build.

## 2. Branching & Commits

- Keep `main` (or the active integration branch) clean and buildable.
- Create focused branches per task or issue: `fix/<short-name>` or `feat/<short-name>`.
- Use **Conventional Commits** (`feat:`, `fix:`, `docs:`, `refactor:`, `test:`) and reference the issue number when applicable (e.g., `fix(ui): ... (#5)`).

## 3. Unity & Scene Rules

- **Never hand-edit `.unity` or `.prefab` YAML** when the object is procedurally generated; update the corresponding builder/editor script (`FicctSceneGenerator` and builders) and regenerate the scene.
- Keep third-party assets organized under `Assets/Art/External/`.
- Run `FicctArchitecturalSeamTests.RunAllSeamTests()` in Unity before committing or opening a PR.

## 4. Pull Request Checklist

- Link the related issue(s) (`Refs #N` — do not auto-close until verified in build).
- Summarize what changed and how to test it.
- Include screenshots for visual or UI changes.

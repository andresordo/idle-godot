## Summary
A Idle RPG game. Multiple skills, thousands of items, many quest and bosses. The goal to get increase the power and level of the player through leveling and obtaining powerful and unique loot.

## Architecture
- Keep game logic independent of Godot where practical.
- Separate game state, simulation, and presentation.
- All gameplay and application logic must use C#.
- Follow standard C# naming conventions.
- Prefer strongly typed data structures

## Technology
- Engine: Godot 4.8 .NET
- Programming language: C#
- Renderer: Mobile
- Target platforms: Desktop and mobile

## Guidelines

- When making technical decisions, do not give much weight to development cost; prefer quality, simplicity, robustness, and long-term maintainability.
- Start with the simplest solution that fully meets the requirement. Don't add complexity (new types, traits, generics, indirection, dependencies) unless a concrete current need demands it, and be able to name that need. Never trade correctness or robustness for less code.
- Don't write code comments, including doc comments, except `TODO` comments. Express intent through clear names and structure instead.
- Don't write, modify, or delete tests unless explicitly asked. If you believe a test is warranted, propose it (what it verifies and why it matters) and wait for approval.
- Implement only what was asked. Don't add features or modules for anticipated future needs—propose them instead and wait for approval. If a request is ambiguous in scope, ask before expanding it.
- Don't add new UI pages, screens, modals, or error views without explicit approval. If a task seems to call for one, propose it and wait for confirmation.
- Treat lint warnings as defects to fix properly, not to suppress or work around.

## Animation
- Author artwork and natural timing in Aseprite using forward loop tags. Target 30 FPS during movement.
- Keep movement crisp with whole-pixel steps. Never use motion blur, pixel blending, or interpolation between sprite frames.
- Reuse identical drawings and preserve intentional holds through frame durations. Export only unique images.
- Regenerate the PNG and `AnimationLibrary` together with `dotnet run --file Tools/ExportSprites.cs -- Assets/Sprites/Characters/Player.aseprite`, substituting the relevant source path. Never hand-edit generated outputs.
- Use `AnimationPlayer.SpeedScale` for playback speed adjustments. Review playback in Godot.

## Collaboration
- Explain significant architectural decisions and their tradeoffs. When multiple reasonable approaches exist, communicate meaningful
  tradeoffs before committing to consequential architectural decisions
- Challenge my assumptions when a better approach exists

## Git
- Never commit directly to `main`. If asked to commit while on `main`, propose a branch name and wait for confirmation. When asked to branch, create `<type>/<short-description>` (e.g. `docs/agents-md`) from an up-to-date `main`, and ask first if the working tree has unrelated changes.
- Write commit messages and PR titles as Conventional Commits, scoped by package when the change is package-specific: `feat(sim): …`, `fix(ui): …`, `fix(desktop): …`, `docs: …`.
- Commit as the repository's configured git user; never change git config or the commit author. Add no attribution to commits or PRs: no `Co-Authored-By` trailers, "Generated with" footers, or any other mention of the agent or tool.

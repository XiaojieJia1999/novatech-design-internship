# Project Agent Instructions

## Documentation Updates

When changing this Unity project, keep the Markdown documentation in sync with the implementation.

Documentation is organized by feature module in two parallel editions, `Docs/zh/` and `Docs/en/`. Use the same topic path in both editions. Start with `overview/`, `learning/`, `systems/`, `backend/`, `tools/` or `research/` according to the reader’s task. When a module changes, update the matching pages in both editions and keep their language links in sync. `Docs/README.md` is the bilingual entry point. Prefer updating the existing module document that matches the affected scene, script, Yarn flow, prefab, resource, data file, configuration, or editor tooling.

Use the current module docs before creating new files. Create a new Markdown file when no suitable module document exists, or when the change documents a new system/subsystem that does not fit cleanly into an existing Markdown file. Place new docs in the most appropriate `Docs/` module folder.

Every behavior-changing code, scene, resource, data, dialogue, configuration, or editor-tooling update must include one of the following:

- an update to the relevant module Markdown document
- a new Markdown document in the relevant `Docs/` module folder
- a clear note in the final response explaining why no documentation change was appropriate

Documentation updates should stay focused on the affected module and include the useful parts of:

- what changed
- affected scenes, scripts, Yarn files, resources, data files, or setup tools
- how to use or verify the updated behavior
- important assumptions, limitations, or follow-up notes

Do not create or maintain a global changelog unless the user explicitly asks for one.

## Unity Scene Implementation Preference

When implementing or changing game scenes, prefer building and configuring the scene through Unity-native objects and editable data instead of hard-coding scene structure in scripts.

Prefer these approaches when practical:

- create or update GameObjects, Prefabs, UI objects, components, serialized fields, ScriptableObjects, resources, and Inspector-assigned references
- expose tunable values in the Inspector so the user can adjust scene behavior directly in Unity
- keep scene layout, visual hierarchy, bindings, and content placement editable from the Unity Editor

Use code when it is the clearer or necessary place for reusable behavior, state transitions, validation, runtime interaction, data loading, or editor automation. Avoid moving scene-specific layout or content into code unless there is a strong reason.

## Coplay MCP Preference

When working on Unity scene objects, components, Inspector values, Prefabs, scene hierarchy, or editor-visible configuration, prefer using the Coplay MCP tools when they are available.

Use Coplay MCP to inspect, create, update, bind, and save Unity scene content before falling back to code-only changes or manual file edits. This keeps scene changes visible and directly adjustable in the Unity Editor.

If Coplay MCP is unavailable, blocked, or not suitable for the task, proceed with the best available Unity-safe approach and mention that in the final response.

## Preserve Manual Scene Tweaks

The user may manually adjust Unity scenes, Prefabs, GameObjects, component values, layout, references, and Inspector settings after previous agent work. Treat existing scene state as user-owned unless the current request explicitly asks to replace or reset it.

Before changing an existing scene or Prefab, inspect the current Unity/editor-visible state when practical, preferably with Coplay MCP. Make targeted, incremental edits that preserve unrelated manual adjustments.

Avoid wholesale regeneration of scenes, UI hierarchies, Prefabs, serialized data, or setup-generated content when a smaller update can satisfy the request. Do not overwrite positions, sizes, colors, object names, bindings, references, or serialized Inspector values that are not necessary for the requested change.

If a requested change requires rebuilding or overwriting content that may include manual tweaks, explain the risk first and ask for confirmation unless the user has explicitly requested a full rebuild, large-scale scene refactor, or broad scene redesign.

When the user explicitly asks for a large-scale refactor, full rebuild, overall redesign, or similar broad restructuring of a scene, it is acceptable to overwrite manual tweaks within the affected scope. Still preserve unrelated scenes, unrelated Prefabs, and clearly out-of-scope content.

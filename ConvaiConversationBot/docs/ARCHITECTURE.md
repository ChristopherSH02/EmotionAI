# Architecture guide — EmotionAI / ConvaiConversationBot

Rules for how first-party code in this project is structured. Adapted from the architecture guide used in the RogueLikeExperiment project, which is based on Unity's own guidance (links at the bottom). Roguelike-specific parts (combat, tower, hazards, state machines for enemies) were dropped. Prefer the simplest thing that follows these rules; do not add patterns "for later".

Convai SDK code in `Assets/Convai/` is third party: do not edit it, and wrap it instead of spreading it around the project.

## 1. Folder and assembly layout

```
Assets/_Project/
  Scripts/
    Core/          EmotionAI.Core.asmdef          event channels, shared interfaces, plain C# data types, timers
    Conversation/  EmotionAI.Conversation.asmdef  Convai integration, emotion handling, character behaviour (references Core + Convai)
    UI/            EmotionAI.UI.asmdef            HUD, subtitles, menus, settings (references Core only)
    Editor/        EmotionAI.Editor.asmdef        editor-only tools
  Tests/
    EditMode/      EmotionAI.Tests.EditMode.asmdef  Edit Mode tests for pure logic (references Core)
  Data/            ScriptableObject assets (character, emotion and UI settings)
  Prefabs/  Scenes/  Art/  Audio/
```

- Dependencies point one way: Conversation -> Core, UI -> Core. UI and Conversation never reference each other; they talk through event channels.
- Only the `Conversation` assembly references the Convai assemblies. Everything else sees Convai output only as Core events and plain data types (for example "character said X", "player said Y", "emotion changed to Z").
- Before creating the asmdefs, check the real Convai assembly names (see `Assets/Convai` and the package in `Packages/`) and reference them by name in `EmotionAI.Conversation.asmdef`.
- Start with these assemblies. Split further only when compile time or tangling becomes a real problem.
- Namespaces match folders: `EmotionAI.Core`, `EmotionAI.Conversation`, etc. Avoid folder or namespace names that equal Unity type names.
- Existing scenes in `Assets/Scenes/` stay where they are. New scenes may go in `Assets/_Project/Scenes/`.

## 2. Data lives in ScriptableObjects

- Every tunable value (animation blend speeds, emotion thresholds, subtitle timing, UI defaults) lives in a ScriptableObject under `Data/`, never as a literal in code.
- SOs are read-only at runtime. Runtime state lives on the MonoBehaviour or in plain C# classes.
- Exception: player-preference settings (for example `UISettingsSO`). A settings screen changes them at runtime through setters that raise a `Changed` event, and UI reacts live.
- One SO type per concept, `SO` suffix: for example `EmotionMapSO`, `CharacterProfileSO`, `UISettingsSO`.
- Secrets (Convai API key, tokens) are never put in code or in new assets. The existing `Assets/Resources/ConvaiSettings.asset` is managed through the Convai SDK's own settings UI.

## 3. Communication between systems

- Inside one prefab: direct references set in the Inspector.
- Between systems (player spoke, character replied, emotion changed, connection state changed): ScriptableObject event channels in Core. UI and audio listen to channels and never hold references to conversation objects.
- UI that belongs to one object inside a prefab may reference that object directly, but only through a Core interface, so the UI assembly still depends on Core only.
- No `FindObjectOfType`, no static singletons for gameplay objects. One small bootstrap object for shared state is acceptable.

## 4. Conversation and emotion flow

- One component in `Conversation` (the Convai adapter) owns the Convai SDK objects and translates SDK callbacks into Core event channels. Nothing else subscribes to Convai callbacks.
- Mapping from conversation output to emotion/animation is data-driven (an SO mapping), not a long `switch` in code.
- Character reactions (animation, facial expression, audio cues) are triggered by events and live in their own small components.
- Network and SDK failures (no connection, timeout, no microphone) must be handled and surfaced as events/log warnings; they never crash or freeze the scene.

## 5. Input

- New Input System only (`Assets/InputSystem_Actions.inputactions`). One `InputReader` component turns actions into C# events and values; nothing else touches the Input System directly.
- Microphone and push-to-talk handling goes through the Convai adapter and `InputReader`, not scattered across scripts.

## 6. UI and screen resolutions

- uGUI (the project has `com.unity.ugui`) with TextMeshPro. One Canvas per screen, Canvas Scaler "Scale With Screen Size" (1920x1080 reference, match 0.5), elements anchored to the edge or corner they belong to, no fixed aspect ratio.
- Anything the player may want to change (UI scale, subtitles on/off) goes in a settings asset, not hard-coded.
- Before writing UI code, check which UI framework a feature should use (the `unity:ui` skill helps with that decision).

## 7. Performance and style defaults

- Pool anything spawned repeatedly with `UnityEngine.Pool.ObjectPool`.
- No allocations in per-frame code; cache component lookups in `Awake`.
- Naming: PascalCase types and methods, `_camelCase` private fields, `SO` suffix on ScriptableObject types, one type per file.
- `[SerializeField] private` over public fields.

## 8. Testing and workflow

- Pure logic (emotion mapping, text/response parsing, state handling) stays free of MonoBehaviour so it can have Edit Mode tests (Test Framework is installed).
- After each change: let Unity recompile, check the Console, enter Play Mode and try it. Commit when a step works.

## 9. Save data and settings (only when needed)

- Plain serialisable C# classes in Core (no MonoBehaviours, no Unity object references), written with `JsonUtility` to `Application.persistentDataPath`.
- Every file has a `version` field. A corrupt or missing file falls back to defaults and logs a warning; it never crashes the game.

## Sources
- Unity: Architect game code with ScriptableObjects — https://unity.com/how-to/architect-game-code-scriptable-objects
- Unity: ScriptableObjects as event channels — https://unity.com/how-to/scriptableobjects-event-channels-game-code
- Unity: Separate game data and logic with ScriptableObjects — https://unity.com/how-to/separate-game-data-logic-scriptable-objects
- Unity e-book: Create modular game architecture with ScriptableObjects (Unity 6 edition) — https://unity.com/resources/create-modular-game-architecture-with-scriptable-objects-ebook
- Unity e-book: C# style guide (Unity 6 edition) — https://unity.com/en/resources/c-sharp-style-guide-unity-6
- Unity Manual: Introduction to assemblies — https://docs.unity3d.com/Manual/assembly-definitions-intro.html

# EmotionAI — ConvaiConversationBot

Unity 6 (6000.3.25f1) project, URP, New Input System. A conversational character bot built on the Convai SDK (`com.convai.convai-sdk-for-unity` 4.6.1). Team project (university AMMI project, several contributors), so keep changes small, readable and easy to review.

## Read first
- @docs/HANDOFF.md: goal, architecture, environment and current blocker of the Dolfus Damp dinner sim. Read it fully before changing anything.
- @docs/PLAN.md: milestone plan. Work one milestone at a time and tick the boxes.
- Architecture rules: @docs/ARCHITECTURE.md — follow them for all new code. Prefer the simplest thing that follows the rules; do not add patterns "for later".

## Project layout
- `Assets/Convai/`, `Assets/TextMesh Pro/`, `Assets/TutorialInfo/`: third-party / template code. Do not edit.
- `Assets/Scenes/Convai.unity`: main conversation scene. `SampleScene.unity` is the URP template scene.
- `Assets/Resources/ConvaiSettings.asset`: Convai settings including the API key. **Never read, print, copy or commit its contents.** Ask the user before touching it.
- `Assets/InputSystem_Actions.inputactions`: the only input actions asset.
- New first-party code goes under `Assets/_Project/` (see architecture doc).

## Unity workflow (important)
- You cannot see the Unity Editor. Unity compiles when the Editor window regains focus; I cannot verify compile errors or Play Mode behaviour myself unless an editor bridge/CLI is available.
- After finishing a change, tell the user exactly what to check in Unity (compile errors in Console, which scene to open, what to do in Play Mode, what should happen).
- **Never create or edit `.meta` files, and never hand-edit `.unity`, `.prefab`, or `.asset` YAML** unless the user asks. Unity generates `.meta` files itself. For scene/prefab/asset work, write an Editor script or give the user step-by-step Inspector instructions instead.
- New `.cs` files: create the file, then ask the user to focus Unity so it imports and generates the `.meta`. Commit the `.meta` together with its file.
- Do not touch `Library/`, `Temp/`, `Logs/`, `UserSettings/`.
- Do not edit `Packages/manifest.json` or `ProjectSettings/` directly; tell the user which package/setting to change in the Editor, or ask first.

## Code conventions (summary — details in the architecture doc)
- PascalCase types and methods, `_camelCase` private fields, `[SerializeField] private` over public fields, one type per file, `SO` suffix on ScriptableObject types.
- Tunable values in ScriptableObjects, not literals. No `FindObjectOfType`, no static singletons.
- Systems talk through ScriptableObject event channels; UI never references gameplay/conversation code directly.
- Only Convai-integration code references Convai types.
- No allocations in per-frame code; cache components in `Awake`.
- Pure logic stays free of MonoBehaviour and gets Edit Mode tests.

## Git
- Team repo: small focused commits, one concern each. Never commit secrets (API keys, tokens).
- Do not commit or push unless asked.

## Language
- Code, comments and docs in English. The user may write to me in English or Danish.

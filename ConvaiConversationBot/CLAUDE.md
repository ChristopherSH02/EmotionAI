# EmotionAI — ConvaiConversationBot

Unity 6 (6000.3.25f1) project, URP, New Input System. A conversational character bot built on the Convai SDK (`com.convai.convai-sdk-for-unity`: 4.6.1 on `main`, 5.0.0 from branch `convai-sdk-5` on; see `docs/PLAN.md`, "Where we stopped"). Team project (university AMMI project, several contributors), so keep changes small, readable and easy to review.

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
- Claude is connected to the running Editor through the Unity Pipeline package (`com.unity.pipeline`) and the `unity` CLI (`unity status`, `unity command ...`, `unity command script eval`). Use it to compile, read the Console, enter/exit Play Mode and inspect the scene. If `unity status` shows no ready Editor, ask the user to focus or open Unity.
- **Scene and prefab changes are allowed through the Editor** (`unity command` or `script eval` using `SerializedObject`/`Undo`/`EditorSceneManager`), then save the scene. Before a change, check git is clean for that scene; after it, list exactly what changed (object, component, field, old -> new) so the user can review the diff.
- Play Mode connects to Convai. Never speak or send text to a character from Play Mode without asking first (Free plan, 100 interactions/month).
- After finishing a change, check the Console for errors yourself, and tell the user anything that still needs a human (microphone, webcam, listening to audio).
- **Never create or edit `.meta` files, and never hand-edit `.unity`, `.prefab`, or `.asset` YAML** unless the user asks. Unity generates `.meta` files itself. Make scene/prefab/asset changes through the Editor as above, never by editing the files as text.
- New `.cs` files: create the file, then refresh through the Editor (`AssetDatabase.Refresh()`) so Unity imports it and generates the `.meta`. Commit the `.meta` together with its file.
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
- Commit without asking when a step works: small focused commits on the current feature branch (never directly on `main`), each `.cs` together with its `.meta`. Leave line-ending-only changes (e.g. `ProjectSettings/*.asset`) and `.idea/` out.
- Push only when asked.
- Pull requests are done by the user: never create, edit, comment on, merge or close a pull request. When work is ready, say so and suggest a title and description the user can paste.

## Language
- Code, comments and docs in English. The user may write to me in English or Danish.

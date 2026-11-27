# Art brief: Dolfus's tower dining room

For the team members making the 3D art for the dinner scene (Milestone 7a in `PLAN.md`). The scene already has a layout with placeholders, so models can be dropped in as they are finished, one at a time.

## The scene

The player is Dolfus Damp's new apprentice. They sit at a small table across from Dolfus, an elderly, kind, absent-minded wizard, in the dining room of his crooked tower by the Mirewood. It is evening, after the apprentice's exams. The room should feel **cosy, warm and a bit cluttered**: candle or lamp light, old wood, books and odd magical objects, nothing grand.

The player never walks around. The camera is fixed at the player's seat, so **only what is visible from that seat matters**. The back of the room (behind the player) is never seen.

What the player sees, with placeholders (camera at the player's seat, 45° field of view):

- Dolfus's seat straight ahead, across the table.
- The table top in the lower third of the screen.
- The wall behind Dolfus, and a little of the side walls and floor.

## Technical rules

| Topic | Rule |
|---|---|
| Format | FBX (preferred) or glTF/GLB. Unity also reads `.blend`, but only if Blender is installed on every PC, so please export FBX. |
| Scale | **1 unit = 1 metre**. A dining chair seat is about 0.45 m high, the table top about 0.75 m. |
| Axes | Y-up, the model's front facing **+Z** in Unity. After importing, check it stands upright, is the right size and faces +Z (the blue arrow). From Blender, ticking "Apply Transform" in the FBX exporter usually fixes lying-down or 100× too big models. |
| Pivot | Furniture and props: **centre of the bottom**, on the floor. Room shell: the room's floor centre. Characters: between the feet. |
| Polygons | Small props under 2k triangles, furniture under 10k, room shell under 30k. This is a single small room, so there is room to spare; mostly avoid millions-of-triangles sculpts. |
| Materials | Unity **URP Lit** (metallic workflow). Deliver base colour, normal and (optional) a packed metallic/smoothness map. Avoid Blender-only shader nodes; they do not import. |
| Textures | PNG or TGA, power of two: 1024 for props, 2048 for the table, room and Dolfus. sRGB for colour, linear for normal/mask maps. |
| Naming | `PascalCase`, no spaces, e.g. `DiningTable.fbx`, `DiningTable_BaseColor.png`, `DiningTable_Normal.png`. |
| Lights | Do not include lights or cameras in the FBX files; the scene has its own. |

## Where the models go

The scene `Assets/Scenes/Convai.unity` has a `DinnerRoom` object with these anchors. Models are placed **as children of their anchor at local position 0**, so if scale and pivot follow the rules above, they land in the right spot.

| Anchor | Position (m) | Facing | Goes here |
|---|---|---|---|
| `Room` | 0, 0, 0 | – | Room shell (floor, walls, ceiling, window, fireplace…). Placeholder room is 5 × 5 m, 3 m high, centred on the table. |
| `Table` | 0, 0, 0 | – | The dining table. Placeholder top: 1.0 m wide (x) × 1.2 m deep (z), 0.75 m high. |
| `PlayerSeat` | 0, 0, -0.95 | +Z (towards Dolfus) | The player's chair. The camera sits here at 1.2 m. |
| `DolfusSeat` | 0, 0, 0.95 | -Z (towards the player) | Dolfus's chair. Dolfus himself is a separate sub-plan. |
| `Props` | 0, 0.75, 0 (table-top height) | – | Things on the table: plates, goblets, stew pot, candles, books. |
| `Lights` | – | – | Claude places the lights; light fittings (lamp, candles) are models under `Props` or `Room`. |

## What to make (in order of impact)

1. **Room shell**: the wall behind Dolfus matters most (window, shelves, fireplace or tapestry).
2. **Dining table** and **two chairs** (Dolfus's can be grander or more battered).
3. **Table props**: two plates, two goblets, a stew pot or bowl, cutlery, candles or an oil lamp.
4. **Clutter** for the visible walls and corners: books, jars, a broom, a crystal ball, a cat bed…
5. **Dolfus's forgotten gift** (for a later story beat): a small wrapped present that can sit somewhere visible but easy to miss, e.g. on a shelf behind him.

Dolfus's character model (with face rig for lip-sync) is planned separately. If someone wants to take it on, talk to Christopher first.

## How to deliver

- Put source files (`.blend`, `.psd`) in your own storage. Only **exported FBX + textures** go into the project.
- Put them in `Assets/_Project/Art/<Category>/<AssetName>/`, e.g. `Assets/_Project/Art/Furniture/DiningTable/`. Let Unity create the `.meta` files and commit them with the assets.
- Commit on your own branch and tell Christopher; Claude sets up import settings, URP materials and prefabs in `Assets/_Project/Prefabs/`, and swaps out the placeholders.
- **Large files:** the repo does not use Git LFS yet. GitHub rejects files over 100 MB and the repo grows with every texture change. Before the first big batch, the team should decide whether to turn on LFS for `*.fbx`, `*.png`, `*.tga`, `*.psd` (Christopher decides; Claude can set it up).

## Open questions for the team

1. Art style: realistic, stylised (hand-painted, chunky shapes) or low-poly? Stylised usually hides small mistakes and fits a whimsical wizard.
2. Who makes which models, and by when?
3. Git LFS: yes or no (see above)?

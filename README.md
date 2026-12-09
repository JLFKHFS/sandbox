# Ragdoll Sandbox (Unity + Blender prototype)

A playable first-person sandbox foundation. The repository includes a Blender Python asset generator for detailed first-person arms, seven weapon viewmodels, and a tactical NPC model. The generated FBX files are loaded by Unity from `Assets/Resources/Generated`.

## Generate the models

1. Install Blender 3.6 or newer.
2. Open a terminal in the project root and run:
   - Windows: `blender --background --python Tools/Blender/generate_viewmodels.py`
   - Or open Blender, switch to the **Scripting** workspace, load `Tools/Blender/generate_viewmodels.py`, and click **Run Script**.
3. Wait for the FBX files to appear under `Assets/Resources/Generated` and for Unity to finish importing them.
4. Return to Unity and press Play. The first-person arms and selected weapon load automatically; NPCs use the generated model when spawned.

The generator creates named, beveled mesh parts and PBR materials for sleeves, gloves, firearm receivers, stocks, barrels, sights, magazines, and attachments. It exports AK-47, Glock, Desert Eagle, sniper rifle, RPG, minigun, shotgun, and `Sandbox_NPC.fbx`. These are original stylized prototype meshes, not photogrammetry or PUBG assets; edit the script in Blender to adjust proportions, details, and materials.

## Run the game

Use Unity 6 or a recent Unity LTS release. Add this repository folder in Unity Hub, wait for import, and press Play in an empty scene. The bootstrap creates the menu automatically.

## Features and controls

- Main menu, five selectable environments, basic first-person movement and jump.
- **WASD** move, **Mouse** look, **Space** jump, **Shift** sprint.
- **Left mouse** fire, **R** reload, **1–7** select weapon, **G** throw grenade.
- **P** spawn NPC, **Tab** interact with the aimed NPC, **H** show controls, **Esc** return to menu.
- Weapon firing adds camera kick; movement animates the viewmodel with sway and bob.
- NPCs have simple flee/hands-up behavior, numbered health labels, and interaction requests.

The visual assets are generated locally by Blender rather than committed as opaque FBX binaries. Blender and Unity both need to be installed; running the generator once is required for the detailed meshes to appear in-game. Without generated FBX files, the prototype remains playable with its simple placeholder NPCs.

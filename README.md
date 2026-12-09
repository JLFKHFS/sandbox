# Ragdoll Sandbox

The game is a Unity prototype. First-person arms, guns, NPC equipment and gunshot sound are created by the runtime scripts; they do not depend on an external Blender export, prefabs, or files under `Resources`.

## Open and run

1. Update the project to the latest `main` branch (`git pull origin main`) or download the repository ZIP again.
2. Open the repository folder in Unity Hub and wait until Unity finishes compiling and importing.
3. Press **Play**, click **PLAY**, choose a map, and enter the Game view.
4. Click the Game view so it captures keyboard and mouse input. Press **P** to spawn an NPC; use **1–7** to change weapons and left mouse button to fire.

## Controls

- **WASD** move; **Mouse** look; **Space** jump; **Left Shift** sprint.
- **Left mouse** fire; **R** reload; **1–7** switch weapon; **G** throw a grenade.
- **P** spawn NPC; **Tab** interact with the NPC under the crosshair; **H** toggle help; **Esc** return to menu.

The first-person arms and selected weapon are built as child objects of the runtime camera. NPCs are built when spawned. Health ID labels are projected above NPCs while they are on screen. Firing synthesizes a short placeholder gunshot clip in Unity; it is not a recorded realistic weapon sound.

The `Tools/Blender/generate_viewmodels.py` script is optional and is not required for the in-game models. The prototype uses procedural meshes and is not PUBG-quality art or production audio.

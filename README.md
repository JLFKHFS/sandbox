# Ragdoll Sandbox (Unity prototype)

A small, dependency-free Unity sandbox foundation. The scene and its UI/world are created at runtime, so the repository can be opened as a Unity project and tested without downloading external models or audio.

## Run it

1. Install Unity **2022.3 LTS** or newer.
2. In Unity Hub choose **Add > Add project from disk** and select this repository folder.
3. Open the project, open any scene (an empty scene is fine), and press **Play**. The bootstrap creates the menu automatically.

## Included

- Main menu with **Play** and **Exit**, followed by five selectable maps.
- Procedurally built, lightweight test environments and a first-person controller.
- Spawnable NPCs with numbered health labels, simple flee/hands-up behavior, and five interaction requests. Requests are accepted with 90% probability.
- Seven selectable prototype weapons, hitscan firing, reload, a throwable grenade, and simple area damage.
- Procedural placeholder gunshot audio and an **H** controls overlay.

This is a playable prototype, not a finished PUBG-quality art/audio package. Character meshes, animations, polished environments, advanced ragdoll physics, and recorded weapon/voice audio are not included; replace the primitive meshes and generated audio with licensed assets for production.

## Controls

- **WASD** move; **Mouse** look; **Space** jump; **Left Shift** sprint
- **Left mouse** fire; **R** reload; **1–7** select weapon; **G** throw grenade
- **P** spawn NPC; **Tab** open interaction with the NPC under the crosshair; **H** toggle help
- **Esc** return to the menu

All gameplay code is under `Assets/Scripts`. No external Unity packages are required.

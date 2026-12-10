# Fixes: NPC hitboxes, animations and first-person model placement

Latest runtime update improves the placeholder prototype: NPCs now have separate trigger hurtboxes for the head, torso, arms and legs, with headshots dealing extra damage. NPC movement includes simple procedural gait, idle breathing/head motion, and a raised-hands animation. First-person forearms, palms, fingers and the weapon are built as camera children with closer hand/grip placement; firing triggers procedural audio and camera kick.

To test: update the project, enter Play mode, choose a map, press **P** to spawn an NPC, and shoot its head/torso. The hurtbox shapes are gameplay approximations, not a production character rig. Animation is procedural and does not include imported motion-capture clips.

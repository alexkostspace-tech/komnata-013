# Komnata 013 — project architecture

## Target
Unity 6 (6000.0.30f1), Universal Render Pipeline (URP), Android-first.

## Core principles
- Use Unity's supported rendering, input, physics, animation and audio systems.
- Keep gameplay logic independent from individual location scenes.
- Build each location as a separate scene; do not hard-code all geometry into a runtime bootstrap.
- Use reusable prefabs and ScriptableObject data for clues, interactables, doors, dialogue and objectives.
- Keep a mobile quality tier and profile performance on a real Android device.

## Planned project layout
- Assets/Scenes/Locations/ — Room 013, laboratory, corridors and later locations.
- Assets/Scenes/Systems/ — persistent bootstrap and loading scenes.
- Assets/Prefabs/Player/ — player rig, camera and mobile controls.
- Assets/Prefabs/Interactables/ — clues, doors, switches and inspectable props.
- Assets/Art/Materials/ — URP materials and material variants.
- Assets/Art/Environment/ — modular walls, floors, doors, furniture and laboratory kits.
- Assets/Audio/ — ambience, music and interaction sounds.
- Assets/Scripts/Core/ — game state, save system, scene flow and event channels.
- Assets/Scripts/Interaction/ — reusable interaction contracts and components.
- Assets/Scripts/Locations/ — location-specific logic only.
- Assets/Settings/ — URP pipeline and renderer assets.

## Migration sequence
1. Install URP and Input System, generate and assign the URP pipeline asset.
2. Verify a clean Android build and stable full-screen portrait rendering.
3. Replace the temporary runtime-generated room with authored scenes and modular prefabs.
4. Integrate a supported first-person controller and touch controls.
5. Port clue, door, story and mirror systems into reusable components.
6. Build the laboratory and subsequent locations from the same modular kit.

## Visual target
Use URP Lit materials, PBR base-color/normal/metallic-roughness maps, baked lighting where appropriate, selective realtime lights and shadows, reflection probes, decals and restrained post-processing. High-end effects must have scalable Android settings.

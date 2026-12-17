# Komnata 013 — production architecture

## Target
Unity 6 (6000.0.30f1), URP 17.0.3, Android-first.

## Core principles
- Free dependencies and free/licensed assets only.
- Use Unity-supported rendering, input, physics, audio and navigation packages.
- Prefer a proven free component when it fits this game's interaction model and Unity version.
- Do not create custom replacements for existing suitable systems.
- Keep gameplay logic independent from individual location scenes.
- Build each location as an authored scene; do not hard-code final environment geometry into a runtime bootstrap.
- Use reusable prefabs and ScriptableObject data for clues, interactables, doors, dialogue and objectives.
- Keep scalable mobile quality profiles and profile performance on a real Android device.

## Foundation packages
- URP 17.0.3 — mobile rendering.
- Input System 1.8.0 — touch input foundation.
- AI Navigation 2.0.9 — NavMesh path planning.
- Unity Physics, Audio and UGUI modules.

Versions are pinned for Unity 6000.0.30f1. See FOUNDATION.md before changing dependencies.

## Implemented source systems (Unity validation pending)
- Editor automation creates and assigns URP renderer/pipeline assets.
- Enhanced Touch recognises tap and swipe gestures.
- AI Navigation builds a runtime NavMesh and moves the player with a NavMeshAgent.
- Persistent clue progress is stored locally with a versioned JSON save record.

These are source-level implementations. Package import, editor compilation, runtime behaviour and Android performance remain unverified until a Unity build and device test complete.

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
1. Resolve pinned packages and validate generated/assigned URP assets.
2. Validate Enhanced Touch gestures on Android.
3. Validate runtime NavMesh construction and pathfinding around obstacles.
4. Replace the temporary runtime-generated room with authored scenes and modular prefabs.
5. Port clue, door, story and mirror systems into reusable components.
6. Add the laboratory and subsequent locations using the same modular kit.
7. Validate mobile performance and quality tiers before producing a release build.

## Visual target
Use URP Lit materials, PBR base-color/normal/metallic-roughness/AO maps, baked lighting where appropriate, selective realtime lights and shadows, reflection probes, decals and restrained post-processing. High-end effects must have scalable Android settings. The current primitive room is only a placeholder and is not the intended final visual quality.

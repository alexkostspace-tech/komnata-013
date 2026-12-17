# Room 013 — Free production foundation

## Non-negotiable project rules
- Free tools and assets only. No paid Asset Store dependencies.
- Visual target: highly realistic, cinematic 3D, not primitive placeholder geometry.
- Prefer a proven free component when it fits this game's interaction model and Unity version. Write custom code only where no suitable free component exists.
- Android is the target platform. Do not add desktop-only controls or visible virtual joysticks.
- Avoid repeated APK builds. Integrate a complete, reviewed batch before triggering the next Android build.

## Engine and package baseline
Project editor baseline: Unity 6000.0.30f1.

Pinned Unity packages:
- Universal Render Pipeline 17.0.3 — mobile-capable rendering foundation.
- Input System 1.8.0 — released package version for Unity 6000.0.
- AI Navigation 2.0.9 — released package version for Unity 6000.0.
- Built-in Unity Audio, Physics and UGUI modules.

The package versions are pinned to the Unity 6000.0 generation. Do not casually upgrade individual Unity packages across editor generations.

## URP asset creation
Assets/Editor/Room013FoundationSetup.cs creates and assigns a Universal Renderer and Android URP asset after the editor loads. It is idempotent: existing assets are reused. The generated assets are:
- Assets/Settings/Room013_UniversalRenderer.asset
- Assets/Settings/Room013_URP_Android.asset

The editor must import packages and compile before these assets can be generated. The source script is not proof that Unity has already generated or validated the assets.

## Implemented source systems
- Input System Enhanced Touch: one-finger swipe to look, tap to move or inspect.
- Unity AI Navigation: runtime NavMesh generation and NavMeshAgent movement.
- Room013GameProgress: local versioned JSON save data for discovered clue IDs.
- The existing room generator remains a temporary prototype, not final environment art.

These implementations still require Unity compilation and real-device testing.

## Ready-made components and custom work
Use Unity's own packages for rendering, touch input, physics and navigation. Evaluate open-source MIT/BSD/Apache systems individually before import; verify Unity version, Android suitability, mobile interaction model, maintenance and license. A desktop FPS controller is not automatically suitable for this tap-to-walk adventure.

Current free asset sources:
- Poly Haven — CC0 3D models, HDRIs and PBR textures.
- ambientCG — CC0 PBR materials and HDRIs.

The build-time downloader in Tools/prepare_free_assets.py pins and verifies these Poly Haven assets:
- Metal Office Desk — imported as a Resources FBX and used in Room 013.
- Cassette Player — imported as a Resources FBX and used as the recorder clue prop.
- Caged Hanging Light — imported as a Resources FBX and used in the room lighting composition.
- Concrete Floor 02 and Yellow Plaster — downloaded as PBR map sets and assigned to floor/wall materials.

The assets are fetched during the cloud build, not committed as large binary files. A source configuration is not proof that the download/import succeeded; inspect the build log and APK before calling them validated.

No third-party game framework is currently approved as a complete replacement for the game's core. Do not integrate a large RPG/FPS framework merely because it includes inventory or dialogue; it must fit this specific first-person mobile mystery game.

## Architecture target
- Persistent core: game state, save/load, scene flow, audio and objective state.
- Location scenes: Room 013, laboratory and later spaces.
- Reusable prefabs: player rig, doors, clue props, inspectable objects, lighting and environment modules.
- Data-driven content: ScriptableObjects for clues, dialogue, objectives and interactables.
- Player: first-person camera; swipe to look; tap a walkable surface to move; tap a prop to approach and inspect; tap a door to interact.
- Visuals: real meshes, PBR base-color/normal/metallic-roughness/AO maps, baked lighting where appropriate, reflection probes, controlled realtime shadows, restrained post-processing and LODs.
- Quality profiles: scalable settings for low, medium and high Android hardware.

## Validation gates before the next APK
1. Unity 6000.0.30f1 resolves every pinned package without errors.
2. URP assets are generated and assigned in Graphics and Quality settings.
3. Enhanced Touch compiles and responds correctly to taps and swipes.
4. AI Navigation builds a walkable surface and the player can route around obstacles.
5. Scene content is no longer represented by flat colored cubes as the final art direction.
6. Android build succeeds and the APK artifact is verified.
7. Real-device testing confirms touch controls, frame rate, memory use, heat and visual quality.

A source commit, successful package resolution, a successful APK build and a successful on-device test are separate milestones. Never report one as another.

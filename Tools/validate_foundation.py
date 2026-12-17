#!/usr/bin/env python3
"""Fast source/configuration checks before spending Unity build minutes."""
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def read(relative):
    path = ROOT / relative
    if not path.is_file():
        raise RuntimeError("Required project file is missing: " + relative)
    return path.read_text(encoding="utf-8")


def require(condition, message):
    if not condition:
        raise RuntimeError(message)


def main():
    manifest = json.loads(read("Packages/manifest.json"))
    deps = manifest.get("dependencies", {})
    expected = {
        "com.unity.render-pipelines.universal": "17.0.3",
        "com.unity.inputsystem": "1.8.0",
        "com.unity.ai.navigation": "2.0.9",
        "com.unity.modules.particlesystem": "1.0.0",
    }
    for package, version in expected.items():
        require(deps.get(package) == version, "Unexpected package version: " + package)

    project_version = read("ProjectSettings/ProjectVersion.txt")
    require("6000.0.30f1" in project_version, "Unity editor version drifted; re-check package compatibility.")

    player_settings = read("ProjectSettings/ProjectSettings.asset")
    require("activeInputHandler: 2" in player_settings, "Both legacy and new Input System backends must remain enabled during migration.")

    urp_setup = read("Assets/Editor/Room013FoundationSetup.cs")
    require("UniversalRenderPipelineAsset.Create(renderer)" in urp_setup, "URP pipeline asset creation is missing.")
    require("GraphicsSettings.defaultRenderPipeline = pipeline" in urp_setup, "URP is not assigned as the default pipeline.")

    touch = read("Assets/Scripts/Room013FirstPerson.cs")
    require("Touch.activeTouches" in touch and "EnhancedTouchSupport.Enable()" in touch, "Enhanced Touch input migration is incomplete.")
    require("NavMeshAgent" in touch and "SetDestination" in touch, "Tap-to-move pathfinding integration is missing.")

    bootstrap = read("Assets/Scripts/Room013Bootstrap.cs")
    require("NavMeshSurface" in bootstrap and "BuildNavMesh()" in bootstrap, "Runtime NavMesh surface generation is missing.")
    require(bootstrap.index("Physics.SyncTransforms();") < bootstrap.index("BuildNavigation();"),
            "Physics transforms must be synchronized before NavMesh collection.")
    require(bootstrap.index("BuildNavigation();") < bootstrap.index("BuildDoor();"),
            "The animated exit door must not be baked as a permanent NavMesh obstacle.")
    require(bootstrap.index("BuildLighting();") < bootstrap.index("BuildAtmosphere();"),
            "Atmosphere must initialize after the room lighting.")
    require("RenderSettings.fogMode = FogMode.ExponentialSquared" in bootstrap and "ParticleSystem" in bootstrap,
            "Low-cost indoor haze and dust atmosphere are missing.")
    require("warm.shadows = LightShadows.None" in bootstrap,
            "The warm point light must remain shadowless for mobile performance.")
    require('Resources.Load<GameObject>("Environment/PolyHaven/" + slug + "/Model")' in bootstrap and 'SpawnAsset("metal_office_desk"' in bootstrap, "The CC0 desk model is not connected to the room.")

    clue = read("Assets/Scripts/Room013Clue.cs")
    require("void Start()" in clue and "HasDiscovered(Id)" in clue, "Saved clue visuals must initialize after bootstrap assigns clue IDs.")

    progress = read("Assets/Scripts/Core/Room013GameProgress.cs")
    require("PlayerPrefs.Save()" in progress and "discoveredClues" in progress, "Persistent clue progress is missing.")

    build_guard = read("Assets/Editor/Room013BuildValidation.cs")
    require("IPreprocessBuildWithReport" in build_guard and "RequiredModels" in build_guard,
            "Unity Android pre-build import validation is missing.")
    require("EnsureUrpAssetsForBuild()" in build_guard and "UniversalRenderPipelineAsset" in build_guard,
            "Android build must synchronously create and verify URP assets.")

    build_workflow = read(".github/workflows/build-android.yml")
    require("game-ci build ." in build_workflow and "--unity-email" in build_workflow and "--unity-password" in build_workflow,
            "Android workflow must use GameCI cloud activation with Unity email and password secrets.")
    require("UNITY_EMAIL" in build_workflow and "UNITY_PASSWORD" in build_workflow and "UNITY_LICENSE" not in build_workflow,
            "Android workflow must not require a manual .ulf license secret.")
    require("--target-platform Android" in build_workflow,
            "Android workflow must target Android APK output.")

    asset_script = read("Tools/prepare_free_assets.py")
    compile(asset_script, "Tools/prepare_free_assets.py", "exec")

    for relative in ("README.md", "STATUS.md", "DESIGN.md", "ARCHITECTURE.md"):
        require("Godot" not in read(relative), "Outdated engine reference found in " + relative)

    print("Foundation source checks passed. Unity compilation and Android runtime are still separate validation gates.")


if __name__ == "__main__":
    main()

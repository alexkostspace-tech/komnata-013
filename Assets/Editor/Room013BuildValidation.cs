#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed class Room013BuildValidation : IPreprocessBuildWithReport
{
    static readonly string[] RequiredModels =
    {
        "Environment/PolyHaven/metal_office_desk/Model",
        "Environment/PolyHaven/cassette_player/Model",
        "Environment/PolyHaven/caged_hanging_light/Model",
        "Environment/PolyHaven/metal_stool_01/Model",
        "Environment/PolyHaven/worn_metal_rack/Model",
        "Environment/PolyHaven/power_box_01/Model"
    };

    public int callbackOrder => -1000;

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.Android)
            return;

        // Diagnostic compatibility fallback: force OpenGL ES 3 on Android.
        // The device screenshot showed Vulkan while the scene stayed black;
        // testing GLES3 isolates a Vulkan/driver path issue from the URP scene setup.
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        Debug.Log("Room013: Android graphics API forced to OpenGLES3 for render-path diagnosis.");

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Room013FoundationSetup.EnsureUrpAssetsForBuild();

        if (!(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset))
            throw new BuildFailedException("Room013: Android build blocked because the URP pipeline is not assigned.");

        bool mainSceneEnabled = false;
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
        {
            if (scene.enabled && scene.path == "Assets/Scenes/Main.unity")
            {
                mainSceneEnabled = true;
                break;
            }
        }
        if (!mainSceneEnabled)
            throw new BuildFailedException("Room013: Assets/Scenes/Main.unity is missing or disabled in Build Settings.");

        foreach (string path in RequiredModels)
        {
            if (Resources.Load<GameObject>(path) == null)
                throw new BuildFailedException("Room013: required CC0 model failed Unity import: " + path);
        }

        if (Resources.Load<Texture2D>("Materials/PolyHaven/concrete_floor_02/diffuse") == null ||
            Resources.Load<Texture2D>("Materials/PolyHaven/concrete_floor_02/nor_gl") == null ||
            Resources.Load<Texture2D>("Materials/PolyHaven/yellow_plaster/diffuse") == null ||
            Resources.Load<Texture2D>("Materials/PolyHaven/yellow_plaster/nor_gl") == null)
            throw new BuildFailedException("Room013: required PBR albedo/normal maps failed Unity import.");

        Debug.Log("Room013: Android pre-build validation passed: URP, startup scene, six CC0 models and PBR maps are imported.");
    }
}
#endif

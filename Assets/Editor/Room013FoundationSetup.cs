#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public static class Room013FoundationSetup
{
    private const string SettingsFolder = "Assets/Settings";
    private const string ResourcesFolder = "Assets/Resources";
    private const string RendererPath = SettingsFolder + "/Room013_UniversalRenderer.asset";
    private const string PipelinePath = ResourcesFolder + "/Room013_URP_Android.asset";
    private const string ShaderCollectionPath = ResourcesFolder + "/Room013RuntimeShaders.shadervariants";

    static Room013FoundationSetup()
    {
        EditorApplication.delayCall += EnsureUrpAssets;
    }

    public static void EnsureUrpAssetsForBuild()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            throw new System.InvalidOperationException("Unity Editor is still compiling or importing assets; URP setup cannot be finalized before the Android build.");
        EnsureUrpAssets();
        AssetDatabase.SaveAssets();
        if (GraphicsSettings.defaultRenderPipeline == null)
            throw new System.InvalidOperationException("URP pipeline asset was not created or assigned.");
    }

    private static void EnsureRuntimeShadersIncluded()
    {
        // ShaderVariantCollection is a supported Unity 6 way to retain shaders
        // referenced dynamically by Shader.Find without using removed GraphicsSettings APIs.
        if (!AssetDatabase.IsValidFolder(ResourcesFolder))
            AssetDatabase.CreateFolder("Assets", "Resources");

        var collection = AssetDatabase.LoadAssetAtPath<ShaderVariantCollection>(ShaderCollectionPath);
        if (collection == null)
        {
            collection = new ShaderVariantCollection();
            AssetDatabase.CreateAsset(collection, ShaderCollectionPath);
        }

        string[] requiredNames =
        {
            "Universal Render Pipeline/Lit",
            "Universal Render Pipeline/Unlit",
            "Universal Render Pipeline/Particles/Unlit"
        };

        foreach (string shaderName in requiredNames)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError("[Room013] Required runtime shader not found in Editor: " + shaderName);
                continue;
            }

            var variant = new ShaderVariantCollection.ShaderVariant(
                shader, PassType.ScriptableRenderPipeline);
            if (!collection.Contains(variant))
                collection.Add(variant);
        }

        EditorUtility.SetDirty(collection);
        Debug.Log("[Room013] Runtime URP shader variants retained: " + collection.shaderCount);
    }

    private static void EnsureUrpAssets()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += EnsureUrpAssets;
            return;
        }

        if (!AssetDatabase.IsValidFolder(SettingsFolder))
            AssetDatabase.CreateFolder("Assets", "Settings");

        var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
        if (renderer == null)
        {
            renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            renderer.name = "Room013_UniversalRenderer";
            AssetDatabase.CreateAsset(renderer, RendererPath);
        }

        var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
        if (pipeline == null)
        {
            pipeline = UniversalRenderPipelineAsset.Create(renderer);
            pipeline.name = "Room013_URP_Android";
            pipeline.supportsHDR = false;
            pipeline.supportsCameraOpaqueTexture = false;
            pipeline.supportsCameraDepthTexture = false;
            pipeline.msaaSampleCount = 2;
            pipeline.renderScale = 1f;
            pipeline.shadowDistance = 18f;
            AssetDatabase.CreateAsset(pipeline, PipelinePath);
        }

        GraphicsSettings.defaultRenderPipeline = pipeline;
        EnsureRuntimeShadersIncluded();
        QualitySettings.renderPipeline = pipeline;

        EditorUtility.SetDirty(renderer);
        EditorUtility.SetDirty(pipeline);
        AssetDatabase.SaveAssets();
        Debug.Log("[Room013] URP Android foundation is installed and assigned.");
    }
}
#endif

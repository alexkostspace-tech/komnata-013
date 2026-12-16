#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public static class ProjectPipelineSetup
{
    const string Folder = "Assets/Settings";
    const string PipelinePath = Folder + "/Komnata013_URP.asset";

    static ProjectPipelineSetup()
    {
        EditorApplication.delayCall += EnsurePipeline;
    }

    public static void EnsurePipeline()
    {
        try
        {
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets", "Settings");

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                var rendererPath = Folder + "/Komnata013_URP_Renderer.asset";
                var renderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(rendererPath);

                if (renderer == null)
                {
                    var factory = typeof(UniversalRenderPipelineAsset)
                        .GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                        .FirstOrDefault(m => m.Name == "CreateRendererAsset" && m.GetParameters().Length == 4);

                    if (factory == null)
                        throw new InvalidOperationException("Unity URP renderer factory was not found.");

                    var args = factory.GetParameters();
                    var rendererKind = Enum.Parse(args[1].ParameterType, "UniversalRenderer");
                    renderer = factory.Invoke(null, new object[] { PipelinePath, rendererKind, true, "Renderer" }) as ScriptableRendererData;
                }

                if (renderer == null)
                    throw new InvalidOperationException("Unity could not create Universal Renderer Data.");

                var create = typeof(UniversalRenderPipelineAsset)
                    .GetMethods(BindingFlags.Static | BindingFlags.Public)
                    .FirstOrDefault(m => m.Name == "Create" && m.GetParameters().Length == 1 &&
                                         typeof(ScriptableRendererData).IsAssignableFrom(m.GetParameters()[0].ParameterType));
                if (create == null)
                    throw new InvalidOperationException("Unity URP asset factory was not found.");

                pipeline = create.Invoke(null, new object[] { renderer }) as UniversalRenderPipelineAsset;
                if (pipeline == null)
                    throw new InvalidOperationException("Unity could not create the URP Pipeline Asset.");

                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
            EditorUtility.SetDirty(pipeline);
            AssetDatabase.SaveAssets();
            Debug.Log("Komnata013: URP configured: " + PipelinePath);
        }
        catch (Exception exception)
        {
            Debug.LogError("Komnata013 URP setup failed: " + exception);
            throw;
        }
    }
}

public sealed class EnsurePipelineBeforeBuild : IPreprocessBuildWithReport
{
    public int callbackOrder => -1000;
    public void OnPreprocessBuild(BuildReport report)
    {
        ProjectPipelineSetup.EnsurePipeline();
    }
}
#endif

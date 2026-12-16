#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class Room013PolyHavenTextureImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/Resources/Materials/PolyHaven/"))
            return;

        var importer = (TextureImporter)assetImporter;
        string file = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();

        if (file.Contains("nor"))
            importer.textureType = TextureImporterType.NormalMap;
        else if (file.Contains("rough") || file.Contains("metal") || file.Contains("ao") || file.Contains("arm") || file.Contains("spec"))
            importer.sRGBTexture = false;

        importer.mipmapEnabled = true;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.Compressed;
    }

    void OnPostprocessMaterial(Material material)
    {
        if (material == null || material.shader == null || material.shader.name != "Standard")
            return;

        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null)
            return;

        Color color = material.HasProperty("_Color") ? material.GetColor("_Color") : Color.white;
        Texture albedo = material.HasProperty("_MainTex") ? material.GetTexture("_MainTex") : null;
        Texture normal = material.HasProperty("_BumpMap") ? material.GetTexture("_BumpMap") : null;
        Texture metallic = material.HasProperty("_MetallicGlossMap") ? material.GetTexture("_MetallicGlossMap") : null;
        float smoothness = material.HasProperty("_Glossiness") ? material.GetFloat("_Glossiness") : 0.35f;
        material.shader = urpLit;
        material.SetColor("_BaseColor", color);
        if (albedo != null) material.SetTexture("_BaseMap", albedo);
        if (normal != null)
        {
            material.SetTexture("_BumpMap", normal);
            material.EnableKeyword("_NORMALMAP");
        }
        if (metallic != null)
        {
            material.SetTexture("_MetallicGlossMap", metallic);
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
        }
        material.SetFloat("_Smoothness", smoothness);
    }
}
#endif

using UnityEngine;

public static class Room013MaterialLibrary
{
    public static void Configure(Material material, string objectName, Color tint)
    {
        if (material == null) return;

        material.color = tint;
        material.SetColor("_BaseColor", tint);
        string textureSet = null;
        Vector2 tiling = Vector2.one;

        if (objectName == "Floor")
        {
            textureSet = "concrete_floor_02";
            tiling = new Vector2(2.5f, 2.5f);
        }
        else if (objectName.Contains("Wall") || objectName == "Ceiling")
        {
            textureSet = "yellow_plaster";
            tiling = new Vector2(2f, 2f);
        }

        if (string.IsNullOrEmpty(textureSet)) return;

        Texture2D albedo = Resources.Load<Texture2D>("Materials/PolyHaven/" + textureSet + "/diffuse");
        Texture2D normal = Resources.Load<Texture2D>("Materials/PolyHaven/" + textureSet + "/nor_gl");

        if (albedo != null)
        {
            material.SetTexture("_BaseMap", albedo);
            material.SetTextureScale("_BaseMap", tiling);
            material.SetColor("_BaseColor", Color.white);
        }

        if (normal != null)
        {
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", 0.75f);
            material.EnableKeyword("_NORMALMAP");
        }

        material.SetFloat("_Metallic", 0.04f);
        material.SetFloat("_Smoothness", objectName == "Floor" ? 0.22f : 0.32f);
    }
}

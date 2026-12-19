using UnityEditor;
using UnityEngine;

// Editor-only tool, not part of the game. Many free models were made for Unity's old "Built-in" renderer and
// look pink in URP. This menu item moves their textures to the URP Lit shader. Run it once after SetupAssets.ps1.
public static class FixImportedMaterials
{
    static readonly string[] Folders =
    {
        "Assets/Flooded_Grounds", "Assets/VGtiXN", "Assets/GamerSquid", "Assets/Dumpster", "Assets/Sector Warzone", "Assets/RSG",
        "Assets/Scenes/Pistol 92", "Assets/Police_Props", "Assets/Low Poly SMG Weapon Pack 2", "Assets/Polygon zombie package",
    };

    [MenuItem("Zombie Arena/Fix Imported Materials")]
    public static void Fix()
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        int count = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Material", Folders))
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (m.shader == lit) continue; // already converted

            // Read the old values first: changing the shader hides them.
            Texture albedo = FindTexture(m, "_MainTex", "_Albedo", "_BaseMap", "_Diffuse");
            Texture normal = FindTexture(m, "_BumpMap", "_Normal", "_NormalMap");
            Texture metal = FindTexture(m, "_MetallicGlossMap", "_Metallic_Smoothness", "_MetallicSmoothness", "_MetallicMap");
            Texture occlusion = FindTexture(m, "_OcclusionMap", "_AO", "_Occlusion");
            Color color = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
            float smoothness = m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness") : 0.4f;
            float mapSmoothness = m.HasProperty("_GlossMapScale") ? m.GetFloat("_GlossMapScale") : 1f;

            m.shader = lit;
            m.SetTexture("_BaseMap", albedo);
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", metal != null ? mapSmoothness : Mathf.Min(smoothness, 0.5f));
            SetMap(m, "_BumpMap", normal, "_NORMALMAP");
            SetMap(m, "_MetallicGlossMap", metal, "_METALLICSPECGLOSSMAP");
            SetMap(m, "_OcclusionMap", occlusion, "_OCCLUSIONMAP");
            EditorUtility.SetDirty(m);
            count++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"Fixed {count} imported materials.");
    }

    // The old shaders use different names for the same texture: return the first one that is set.
    static Texture FindTexture(Material m, params string[] names)
    {
        foreach (string name in names)
            if (m.HasProperty(name) && m.GetTexture(name) != null) return m.GetTexture(name);
        return null;
    }

    static void SetMap(Material m, string property, Texture texture, string keyword)
    {
        if (texture == null) return;
        m.SetTexture(property, texture);
        m.EnableKeyword(keyword);
    }
}

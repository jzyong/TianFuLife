using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

// Recover the coverage that comes from thousands of individual curves in
// Cycles. Bake it into the one existing texture at import, before mipmaps.
sealed class PortraitRootsImporter : AssetPostprocessor {
    const string Path = "Assets/Resources/Models/PortraitRoots.png";
    public override uint GetVersion() => 4;
    // Keep the alpha-tested HDRP variant in the player, including the
    // depth and shadow passes. Use one material for both LODs and poses.
    public static void Prepare() {
        const string path = "Assets/Resources/Surfaces/PortraitHair.mat";
        var roots = AssetDatabase.LoadAssetAtPath<Texture2D>(Path);
        if (!roots || roots.width != 2048 || roots.height != 1024)
            throw new System.InvalidOperationException("Missing split PortraitRoots texture");
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material) {
            material = new Material(Shader.Find("HDRP/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetTexture("_BaseColorMap", roots);
        material.SetColor("_BaseColor", new Color(.99f, .894f, .821f));
        material.SetFloat("_AlphaCutoffEnable", 1);
        material.SetFloat("_AlphaCutoff", .42f);
        material.SetFloat("_Smoothness", .19f);
        HDMaterial.ValidateMaterial(material);
        EditorUtility.SetDirty(material);
        Debug.Log("PortraitRoots: clipped skin boundary " + roots.format + " " + material.IsKeywordEnabled("_ALPHATEST_ON"));
    }
    void OnPreprocessTexture() {
        if (assetPath != Path) return;
        var settings = (TextureImporter)assetImporter;
        settings.alphaSource = TextureImporterAlphaSource.FromInput;
        settings.mipmapEnabled = true;
        settings.wrapMode = TextureWrapMode.Clamp;
        settings.filterMode = FilterMode.Trilinear;
        settings.anisoLevel = 4;
    }
    void OnPostprocessTexture(Texture2D map) {
        if (assetPath != Path || map.width != 2048 || map.height != 1024) return;
        Color32[] pixels = map.GetPixels32();
        for (int y = 0; y < map.height; ++y) {
            bool child = y >= 512;
            float v = ((y % 512) + .5f) / 512;
            for (int x = 0; x < map.width; ++x) {
                int j = y * map.width + x;
                Color src = pixels[j];
                float side = Mathf.SmoothStep(0, 1, (Mathf.Abs((x + .5f) / map.width - .5f) - .095f) * 8);
                // Preserve the clipped band around the ear. Let individual
                // tufts reach the forehead at slightly different lengths.
                float density = Mathf.Clamp01((.78f - src.r) * 1.62f);
                float tuft = Mathf.Clamp01(.53f + (density - v) * 3.25f);
                float weight = child ? Mathf.Lerp(.64f, .38f, side) : Mathf.Lerp(.49f, .36f, side);
                float setback = Mathf.Lerp(.18f, .055f, side) + .16f * (.5f - tuft);
                float coverage = weight * Mathf.SmoothStep(0, 1, (v - setback) * 2.35f);
                Color hair = Color.Lerp(src, new Color(.084f, .073f, .068f), coverage * (.44f + .94f * tuft));
                // The very first visible row still needs the colour of bare skin.
                Color scalp = child ? new Color32(193, 146, 114, 255) : new Color32(194, 142, 119, 255);
                float fade = Mathf.SmoothStep(0, 1, (v - .018f) * (2.95f + 3.4f * tuft));
                Color root = Color.Lerp(scalp, hair, fade);
                // Short stubble is translucent. Limit the length of the
                // alpha-cut tips over the ears and recover the softer
                // colour ramp above them instead of holes in dark hair.
                float shortHair = side * (child ? 1f : .62f);
                float tip = v + .058f * (tuft - .5f) + .051f * (src.a - .5f);
                float fringe = Mathf.SmoothStep(0f, 1f, (tip - .028f) / .166f);
                float gradient = Mathf.SmoothStep(0f, 1f, (tip - .093f) / .292f);
                root = Color.Lerp(root, Color.Lerp(scalp, hair, gradient), shortHair);
                root.a = Mathf.Lerp(src.a, fringe, shortHair);
                pixels[j] = root;
            }
        }
        map.SetPixels32(pixels);
        map.Apply(true, false);
        Debug.Log("PortraitRoots: baked strand coverage into two 2048x512 bands");
    }
}

#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

// The shared Sage Greenhouse look: colours, fonts and sprites. Used by the hub set-up; Wing A's boards are already in the scene.
public static class SageGreenhouseUI
{
    public const string Root = "Assets/_Greenhouse/_Shared/UI/SageGreenhouse";
    const string SpriteDir = Root + "/Sprites";
    const string FontDir = Root + "/Fonts";

    // Palette taken from the Wing C sheet
    public static readonly Color Brown = Hex("3B2A1C");
    public static readonly Color Muted = Hex("6B5B4B");
    public static readonly Color Sage = Hex("7C9A73");
    public static readonly Color SageDark = Hex("4E6E48");
    public static readonly Color Cream = Hex("F6EEDC");

    static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

    // ---------------------------------------------------------------- kit

    public static TMP_FontAsset Display() => FontAsset("HoneyNurseryDisplay-Bold");
    public static TMP_FontAsset Body() => FontAsset("SourceSans3-Regular");
    public static TMP_FontAsset Quiz() => FontAsset("HoneyNurseryQuiz-BoldItalic");

    static readonly Dictionary<string, TMP_FontAsset> fontCache = new Dictionary<string, TMP_FontAsset>();

    static TMP_FontAsset FontAsset(string ttfName)
    {
        if (fontCache.TryGetValue(ttfName, out var cached) && cached) return cached;
        string path = FontDir + "/" + ttfName + " SDF.asset";
        var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (!fa)
        {
            var ttf = AssetDatabase.LoadAssetAtPath<Font>(FontDir + "/" + ttfName + ".ttf");
            if (!ttf) { Debug.LogError("[SageUI] Missing font " + ttfName + ".ttf in " + FontDir); return null; }
            fa = TMP_FontAsset.CreateFontAsset(ttf, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            fa.name = ttfName + " SDF";
            AssetDatabase.CreateAsset(fa, path);
            fa.material.name = ttfName + " SDF Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            fa.atlasTextures[0].name = ttfName + " SDF Atlas";
            AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
            // anything the font lacks (symbols) falls back to Nunito, the old project font
            var nunito = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Greenhouse/_Shared/UI/Fonts/Nunito-Bold SDF.asset");
            if (nunito) fa.fallbackFontAssetTable = new List<TMP_FontAsset> { nunito };
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
        }
        fontCache[ttfName] = fa;
        return fa;
    }

    public static Sprite S(string folderAndName)
    {
        var sp = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "/" + folderAndName + ".png");
        if (!sp) Debug.LogWarning("[SageUI] Sprite not found: " + folderAndName + "");
        return sp;
    }
}

// Import settings for every PNG in the Sage kit: UI sprite, no mipmaps, full-rect mesh (needed for
// 9-slicing on world-space plates) and the 9-slice borders of the panel art.
public class SageSpriteImporter : AssetPostprocessor
{
    static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4>
    {
        // x = left, y = bottom, z = right, w = top (pixels)
        { "quiz_board_blank", new Vector4(48, 48, 48, 48) },
        { "task_board_blank", new Vector4(40, 40, 40, 40) },
        { "caption_normal_blank", new Vector4(40, 40, 40, 40) },
        { "caption_wrong_blank", new Vector4(130, 40, 40, 40) },
        { "answer_normal_blank", new Vector4(32, 32, 32, 32) },
        { "answer_hover_blank", new Vector4(32, 32, 32, 32) },
        { "answer_pressed_blank", new Vector4(32, 32, 32, 32) },
        { "answer_disabled_blank", new Vector4(32, 32, 32, 32) },
        { "answer_correct_blank", new Vector4(78, 32, 32, 32) },
        { "answer_wrong_blank", new Vector4(78, 32, 32, 32) },
        { "quiz_invite_sign_blank", new Vector4(45, 45, 45, 45) },
        { "begin_button_blank", new Vector4(40, 40, 40, 40) },
        { "clue_card_blank", new Vector4(200, 40, 40, 40) },
        { "current_task_highlight", new Vector4(12, 8, 12, 8) },
        { "progress_track", new Vector4(24, 8, 24, 8) },
        { "progress_fill", new Vector4(24, 8, 24, 8) },
    };

    void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').StartsWith(SageGreenhouseUI.Root + "/Sprites/")) return;
        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.alphaIsTransparency = true;
        ti.mipmapEnabled = false;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.filterMode = FilterMode.Bilinear;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.spritePixelsPerUnit = 100;
        var s = new TextureImporterSettings();
        ti.ReadTextureSettings(s);
        s.spriteMeshType = SpriteMeshType.FullRect;
        s.spriteGenerateFallbackPhysicsShape = false;
        ti.SetTextureSettings(s);
        var name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        ti.spriteBorder = Borders.TryGetValue(name, out var b) ? b : Vector4.zero;
    }
}
#endif

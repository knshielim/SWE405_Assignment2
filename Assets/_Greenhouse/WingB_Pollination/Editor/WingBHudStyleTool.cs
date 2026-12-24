using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

// Menu: Bloom Lab > 1d. Gives Wing B's boards, quiz, info card and labels the same look as Wing C's Nursery HUD
// (cream panels, sage frames, her fonts and checkboxes). It changes the look only, not how anything works.
// Run 1c first. Safe to run again: it replaces its own pieces.
// SAVE + COMMIT BEFORE RUNNING. If you don't like the result, close the scene without saving.
public static class WingBHudStyleTool
{
    const string Folder = "Assets/_Greenhouse/WingB_Pollination/UI/NurseryHUD/";
    const string SageMaterial = "Assets/_Greenhouse/WingB_Pollination/Materials/Interactive/M_Int_HudSage.mat";
    const string BackName = "Hud_Back";          // everything this tool adds behind the text sits in here
    const float RowHeight = 62f;

    static readonly Color32 Brown = new Color32(0x3A, 0x24, 0x15, 0xFF);
    static readonly Color32 DoneGreen = new Color32(0x3F, 0x5E, 0x45, 0xFF);
    static readonly Color32 Paper = new Color32(0xF7, 0xF5, 0xEB, 0xFF);
    static readonly Color32 Line = new Color32(0xC3, 0xC9, 0xB8, 0xFF);
    static readonly Color32 Gold = new Color32(0xB9, 0x85, 0x32, 0xFF);
    static readonly Color32 Sage = new Color32(0x6E, 0x8F, 0x73, 0xFF);

    static TMP_FontAsset display, body, quizFont;

    [MenuItem("Bloom Lab/1d. Match Wing C HUD Style (run 1c first)")]
    static void Run()
    {
        if (EditorApplication.isPlaying) { Say("Stop Play mode first."); return; }
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "WingB_Pollination") { Say("Open the WingB_Pollination scene first."); return; }

        var tracker = Object.FindFirstObjectByType<BloomTracker>();
        var boards = Object.FindObjectsByType<BloomTaskBoard>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var quiz = Object.FindFirstObjectByType<BloomQuiz>(FindObjectsInactive.Include);
        var card = Object.FindFirstObjectByType<BloomInfoCard>(FindObjectsInactive.Include);
        if (!tracker || !quiz || !boards.Any(b => b.name == "EntranceTaskBoard"))
        {
            Say("Can't find the entrance task board. Run Bloom Lab > 1c first, then this.");
            return;
        }
        if (!EditorUtility.DisplayDialog("Bloom Lab", "This changes how Wing B's boards, quiz and labels look.\n\nDid you save and commit in GitHub Desktop first?", "Yes, restyle it", "Cancel")) return;

        if (!Prepare(out string missing)) { Say("Missing file: " + missing + "\n\nNothing was changed."); return; }

        foreach (var b in boards) StyleBoard(b);
        StyleQuiz(quiz);
        if (card) StyleCard(card);
        int labels = StyleLabels(tracker.transform);

        EditorSceneManager.MarkSceneDirty(scene);
        Say($"Restyled {boards.Length} task boards, the quiz, the info card and {labels} labels.\n\nNow File > Save, then press Play.");
    }

    // ------------------------------------------------------------------ task boards
    static void StyleBoard(BloomTaskBoard board)
    {
        var root = (RectTransform)board.transform;
        Panel(root.GetComponent<Image>(), 1.6f);
        var back = Back(root);

        float top = 128f;                                    // middle of the first row
        float rowsHeight = board.rows.Count * RowHeight;
        Box("Rows", back, null, Paper, new Vector2(0f, top + RowHeight / 2f - rowsHeight / 2f), new Vector2(544f, rowsHeight));
        var highlight = Box("Highlight", back, Pic("task_highlight"), Color.white, new Vector2(0f, top), new Vector2(544f, RowHeight - 2f));
        for (int i = 0; i <= board.rows.Count; i++)
            Box("Line", back, null, Line, new Vector2(0f, top + RowHeight / 2f - i * RowHeight), new Vector2(544f, 2f));

        var header = root.Find("Header");
        if (header) Style(header.GetComponent<TMP_Text>(), display, 46f, Brown, new Vector2(0f, 197f), new Vector2(520f, 60f));

        for (int i = 0; i < board.rows.Count; i++)
        {
            var row = board.rows[i];
            if (!row.label) continue;
            float y = top - i * RowHeight;
            Style(row.label, body, 33f, Brown, new Vector2(32f, y), new Vector2(456f, 50f));
            row.label.alignment = TextAlignmentOptions.MidlineLeft;
            row.label.textWrappingMode = TextWrappingModes.NoWrap;

            // Swap the old checkbox and cross-out line for the HUD's
            if (row.tick) Object.DestroyImmediate(row.tick.gameObject);
            var old = root.Find("Checkbox_" + row.id);
            if (old) Object.DestroyImmediate(old.gameObject);
            if (row.strike) Object.DestroyImmediate(row.strike.gameObject);

            var box = Box("Checkbox_" + row.id, root, Pic("checkbox_empty"), Color.white, new Vector2(-232f, y), new Vector2(44f, 43f));
            var check = Box("Check", box, Pic("checkbox_checked"), Color.white, Vector2.zero, new Vector2(44f, 43f));
            check.gameObject.SetActive(false);
            row.check = check.gameObject;

            var strike = Box("Strike", row.label.transform, null, DoneGreen, Vector2.zero, new Vector2(100f, 4f));
            strike.anchorMin = strike.anchorMax = strike.pivot = new Vector2(0f, 0.5f);
            strike.anchoredPosition = Vector2.zero;
            strike.localScale = new Vector3(0f, 1f, 1f);
            row.strike = strike;
        }

        Box("ProgressTrack", back, Pic("progress_track"), Color.white, new Vector2(-70f, -199f), new Vector2(380f, 42f));
        var fill = Box("ProgressFill", back, Pic("progress_fill"), Color.white, new Vector2(-70f, -199f), new Vector2(380f, 42f)).GetComponent<Image>();
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillAmount = 0f;
        if (board.progressText)
        {
            Style(board.progressText, display, 38f, Brown, new Vector2(195f, -199f), new Vector2(130f, 50f));
            board.progressText.text = "0 / " + board.rows.Count;
        }

        board.progressFill = fill;
        board.highlight = highlight;
        board.pendingColor = Brown;
        board.doneColor = DoneGreen;
        EditorUtility.SetDirty(board);
    }

    // ------------------------------------------------------------------ quiz
    static void StyleQuiz(BloomQuiz quiz)
    {
        var root = (RectTransform)quiz.transform;
        Panel(root.GetComponent<Image>(), 1.3f);
        var back = Back(root);
        Box("GoldLine", back, null, Gold, new Vector2(0f, 132f), new Vector2(800f, 3f));
        Box("Feedback", back, null, Paper, new Vector2(0f, -164f), new Vector2(820f, 146f));

        var header = root.Find("Header");
        if (header) Style(header.GetComponent<TMP_Text>(), display, 30f, DoneGreen, new Vector2(0f, 268f), new Vector2(800f, 44f));
        Style(quiz.questionText, display, 36f, Brown, new Vector2(0f, 190f), new Vector2(800f, 104f), 24f);
        Style(quiz.feedbackText, body, 27f, Brown, new Vector2(0f, -164f), new Vector2(790f, 136f), 20f);
        Style(quiz.progressText, body, 25f, Brown, new Vector2(0f, -262f), new Vector2(800f, 36f));

        for (int i = 0; i < quiz.answerButtons.Length; i++)
        {
            var button = quiz.answerButtons[i];
            var rt = (RectTransform)button.transform;
            rt.anchoredPosition = new Vector2(0f, 88f - i * 70f);
            rt.sizeDelta = new Vector2(800f, 62f);

            var img = button.GetComponent<Image>();
            img.sprite = Pic("answer_normal");
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1.65f;
            img.color = Color.white;
            button.targetGraphic = img;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = Pic("answer_hover"),
                pressedSprite = Pic("answer_pressed"),
                disabledSprite = Pic("answer_disabled"),
            };

            var text = button.GetComponentInChildren<TMP_Text>(true);
            Style(text, quizFont, 28f, Brown, null, null, 18f);
            text.margin = new Vector4(48f, 4f, 48f, 6f);
            EditorUtility.SetDirty(button);
        }

        quiz.disabledSprite = Pic("answer_disabled");
        quiz.correctSprite = Pic("answer_correct");
        quiz.wrongSprite = Pic("answer_wrong");
        EditorUtility.SetDirty(quiz);
    }

    // ------------------------------------------------------------------ info card
    static void StyleCard(BloomInfoCard card)
    {
        var root = (RectTransform)card.transform;
        Panel(root.GetComponent<Image>(), 2f);
        var back = Back(root);
        Box("GoldLine", back, null, Gold, new Vector2(0f, 32f), new Vector2(350f, 2f));
        Style(card.titleText, display, 38f, Brown, new Vector2(0f, 58f), new Vector2(370f, 48f));
        Style(card.bodyText, body, 25f, Brown, new Vector2(0f, -28f), new Vector2(364f, 108f), 18f);
    }

    // ------------------------------------------------------------------ name tags + floating labels
    static int StyleLabels(Transform root)
    {
        var sage = AssetDatabase.LoadAssetAtPath<Material>(SageMaterial);
        if (!sage)
        {
            sage = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            sage.SetColor("_BaseColor", Sage);
            sage.SetFloat("_Smoothness", 0.3f);
            AssetDatabase.CreateAsset(sage, SageMaterial);
        }

        int count = 0;
        foreach (var label in root.GetComponentsInChildren<TextMeshPro>(true))
        {
            if (label.name != "Label") continue;
            bool isTag = label.GetComponentInParent<NameTag>(true);
            Vector2 size = isTag ? new Vector2(0.16f, 0.06f) : label.rectTransform.rect.size;

            var old = label.transform.Find(BackName);
            if (old) Object.DestroyImmediate(old.gameObject);
            var go = new GameObject(BackName);
            go.transform.SetParent(label.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, isTag ? 0.0015f : 0.004f);      // just behind the text
            var pic = go.AddComponent<SpriteRenderer>();
            pic.sprite = Pic("panel");
            pic.drawMode = SpriteDrawMode.Sliced;
            float scale = size.y / pic.sprite.bounds.size.y;                                  // keeps the frame in proportion
            go.transform.localScale = Vector3.one * scale;
            pic.size = size / scale;

            label.font = display;
            label.fontSharedMaterial = display.material;
            label.fontStyle = FontStyles.Normal;
            label.color = Brown;
            label.margin = new Vector4(size.x * 0.09f, size.y * 0.14f, size.x * 0.09f, size.y * 0.14f);
            EditorUtility.SetDirty(label);

            var plate = isTag ? label.transform.parent.Find("Plate") : null;
            if (plate) plate.GetComponent<Renderer>().sharedMaterial = sage;
            count++;
        }
        return count;
    }

    // ------------------------------------------------------------------ helpers
    static void Panel(Image img, float cornerScale)
    {
        img.sprite = Pic("panel");
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = cornerScale;       // higher = thinner frame
        img.color = Color.white;
        EditorUtility.SetDirty(img);
    }

    // A fresh, empty holder behind everything else on the canvas.
    static RectTransform Back(RectTransform root)
    {
        var old = root.Find(BackName);
        if (old) Object.DestroyImmediate(old.gameObject);
        var rt = new GameObject(BackName, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(root, false);
        rt.sizeDelta = root.rect.size;
        rt.SetAsFirstSibling();
        return rt;
    }

    static RectTransform Box(string name, Transform parent, Sprite sprite, Color color, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        img.rectTransform.anchoredPosition = pos;
        img.rectTransform.sizeDelta = size;
        return img.rectTransform;
    }

    // minSize > 0 lets long text shrink to fit its box.
    static void Style(TMP_Text t, TMP_FontAsset font, float size, Color color, Vector2? pos, Vector2? box, float minSize = 0f)
    {
        if (!t) return;
        t.font = font;
        t.fontSharedMaterial = font.material;
        t.fontStyle = FontStyles.Normal;
        t.fontSize = size;
        t.enableAutoSizing = minSize > 0f;
        if (minSize > 0f) { t.fontSizeMin = minSize; t.fontSizeMax = size; }
        t.color = color;
        if (pos.HasValue) t.rectTransform.anchoredPosition = pos.Value;
        if (box.HasValue) t.rectTransform.sizeDelta = box.Value;
        EditorUtility.SetDirty(t);
    }

    static Sprite Pic(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Folder + name + ".png");

    // Imports the pictures as sprites and makes the three fonts. Stops before the scene is touched if a file is missing.
    static bool Prepare(out string missing)
    {
        // border = the part of the picture that must not stretch: left, bottom, right, top
        var pics = new Dictionary<string, Vector4>
        {
            { "panel", new Vector4(44, 44, 44, 44) },
            { "answer_normal", new Vector4(30, 34, 30, 34) },
            { "answer_hover", new Vector4(30, 34, 30, 34) },
            { "answer_pressed", new Vector4(30, 34, 30, 34) },
            { "answer_disabled", new Vector4(30, 34, 30, 34) },
            { "answer_correct", new Vector4(70, 34, 30, 34) },      // wider on the left: the tick is there
            { "answer_wrong", new Vector4(70, 34, 30, 34) },
            { "checkbox_empty", Vector4.zero },
            { "checkbox_checked", Vector4.zero },
            { "task_highlight", Vector4.zero },
            { "progress_track", Vector4.zero },
            { "progress_fill", Vector4.zero },
        };
        AssetDatabase.Refresh();
        foreach (var p in pics)
        {
            missing = Folder + p.Key + ".png";
            var imp = AssetImporter.GetAtPath(missing) as TextureImporter;
            if (!imp) return false;
            var s = new TextureImporterSettings();
            imp.ReadTextureSettings(s);
            s.textureType = TextureImporterType.Sprite;
            s.spriteMode = (int)SpriteImportMode.Single;
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteBorder = p.Value;
            s.spritePixelsPerUnit = 100f;
            s.alphaIsTransparency = true;
            s.mipmapEnabled = true;                                 // stops shimmering in the headset
            s.wrapMode = TextureWrapMode.Clamp;
            imp.SetTextureSettings(s);
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
            if (!Pic(p.Key)) return false;
        }

        missing = Folder + "Fonts/HoneyNurseryDisplay-Bold.ttf";
        if (!(display = FontFor("HoneyNurseryDisplay-Bold"))) return false;
        missing = Folder + "Fonts/SourceSans3-Regular.ttf";
        if (!(body = FontFor("SourceSans3-Regular"))) return false;
        missing = Folder + "Fonts/HoneyNurseryQuiz-BoldItalic.ttf";
        if (!(quizFont = FontFor("HoneyNurseryQuiz-BoldItalic"))) return false;
        missing = null;
        return true;
    }

    static TMP_FontAsset FontFor(string file)
    {
        string path = Folder + "Fonts/" + file + " SDF.asset";
        var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (asset) return asset;
        var ttf = AssetDatabase.LoadAssetAtPath<Font>(Folder + "Fonts/" + file + ".ttf");
        if (!ttf) return null;

        asset = TMP_FontAsset.CreateFontAsset(ttf, 72, 7, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
        if (!asset) return null;
        AssetDatabase.CreateAsset(asset, path);
        asset.material.name = file + " Material";
        asset.atlasTexture.name = file + " Atlas";
        AssetDatabase.AddObjectToAsset(asset.material, asset);
        AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);

        var letters = new System.Text.StringBuilder();
        for (char c = ' '; c <= '~'; c++) letters.Append(c);
        letters.Append("\u00A0\u00B0\u2013\u2014\u2018\u2019\u201C\u201D\u2026");
        asset.TryAddCharacters(letters.ToString());
        asset.atlasPopulationMode = AtlasPopulationMode.Static;     // fixed letters: nothing to build on the headset
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        return asset;
    }

    static void Say(string msg) => EditorUtility.DisplayDialog("Bloom Lab", msg, "OK");
}

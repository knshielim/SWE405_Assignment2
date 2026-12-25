using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menu: Bloom Lab > 1i. Fixes after the first play test:
// 1. An empty tag holder shows a "?", and the holders, lines and placed tags can only be seen during the label task (BloomTagHolder).
// 2. The lines start at the edge of the holder and end at the right flower part.
// 3. The tray with its sign and tags stands next to the big flower: no walking back and forth, and not inside the info panel.
// 4. The two quizzes get their own questions again, and the seeds lie on the fruit instead of sticking out.
// The holders stay where they are, also the ones that were moved by hand. Safe to run again.
public static class WingBTagGameTool
{
    const string Font = "Assets/_Greenhouse/WingC_Nursery/UI/Sage/Fonts/Sage Display SDF.asset";
    const float HalfWide = 0.095f, HalfTall = 0.044f;        // the holder of 1f
    const float Reach = 0.75f;                               // from the player to the middle of the tray

    [MenuItem("Bloom Lab/1i. Fix The Name Tag Game")]
    static void Fix()
    {
        if (EditorApplication.isPlaying) { Say("Stop Play mode first."); return; }
        var wing = EditorSceneManager.GetActiveScene().name == "WingB_Pollination" ? GameObject.Find("WingB_Root") : null;
        if (!wing) { Say("Open the WingB_Pollination scene first."); return; }
        var labels = Object.FindFirstObjectByType<LabelSocketChecker>(FindObjectsInactive.Include);
        if (!labels) { Say("The label game is not in this scene."); return; }

        int holders = Dress(labels, wing.transform);
        if (holders == 0) { Say("There are no tag holders yet. Run Bloom Lab > 1f first. Nothing was changed."); return; }
        string tray = MoveTray(wing.transform);
        string quizzes = Quizzes();
        SeatSeeds(wing.transform);
        EditorSceneManager.MarkSceneDirty(wing.scene);
        Say($"Done.\n\n{holders} tag holders now show a \"?\" while they are empty.\n{tray}\n{quizzes}\n\nPress Play to test, then Ctrl+S.");
    }

    // ------------------------------------------------------------------ holders and lines. Also used by 1f, which makes new holders.
    public static int Dress(LabelSocketChecker labels, Transform wing)
    {
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Font); int count = 0;
        var sign = Sign(wing);
        foreach (var slot in labels.slots)
        {
            if (!slot.socket) continue;
            var at = slot.socket.transform; var back = at.Find("Tag Holder"); var edge = at.Find("Tag Holder Edge"); if (!back || !edge) continue;

            var old = back.Find("Question"); if (old) Object.DestroyImmediate(old.gameObject);
            var g = new GameObject("Question"); g.transform.SetParent(back, false); g.layer = back.gameObject.layer;
            var t = g.AddComponent<TextMeshPro>();
            t.transform.localPosition = new Vector3(0f, 0f, 0.012f);                     // just in front of the cream plate
            t.rectTransform.sizeDelta = new Vector2(0.16f, 0.074f);
            t.text = "?"; if (font) t.font = font;
            t.color = new Color(0.25f, 0.38f, 0.28f); t.alignment = TextAlignmentOptions.Center;
            t.enableAutoSizing = true; t.fontSizeMin = 0.1f; t.fontSizeMax = 1f;

            var holder = back.GetComponent<BloomTagHolder>(); if (!holder) holder = back.gameObject.AddComponent<BloomTagHolder>();
            holder.socket = slot.socket; holder.question = t; holder.line = at.GetComponent<LineRenderer>();
            var frame = new List<Renderer> { back.GetComponent<Renderer>(), edge.GetComponent<Renderer>() };
            if (sign && count == 0) frame.AddRange(sign.GetComponentsInChildren<Renderer>(true));       // the sign on the tray comes and goes with the first holder
            holder.frame = frame.ToArray();
            if (holder.line) Aim(holder.line, slot.expectedId, wing);
            EditorUtility.SetDirty(holder); count++;
        }
        return count;
    }

    static void Aim(LineRenderer line, string kind, Transform wing)
    {
        var flower = wing.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Flower_Root"); if (!flower) return;
        var from = line.transform; var ends = new List<Vector3>();
        foreach (var part in flower.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Part_" + kind))
        {
            // The ovary has seeds inside, so there only its own ball counts
            var seen = part.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.enabled && (kind != "Ovary" || r.name == "Flower_Ovary")).ToList();
            if (seen.Count == 0) continue;
            var b = seen[0].bounds; foreach (var r in seen) b.Encapsulate(r.bounds); ends.Add(b.center);
        }
        if (ends.Count == 0) return;
        Vector3 to = from.InverseTransformPoint(ends.OrderBy(p => (p - from.position).sqrMagnitude).First());

        line.useWorldSpace = false;
        if (kind == "Ovary")
        {
            // The ovary sits behind the petals: go up beside the other holders, then over the petals
            line.positionCount = 3;
            line.SetPosition(0, new Vector3(HalfWide, 0f, 0.02f));
            line.SetPosition(1, new Vector3(HalfWide + 0.04f, to.y + 0.14f, 0.02f));
            line.SetPosition(2, to);
        }
        else
        {
            float k = Mathf.Min(HalfWide / Mathf.Max(0.0001f, Mathf.Abs(to.x)), HalfTall / Mathf.Max(0.0001f, Mathf.Abs(to.y)));
            line.positionCount = 2;
            line.SetPosition(0, new Vector3(to.x * k, to.y * k, 0.02f));
            line.SetPosition(1, to);
        }
        EditorUtility.SetDirty(line);
    }

    // ------------------------------------------------------------------ the tray
    static string MoveTray(Transform wing)
    {
        var all = wing.GetComponentsInChildren<Transform>(true);
        Transform Get(string name, string parent = null) => all.FirstOrDefault(t => t.name == name && (parent == null || t.parent && t.parent.name == parent));
        var tray = Get("NameTag_Tray"); var post = Get("NameTag_TrayPost"); var flower = Get("Part_Style"); var spot = Get("Flower", "Star Places");
        if (!tray || !post || !flower) return "The tray or the flower was not found, so the tray was not moved.";

        // The player stands where the ring for the flower is. The tray comes to the front right of that place.
        Vector3 middle = flower.GetComponentInChildren<Renderer>(true).bounds.center;
        Vector3 stand = spot && spot.childCount > 0 ? spot.GetChild(0).position : new Vector3(middle.x, 0f, middle.z - 1.4f);
        Vector3 ahead = middle - stand; ahead.y = 0f;
        Quaternion turn = Quaternion.LookRotation(ahead, Vector3.up) * Quaternion.Euler(0f, 45f, 0f);
        Vector3 at = stand + turn * Vector3.forward * Reach; at.y = tray.position.y;        // the middle of the shelf
        Vector3 P(float x, float y, float z) => at + turn * new Vector3(x, y, z);
        void Put(Transform t, Vector3 p, Quaternion q) { t.SetPositionAndRotation(p, q); EditorUtility.SetDirty(t); }

        Put(tray, at, turn); tray.localScale = new Vector3(0.6f, 0.04f, 0.32f);
        Put(post, new Vector3(at.x, post.position.y, at.z), turn);

        // Two rows of three tags, the back row on a step, so the tray can be small
        var old = Get("NameTag_TrayStep"); if (old) Object.DestroyImmediate(old.gameObject);
        var step = GameObject.CreatePrimitive(PrimitiveType.Cube); step.name = "NameTag_TrayStep"; step.layer = tray.gameObject.layer;
        step.transform.SetParent(tray.parent, false); Put(step.transform, P(0f, 0.06f, 0.09f), turn); step.transform.localScale = new Vector3(0.6f, 0.08f, 0.14f);
        step.GetComponent<Renderer>().sharedMaterial = tray.GetComponent<Renderer>().sharedMaterial;
        string[] order = { "Petal", "Anther", "Filament", "Stigma", "Style", "Ovary" };
        foreach (var tag in wing.GetComponentsInChildren<NameTag>(true))
        {
            int i = System.Array.IndexOf(order, tag.tagId); if (i < 0) continue;
            bool back = i < 3; Put(tag.transform, P((i % 3 - 1) * 0.19f, back ? 0.135f : 0.055f, back ? 0.09f : -0.08f), turn);
        }

        // The sign leans against the front of the tray, below the tags
        var sign = Sign(wing);
        if (sign) Put(sign.transform, P(0f, -0.1f, -0.245f), turn * Quaternion.Euler(30f, 0f, 0f));

        // The star hangs above the tray, the ring lies at the same place as for the flower
        var star = Get("Name tags", "Star Places");
        if (star) { Put(star, P(0f, 0.5f, 0.05f), star.rotation); if (star.childCount > 0) Put(star.GetChild(0), new Vector3(stand.x, star.GetChild(0).position.y, stand.z), star.GetChild(0).rotation); }
        return "The tray stands next to the big flower. Tags and holders can be reached from one place.";
    }

    static TextMeshPro Sign(Transform wing) => wing.GetComponentsInChildren<TextMeshPro>(true).FirstOrDefault(t => t.text.StartsWith("Drag each name tag"));

    // ------------------------------------------------------------------ quizzes and fruit
    static string Quizzes()
    {
        var level = Object.FindFirstObjectByType<BloomLevel>(FindObjectsInactive.Include);
        if (!level || !level.firstQuiz || !level.quiz) return "The quizzes were not found, so their questions were not changed.";
        level.firstQuiz.questions = BloomQuiz.First; level.quiz.questions = BloomQuiz.Final;
        EditorUtility.SetDirty(level.firstQuiz); EditorUtility.SetDirty(level.quiz);
        return "The First Quiz and the Final Quiz have different questions.";
    }

    static void SeatSeeds(Transform wing)
    {
        var all = wing.GetComponentsInChildren<Transform>(true);
        var seeds = all.FirstOrDefault(t => t.name == "Fruit_Seeds"); if (!seeds) return;
        var ball = seeds.parent.Find("Flower_Ovary"); if (!ball) return;
        var b = ball.GetComponent<Renderer>().bounds; int i = 0;
        foreach (Transform s in seeds)
        {
            float a = i * Mathf.PI * 2f / seeds.childCount, up = i % 2 == 0 ? 0.35f : -0.3f; i++;
            Vector3 d = new Vector3(Mathf.Cos(a), up, Mathf.Sin(a)).normalized;
            s.SetPositionAndRotation(b.center + Vector3.Scale(d, b.extents) * 0.96f, Quaternion.LookRotation(d, Vector3.up));
            s.localScale = new Vector3(0.012f, 0.02f, 0.008f);                          // flat against the fruit, like on a strawberry
            EditorUtility.SetDirty(s);
        }
    }

    static void Say(string text) => EditorUtility.DisplayDialog("Bloom Lab", text, "OK");
}

#if UNITY_EDITOR
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Chlorova > Report > ... (Edit mode, nothing is saved): shows a screen with sample content in front of the
// Scene view camera so it can be screenshotted for the report without entering Play mode.
// Use "Hide Previews" (or just don't save) afterwards.
public static class ReportPreviews
{
    static Color Ink = new Color32(0x2B, 0x1B, 0x12, 255), Moss = new Color32(0x3F, 0x61, 0x48, 255);

    static void Front(Transform t, float metres)
    {
        var sv = SceneView.lastActiveSceneView;
        if (!sv) return;
        var cam = sv.camera.transform;
        t.position = cam.position + cam.forward * metres;
        t.rotation = Quaternion.LookRotation(cam.forward, cam.up);
    }

    static T Find<T>() where T : Component => Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();

    [MenuItem("Chlorova/Report/Preview Wing A Complete Screen")]
    static void WingDone()
    {
        var s = Find<WingCompleteScreen>(); if (!s) return;
        s.panel.SetActive(true); Front(s.panel.transform, 1.6f);
        s.titleText.text = "Wing A complete!";
        s.detailText.text = "Photosynthesis Lab  ·  quiz score 9";
        string[] names = { "Wing A · Photosynthesis Lab", "Wing B · Flower & Pollination", "Wing C · Seed & Growth Nursery" };
        for (int i = 0; i < 3; i++) { s.rowChecks[i].sprite = i == 0 ? s.checkOn : s.checkOff; s.rowLabels[i].text = names[i]; s.rowLabels[i].color = i == 0 ? Moss : Ink; }
        s.footerText.text = "1 of 3 wings done. Pick your next wing!";
        Look(s.panel.transform);
    }

    [MenuItem("Chlorova/Report/Preview Congratulations")]
    static void Congrats()
    {
        var p = Find<CompletionPopup>(); if (!p) return;
        p.panel.SetActive(true); Front(p.panel.transform, 1.8f);
        p.titleText.text = p.title;
        p.detailText.text = "You finished all three wings:\n<color=#3B6D11>Completed</color>  Photosynthesis Lab  (quiz 9)\n<color=#3B6D11>Completed</color>  Flower & Pollination  (quiz 7)\n<color=#3B6D11>Completed</color>  Seed & Growth Nursery  (quiz 8)";
        Look(p.panel.transform);
    }

    [MenuItem("Chlorova/Report/Preview Closed Gate (Wing A)")]
    static void Gate()
    {
        var g = Object.FindObjectsByType<WingGate>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(x => x.wingId == "A"); if (!g) return;
        g.barrier.SetActive(true); if (g.signText) g.signText.text = g.closedMessage;
        var sv = SceneView.lastActiveSceneView;
        // from inside the wing, looking back at the doorway
        if (sv) { sv.LookAtDirect(g.transform.position + Vector3.up * 1.6f, Quaternion.LookRotation(g.transform.forward), 3.5f); sv.Repaint(); }
    }

    // quiz board states
    [MenuItem("Chlorova/Report/Preview Quiz - Hint after wrong answer")]
    static void QuizHint() => Quiz(1);
    [MenuItem("Chlorova/Report/Preview Quiz - Result board")]
    static void QuizEnd() => Quiz(2);
    [MenuItem("Chlorova/Report/Preview Quiz - Question")]
    static void QuizQ() => Quiz(0);

    static void Quiz(int state)
    {
        var q = Find<QuizManager>(); if (!q || q.rounds == null || q.rounds.Length == 0) return;
        q.gameObject.SetActive(true);
        var r = q.rounds[0]; var qu = r.questions[0];
        q.questionText.text = state == 2 ? r.endTitle : qu.question;
        for (int i = 0; i < q.answerButtons.Length; i++)
        {
            var b = q.answerButtons[i]; b.gameObject.SetActive(state != 2);
            b.GetComponentInChildren<TMP_Text>().text = "ABC"[i] + ". " + qu.answers[i];
            var img = (Image)b.targetGraphic;
            img.sprite = state == 1 && i == 0 ? q.wrongSprite : q.normalSprite;
        }
        if (q.hintRow) q.hintRow.SetActive(state != 2);
        if (q.badge) q.badge.SetActive(state != 2);
        if (q.progressText) q.progressText.text = "1 / " + r.questions.Length;
        if (q.hintTag) q.hintTag.SetActive(state == 1);
        if (q.rightTag) q.rightTag.SetActive(false);
        q.feedbackText.text = state == 1 ? qu.hint : "";
        if (q.endBoard)
        {
            q.endBoard.SetActive(state == 2);
            if (state == 2)
            {
                q.endLabel.text = r.endText; q.endScore.text = "2 / " + r.questions.Length;
                for (int i = 0; i < q.endTicks.Length; i++) { q.endTicks[i].gameObject.SetActive(i < r.questions.Length); q.endTicks[i].sprite = i == 1 ? q.tickOff : q.tickOn; }
            }
        }
        Look(q.transform);
    }

    static void Look(Transform t)
    {
        Canvas.ForceUpdateCanvases();
        var sv = SceneView.lastActiveSceneView; if (!sv) return;
        var rt = t as RectTransform;
        float size = rt ? Mathf.Max(rt.rect.width * rt.lossyScale.x, rt.rect.height * rt.lossyScale.y) : 1.5f;
        sv.LookAtDirect(t.position, Quaternion.LookRotation(t.forward, Vector3.up), size * 0.62f);
        sv.Repaint();
    }

    // renders every screen to DriveUpload/ReportShots/*.png (edit mode, small camera, no Play mode)
    [MenuItem("Chlorova/Report/Snapshot All Screens")]
    static void All()
    {
        if (Application.isPlaying) return;
        QuizQ(); Shot(Find<QuizManager>().transform, "quiz_1_question");
        QuizHint(); Shot(Find<QuizManager>().transform, "quiz_2_hint");
        QuizEnd(); Shot(Find<QuizManager>().transform, "quiz_3_result");
        QuizQ();
        WingDone(); Shot(Find<WingCompleteScreen>().panel.transform, "hub_1_wing_complete");
        Find<WingCompleteScreen>().panel.SetActive(false);
        Congrats(); Shot(Find<CompletionPopup>().panel.transform, "hub_2_congratulations");
        foreach (var v in Object.FindObjectsByType<TaskBoardView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (!v.GetComponent<HandBoardToggle>()) Shot(v.transform, "taskboard_level1");
        Hide();
        Debug.Log("[Report] Screens saved to DriveUpload/ReportShots");
    }

    static void Shot(Transform t, string name)
    {
        var r = t as RectTransform; if (!r) return;
        bool on = r.gameObject.activeSelf; r.gameObject.SetActive(true);
        Canvas.ForceUpdateCanvases();
        var c = new Vector3[4]; r.GetWorldCorners(c);
        var center = (c[0] + c[2]) / 2; float h = (c[1] - c[0]).magnitude, w = (c[3] - c[0]).magnitude;
        int pw = 1400, ph = Mathf.Max(200, Mathf.RoundToInt(pw * h / w));
        var go = new GameObject("_Snap") { hideFlags = HideFlags.HideAndDontSave };
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = h * 0.52f; cam.aspect = (float)pw / ph;
        cam.nearClipPlane = 0.01f; cam.farClipPlane = 0.6f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.94f, .92f, .86f);
        go.transform.position = center - r.forward * 0.3f; go.transform.rotation = Quaternion.LookRotation(r.forward, r.up);
        var rt = new RenderTexture(pw, ph, 24); cam.targetTexture = rt;
        var req = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = rt };
        if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(cam, req)) UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, req); else cam.Render();
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(pw, ph, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, pw, ph), 0, 0); tex.Apply();
        RenderTexture.active = prev;
        var dir = System.IO.Path.Combine(Application.dataPath, "../DriveUpload/ReportShots"); System.IO.Directory.CreateDirectory(dir);
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(tex); cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(go);
        r.gameObject.SetActive(on);
    }

    // a view from every Wing A station, as the player sees it on arrival, plus close-ups
    [MenuItem("Chlorova/Report/Snapshot Stations")]
    static void Stations()
    {
        if (Application.isPlaying) return;
        var guide = Find<WingAGuide>();
        if (guide)
        {
            var spots = guide.spots.ToList(); if (guide.quiz != null) spots.Add(guide.quiz);
            foreach (var sp in spots)
            {
                if (sp == null || !sp.stand) continue;
                var a = sp.stand;
                var fwd = sp.marker.position - a.position; fwd.y = 0; if (fwd.sqrMagnitude < 0.01f) fwd = a.forward; fwd.Normalize();
                View(a.position + Vector3.up * 1.6f - fwd * 0.6f, Quaternion.LookRotation(Quaternion.AngleAxis(14f, Vector3.Cross(Vector3.up, fwd)) * fwd), 70f, "station_" + sp.taskId);
            }
        }
        var f = GameObject.Find("Light Filters");
        if (f)
        {
            var lamp = Find<LampBubbles>();
            var target = lamp ? (f.transform.position + lamp.lampHead.position) * 0.5f : f.transform.position;
            var from = f.transform.position - f.transform.forward * 0.9f + Vector3.up * 0.7f;
            View(from, Quaternion.LookRotation(target - from), 55f, "closeup_filters");
        }
        Debug.Log("[Report] Station views saved to DriveUpload/ReportShots");
    }

    [MenuItem("Chlorova/Report/Top View of Wing A Entrance")]
    static void TopEntrance() => Top(new Vector3(0f, 2.3f, 6f), 6f, "top_entrance");
    [MenuItem("Chlorova/Report/Top View of Wing A")]
    static void TopWing() => Top(new Vector3(0f, 2.3f, 15.5f), 12f, "top_winga");

    static void Top(Vector3 at, float half, string file)
    {
        int pw = 1600, ph = 1600;
        var go = new GameObject("_Top") { hideFlags = HideFlags.HideAndDontSave };
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = half; cam.nearClipPlane = 0.01f; cam.farClipPlane = 4f; cam.aspect = 1f;
        go.transform.SetPositionAndRotation(at, Quaternion.Euler(90f, 0f, 0f));
        var rt = new RenderTexture(pw, ph, 24); cam.targetTexture = rt;
        var req = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = rt };
        if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(cam, req)) UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, req); else cam.Render();
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(pw, ph, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, pw, ph), 0, 0); tex.Apply();
        RenderTexture.active = prev;
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath, "../DriveUpload/" + file + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(tex); cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(go);
    }

    static void View(Vector3 pos, Quaternion rot, float fov, string name)
    {
        int pw = 1600, ph = 900;
        var go = new GameObject("_View") { hideFlags = HideFlags.HideAndDontSave };
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = fov; cam.nearClipPlane = 0.05f; cam.farClipPlane = 120f; cam.aspect = (float)pw / ph;
        go.transform.SetPositionAndRotation(pos, rot);
        var rt = new RenderTexture(pw, ph, 24); cam.targetTexture = rt;
        var req = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = rt };
        if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(cam, req)) UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, req); else cam.Render();
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(pw, ph, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, pw, ph), 0, 0); tex.Apply();
        RenderTexture.active = prev;
        var dir = System.IO.Path.Combine(Application.dataPath, "../DriveUpload/ReportShots"); System.IO.Directory.CreateDirectory(dir);
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(tex); cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(go);
    }

    [MenuItem("Chlorova/Report/Hide Previews")]
    static void Hide()
    {
        var s = Find<WingCompleteScreen>(); if (s && s.panel) s.panel.SetActive(false);
        var p = Find<CompletionPopup>(); if (p && p.panel) p.panel.SetActive(false);
        foreach (var g in Object.FindObjectsByType<WingGate>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { if (g.barrier) g.barrier.SetActive(false); if (g.signText) g.signText.text = ""; }
    }
}
#endif

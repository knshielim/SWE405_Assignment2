#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

// Menus: Chlorova > Create Task Board (wall) and Chlorova > Create Hand Task Board (left controller)
// If an old TaskBoard_Canvas is selected, the new board replaces it in the same spot.
// Otherwise the board appears 2 m in front of the Scene view camera.
public static class BuildTaskBoard
{
    static readonly Color Green = Hex("3B6D11");
    static readonly Color LightGreen = Hex("C0DD97");
    static readonly Color Cream = Hex("F4F1E6");
    static readonly Color Track = Hex("DDD8C4");
    static readonly Color Grey = Hex("5E5E5E");
    static readonly Color Dark = Hex("2C2C2C");

    const float W = 800, RowsTop = 240;

    [MenuItem("Chlorova/Create Task Board")]
    public static void Create() { Build(false); }

    // A small copy of the board that sits above the left controller (like a wrist tablet).
    // Select the controller object first, or it searches for one with "Left" in its name.
    [MenuItem("Chlorova/Create Hand Task Board")]
    public static void CreateHand() { Build(true); }

    static void Build(bool hand)
    {
        var round = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        var tick = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd");

        var tracker = Object.FindFirstObjectByType<TaskTracker>();
        if (tracker != null) SetDefaultTasks(tracker);
        var tasks = tracker != null ? tracker.tasks : TaskTracker.DefaultTasks();
        float RowH = tasks.Count > 8 ? 50f : 58f;               // tighter rows for longer lists
        float labelSize = tasks.Count > 8 ? 29f : 32f;
        float H = RowsTop + tasks.Count * RowH + 90f;

        Transform handParent = null;
        if (hand)
        {
            handParent = FindLeftController();
            if (handParent == null)
            {
                EditorUtility.DisplayDialog("Hand task board",
                    "Couldn't find the left controller. Select the Left Controller (inside XR Origin) in the Hierarchy and run the menu again.", "OK");
                return;
            }
        }

        // Canvas
        string canvasName = hand ? "HandTaskBoard_Canvas" : "TaskBoard_Canvas";
        var canvasGO = hand
            ? new GameObject(canvasName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup))
            : new GameObject(canvasName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(TrackedDeviceGraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Create Task Board");
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = Camera.main;
        var rt = (RectTransform)canvasGO.transform;
        rt.sizeDelta = new Vector2(W, H);

        if (hand)
        {
            // Replace an older hand board on this controller
            var old = handParent.Find(canvasName);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            rt.SetParent(handParent, false);
            rt.localScale = Vector3.one * 0.00028f;              // about 22 cm wide
            rt.localPosition = new Vector3(0f, 0.12f, 0.06f);    // just above and in front of the controller
            rt.localRotation = Quaternion.Euler(35f, 0f, 0f);    // tilted back towards the eyes
        }
        else
        {
            rt.localScale = Vector3.one * 0.0015f;
            PlaceBoard(rt);
        }

        // Frame
        var border = Stretch(MakeImage("Board_Border", rt, round, Green), 0);
        var bg = Stretch(MakeImage("Board_Background", border, round, Cream), 12);

        // Header band
        var header = MakeImage("Header", bg, null, Green);
        TopBand(header, 0, 120, 0);
        var title = MakeText("Title", header, "Wing A \u00B7 Photosynthesis Lab", 46, FontStyles.Bold, Color.white);
        TopBand(title.rectTransform, 18, 56, 28);
        var sub = MakeText("Subtitle", header, "Complete every task to unlock the quiz", 26, FontStyles.Normal, LightGreen);
        TopBand(sub.rectTransform, 74, 34, 28);

        // Progress
        var progLabel = MakeText("ProgressLabel", bg, "Progress", 26, FontStyles.Bold, Grey);
        TopBand(progLabel.rectTransform, 140, 36, 28);
        var progText = MakeText("ProgressText", bg, "0 / " + tasks.Count, 28, FontStyles.Bold, Green);
        TopBand(progText.rectTransform, 140, 36, 28);
        progText.alignment = TextAlignmentOptions.MidlineRight;

        var trackRT = MakeImage("ProgressTrack", bg, round, Track);
        TopBand(trackRT, 184, 16, 28);
        var fill = MakeImage("ProgressFill", trackRT, round, Green);
        fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(0f, 1f);
        fill.offsetMin = Vector2.zero; fill.offsetMax = Vector2.zero;

        // Task rows
        var rows = new List<TaskBoardView.Row>();
        for (int i = 0; i < tasks.Count; i++)
        {
            var row = new GameObject("Row_" + tasks[i].id, typeof(RectTransform));
            var rowRT = (RectTransform)row.transform;
            rowRT.SetParent(bg, false);
            TopBand(rowRT, RowsTop + i * RowH, RowH, 28);

            var box = MakeImage("Box", rowRT, round, Green);
            box.anchorMin = box.anchorMax = new Vector2(0, 0.5f);
            box.pivot = new Vector2(0, 0.5f);
            box.sizeDelta = new Vector2(RowH - 18, RowH - 18);
            box.anchoredPosition = Vector2.zero;
            var inner = Stretch(MakeImage("Inner", box, round, Color.white), 4);
            var check = Stretch(MakeImage("Check", inner, tick, Green), 2).GetComponent<Image>();
            check.type = Image.Type.Simple;
            check.preserveAspect = true;
            check.enabled = false;

            var label = MakeText("Label", rowRT, tasks[i].label, labelSize, FontStyles.Normal, Dark);
            var lrt = label.rectTransform;
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(RowH, 0); lrt.offsetMax = Vector2.zero;
            label.alignment = TextAlignmentOptions.MidlineLeft;

            rows.Add(new TaskBoardView.Row { id = tasks[i].id, label = label, check = check });
        }

        // Footer hint
        var line = MakeImage("FooterLine", bg, null, Track);
        BottomBand(line, 62, 2);
        var hint = MakeText("Hint", bg, "Point at anything that glows and pull the trigger", 24, FontStyles.Italic, Grey);
        BottomBand(hint.rectTransform, 14, 44);
        hint.alignment = TextAlignmentOptions.Center;

        // The hand board is only for reading: nothing on it should catch the controller ray
        if (hand)
            foreach (var g in canvasGO.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;

        // This board's view, updated by TaskTracker
        var view = canvasGO.AddComponent<TaskBoardView>();
        view.rows = rows;
        view.progressText = progText;
        view.progressFill = fill;
        if (hand) canvasGO.AddComponent<HandBoardToggle>();

        if (tracker != null)
        {
            Undo.RecordObject(tracker, "Link task board");
            tracker.checklistText = null;
            EditorUtility.SetDirty(tracker);
            Debug.Log((hand ? "Hand task board" : "Task board") + " created. TaskTracker on " + tracker.name + " will update it.");
        }
        else
        {
            Debug.LogWarning("Board created, but no TaskTracker is in the scene yet. Add one; it will find this board automatically.");
        }

        Selection.activeGameObject = canvasGO;
    }

    static Transform FindLeftController()
    {
        var sel = Selection.activeTransform;
        if (sel != null && !sel.name.Contains("TaskBoard")) return sel;
        Transform controller = null, hand = null;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            string n = t.name.ToLower();
            if (n == "left controller") return t;                                // the VR template's name
            if (!n.Contains("left")) continue;
            if (controller == null && n.Contains("controller") && !n.Contains("stabilized")) controller = t;
            if (hand == null && n.Contains("hand")) hand = t;
        }
        return controller != null ? controller : hand;
    }

    // Replace a selected old board in place, else put it in front of the Scene view
    static void PlaceBoard(RectTransform rt)
    {
        var old = Selection.activeGameObject;
        if (old != null && old.name == "TaskBoard_Canvas" && old != rt.gameObject)
        {
            rt.SetParent(old.transform.parent, false);
            rt.localPosition = old.transform.localPosition;
            rt.localRotation = old.transform.localRotation;
            rt.localScale = old.transform.localScale;
            rt.SetSiblingIndex(old.transform.GetSiblingIndex());
            Undo.DestroyObjectImmediate(old);
            return;
        }
        var sv = SceneView.lastActiveSceneView;
        if (sv == null) return;
        var cam = sv.camera.transform;
        var fwd = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
        var pos = cam.position + fwd * 2f;
        pos.y = 1.5f;
        rt.position = pos;
        rt.rotation = Quaternion.LookRotation(fwd) * Quaternion.Euler(10f, 0f, 0f);
    }

    static void SetDefaultTasks(TaskTracker tracker)
    {
        var fresh = TaskTracker.DefaultTasks();   // the default list in TaskTracker.cs
        bool same = tracker.tasks.Count == fresh.Count;
        for (int i = 0; same && i < fresh.Count; i++) same = tracker.tasks[i].id == fresh[i].id;
        if (same) return;
        Undo.RecordObject(tracker, "Update task list");
        tracker.tasks = fresh;
    }

    static RectTransform MakeImage(string name, Transform parent, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 0.3f;
        }
        return r;
    }

    static RectTransform Stretch(RectTransform r, float inset)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(inset, inset);
        r.offsetMax = new Vector2(-inset, -inset);
        return r;
    }

    // Full-width band measured from the top: y = distance from top, h = height, pad = side padding
    static void TopBand(RectTransform r, float y, float h, float pad)
    {
        r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1);
        r.pivot = new Vector2(0.5f, 1);
        r.sizeDelta = new Vector2(-2 * pad, h);
        r.anchoredPosition = new Vector2(0, -y);
    }

    static void BottomBand(RectTransform r, float y, float h)
    {
        r.anchorMin = new Vector2(0, 0); r.anchorMax = new Vector2(1, 0);
        r.pivot = new Vector2(0.5f, 0);
        r.sizeDelta = new Vector2(-56, h);
        r.anchoredPosition = new Vector2(0, y);
    }

    static TextMeshProUGUI MakeText(string name, Transform parent, string text, float size, FontStyles style, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.fontStyle = style;
        t.color = color;
        t.alignment = TextAlignmentOptions.MidlineLeft;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Ellipsis;
        return t;
    }

    static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out var c);
        return c;
    }
}
#endif

#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

// Menu: Chlorova > Create Quiz Board
// Builds the Wing A quiz board 2 m in front of the Scene view (centre 1.4 m high), in the same style
// as the task board, with QuizManager filled in. It also:
//  - hooks TaskTracker > On All Tasks Done -> show the quiz,
//  - hooks QuizManager > On Passed -> DoorGate.Open (if a DoorGate is in the scene),
//  - hides the board until then.
public static class BuildQuizBoard
{
    static readonly Color Green = Hex("3B6D11"), LightGreen = Hex("C0DD97"), Cream = Hex("F4F1E6"), Grey = Hex("5E5E5E"), Dark = Hex("2C2C2C");

    [MenuItem("Chlorova/Create Quiz Board")]
    static void Create()
    {
        var round = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        var old = GameObject.Find("Quiz_Canvas");
        var canvasGO = new GameObject("Quiz_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(TrackedDeviceGraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Create quiz board");
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = Camera.main;
        var rt = (RectTransform)canvasGO.transform;
        rt.sizeDelta = new Vector2(800, 600);
        rt.localScale = Vector3.one * 0.002f;

        if (old)
        {
            rt.SetParent(old.transform.parent, false);
            rt.position = old.transform.position; rt.rotation = old.transform.rotation;
            Undo.DestroyObjectImmediate(old);
        }
        else if (SceneView.lastActiveSceneView)
        {
            var cam = SceneView.lastActiveSceneView.camera.transform;
            var fwd = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
            var p = cam.position + fwd * 2f; p.y = 1.4f;
            rt.position = p;
            rt.rotation = Quaternion.LookRotation(fwd);
        }

        // Frame
        var border = Stretch(Img("Board_Border", rt, round, Green), 0);
        var bg = Stretch(Img("Board_Background", border, round, Cream), 12);

        // Header
        var header = Img("Header", bg, null, Green);
        Top(header, 0, 90, 0);
        var title = Txt("Title", header, "Wing A Quiz", 42, FontStyles.Bold, Color.white, TextAlignmentOptions.MidlineLeft);
        Top(title.rectTransform, 12, 66, 28);
        var progress = Txt("ProgressText", header, "Question 1 of 5", 24, FontStyles.Normal, LightGreen, TextAlignmentOptions.MidlineRight);
        Top(progress.rectTransform, 12, 66, 28);

        // Question
        var question = Txt("QuestionText", bg, "Question text", 36, FontStyles.Bold, Dark, TextAlignmentOptions.Center);
        Top(question.rectTransform, 105, 110, 36);
        question.textWrappingMode = TextWrappingModes.Normal;

        // Answers
        var answersGO = new GameObject("Answers", typeof(RectTransform), typeof(VerticalLayoutGroup));
        var answers = (RectTransform)answersGO.transform;
        answers.SetParent(bg, false);
        Top(answers, 225, 280, 90);
        var vlg = answersGO.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 16; vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;

        var buttons = new Button[3];
        for (int i = 0; i < 3; i++) buttons[i] = MakeButton("Answer_" + (i + 1), answers, round);

        // Feedback
        var feedback = Txt("FeedbackText", bg, "", 28, FontStyles.Bold, Green, TextAlignmentOptions.Center);
        var fr = feedback.rectTransform;
        fr.anchorMin = new Vector2(0, 0); fr.anchorMax = new Vector2(1, 0); fr.pivot = new Vector2(0.5f, 0);
        fr.sizeDelta = new Vector2(-60, 60); fr.anchoredPosition = new Vector2(0, 16);

        // Logic
        var quiz = canvasGO.AddComponent<QuizManager>();
        quiz.questionText = question; quiz.progressText = progress; quiz.feedbackText = feedback;
        quiz.answerButtons = buttons;
        quiz.sfx = canvasGO.AddComponent<AudioSource>();
        quiz.sfx.playOnAwake = false;

        // Door
        var door = Object.FindFirstObjectByType<DoorGate>(FindObjectsInactive.Include);
        if (door) UnityEventTools.AddVoidPersistentListener(quiz.onPassed, door.Open);

        // Show when all tasks are done
        var tracker = Object.FindFirstObjectByType<TaskTracker>(FindObjectsInactive.Include);
        if (tracker)
        {
            Undo.RecordObject(tracker, "Link quiz");
            UnityEventTools.AddBoolPersistentListener(tracker.onAllTasksDone, canvasGO.SetActive, true);
            EditorUtility.SetDirty(tracker);
        }

        canvasGO.SetActive(false);
        Selection.activeGameObject = canvasGO;
        Debug.Log("Quiz board created (hidden until all tasks are done)." +
                  (door ? " Linked to DoorGate on " + door.name + "." : " No DoorGate found: add one to the Wing B door and link On Passed > DoorGate.Open.") +
                  (tracker ? "" : " No TaskTracker found: link On All Tasks Done > Quiz_Canvas.SetActive(true) yourself."));
    }

    static Button MakeButton(string name, Transform parent, Sprite sprite)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite; img.type = Image.Type.Sliced; img.color = Color.white;
        go.GetComponent<LayoutElement>().preferredHeight = 80;

        var b = go.GetComponent<Button>();
        var cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = LightGreen;
        cb.pressedColor = Green;
        cb.selectedColor = Color.white;
        cb.disabledColor = Color.white;
        b.colors = cb;

        var t = Txt("Text", go.transform, "Answer", 30, FontStyles.Normal, Dark, TextAlignmentOptions.Center);
        var r = t.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(16, 0); r.offsetMax = new Vector2(-16, 0);
        t.textWrappingMode = TextWrappingModes.Normal;
        return b;
    }

    static RectTransform Img(string name, Transform parent, Sprite sprite, Color c)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var r = (RectTransform)go.transform; r.SetParent(parent, false);
        var img = go.GetComponent<Image>(); img.color = c; img.raycastTarget = false;
        if (sprite) { img.sprite = sprite; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 0.3f; }
        return r;
    }

    static TextMeshProUGUI Txt(string name, Transform parent, string text, float size, FontStyles style, Color c, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        t.text = text; t.fontSize = size; t.fontStyle = style; t.color = c; t.alignment = align; t.raycastTarget = false;
        return t;
    }

    static RectTransform Stretch(RectTransform r, float inset)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(inset, inset); r.offsetMax = new Vector2(-inset, -inset);
        return r;
    }

    static void Top(RectTransform r, float y, float h, float pad)
    {
        r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1); r.pivot = new Vector2(0.5f, 1);
        r.sizeDelta = new Vector2(-2 * pad, h); r.anchoredPosition = new Vector2(0, -y);
    }

    static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
}
#endif

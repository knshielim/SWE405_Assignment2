using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Fades the player's view to black and back. Creates itself in front of the camera the first time it's used.
// Use: yield return ScreenFader.FadeOut(0.5f);  ...  yield return ScreenFader.FadeIn(0.5f);
public class ScreenFader : MonoBehaviour
{
    static ScreenFader instance;
    CanvasGroup group;

    static ScreenFader Get()
    {
        if (instance) return instance;
        var cam = Camera.main;
        if (!cam) return null;

        var go = new GameObject("ScreenFader", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
        go.transform.SetParent(cam.transform, false);
        go.transform.localPosition = new Vector3(0, 0, Mathf.Max(cam.nearClipPlane * 1.5f, 0.03f));
        go.transform.localScale = Vector3.one * 0.001f;
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 32000;
        ((RectTransform)go.transform).sizeDelta = new Vector2(1000, 1000);

        var img = new GameObject("Black", typeof(RectTransform), typeof(Image));
        img.transform.SetParent(go.transform, false);
        var rt = (RectTransform)img.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        var image = img.GetComponent<Image>();
        image.color = Color.black;
        image.raycastTarget = false;

        instance = go.AddComponent<ScreenFader>();
        instance.group = go.GetComponent<CanvasGroup>();
        instance.group.alpha = 0f;
        instance.group.blocksRaycasts = false;
        return instance;
    }

    public static IEnumerator FadeOut(float time) { var f = Get(); if (f) yield return f.Fade(1f, time); }
    public static IEnumerator FadeIn(float time) { var f = Get(); if (f) yield return f.Fade(0f, time); }

    IEnumerator Fade(float target, float time)
    {
        float start = group.alpha;
        for (float t = 0; t < time; t += Time.deltaTime)
        {
            group.alpha = Mathf.Lerp(start, target, t / time);
            yield return null;
        }
        group.alpha = target;
    }
}

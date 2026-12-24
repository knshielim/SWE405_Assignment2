using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Takes report photos of Wing C from many different camera angles, without touching the scene.
/// The list of shots is read from Paper_WingC/Foto/shots.txt, one per line:
/// folder/name | camera x y z | look-at x y z | field of view | roll
/// Positions are in the local space of the WingC object (door at z = -10, back wall at z = 10).
/// </summary>
public static class WingCPhotos
{
    /// <summary>Report photos stay outside the project, so they are never pushed to GitHub.</summary>
    public const string Out = "../../Paper_WingC/Foto/";
    const string ShotList = Out + "shots.txt";

    [MenuItem("Chlorova/Wing C/Take Photos")]
    static void Take()
    {
        var wing = FindWing();
        if (wing == null || !File.Exists(ShotList)) { Debug.LogError("[Wing C] Photos: WingC or shots.txt not found."); return; }

        var go = new GameObject("Photo Camera") { hideFlags = HideFlags.HideAndDontSave };
        var cam = go.AddComponent<Camera>();
        cam.nearClipPlane = 0.03f;
        cam.farClipPlane = 300f;
        cam.allowHDR = true;
        var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        int n = 0;
        var rig = EditorSceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.activeSelf && g.GetComponent<Unity.XR.CoreUtils.XROrigin>());
        if (rig) rig.SetActive(false); // keep the controllers out of the pictures
        try
        {
            foreach (var raw in File.ReadAllLines(ShotList))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                var p = line.Split('|').Select(s => s.Trim()).ToArray();
                Vector3 pos = wing.TransformPoint(Vec(p[1])), look = wing.TransformPoint(Vec(p[2]));
                float roll = p.Length > 4 ? F(p[4]) : 0f;
                go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos) * Quaternion.Euler(0, 0, roll));
                cam.fieldOfView = p.Length > 3 ? F(p[3]) : 60f;
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                tex.Apply();
                var file = Out + p[0] + ".jpg";
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllBytes(file, tex.EncodeToJPG(92));
                n++;
            }
        }
        finally
        {
            if (rig) rig.SetActive(true);
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }
        Debug.Log($"[Wing C] Photos taken: {n}");
    }

    /// <summary>One photo from code, used by the play test.</summary>
    public static void Shoot(string name, Vector3 from, Vector3 lookAt, float fov)
    {
        var wing = FindWing();
        var go = new GameObject("Photo Camera") { hideFlags = HideFlags.HideAndDontSave };
        var cam = go.AddComponent<Camera>(); cam.nearClipPlane = 0.03f; cam.farClipPlane = 300f; cam.fieldOfView = fov; cam.stereoTargetEye = StereoTargetEyeMask.None; cam.enabled = false; if (Application.isPlaying) cam.cullingMask = Camera.main.cullingMask;
        go.transform.position = wing.TransformPoint(from); go.transform.LookAt(wing.TransformPoint(lookAt));
        var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply(); RenderTexture.active = null; cam.targetTexture = null;
        var file = (name.StartsWith("DIAG/") ? "../Backup/diag/" + name.Substring(5) : Out + name) + ".jpg"; Directory.CreateDirectory(Path.GetDirectoryName(file)); File.WriteAllBytes(file, tex.EncodeToJPG(92));
        Object.DestroyImmediate(go); Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
    }

    [MenuItem("Chlorova/Wing C/Write Object List")]
    static void Dump()
    {
        var wing = FindWing();
        var sb = new StringBuilder();
        foreach (Transform c in wing) Walk(c, wing, 0, sb);
        sb.AppendLine("--- LIGHTS / VOLUMES");
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            sb.AppendLine($"{PathOf(l.transform)} {l.type} mode {l.lightmapBakeType} int {l.intensity} range {l.range} col {ColorUtility.ToHtmlStringRGB(l.color)} shadows {l.shadows} active {l.isActiveAndEnabled} rot {l.transform.eulerAngles}");
        foreach (var v in Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            sb.AppendLine($"VOLUME {PathOf(v.transform)} global {v.isGlobal} {(v.sharedProfile ? v.sharedProfile.name : "-")}");
        sb.AppendLine($"fog {RenderSettings.fog} {RenderSettings.fogMode} {RenderSettings.fogDensity} {RenderSettings.fogColor} ambient {RenderSettings.ambientMode} {RenderSettings.ambientIntensity} {RenderSettings.ambientLight} sky {(RenderSettings.skybox ? RenderSettings.skybox.name : "-")} lightmaps {LightmapSettings.lightmaps.Length}");
        sb.AppendLine("--- SCENE ROOTS");
        foreach (var r in EditorSceneManager.GetActiveScene().GetRootGameObjects()) sb.AppendLine($"{r.name} {r.transform.position} children {r.transform.childCount}");
        File.WriteAllText("Temp/wingc_objects.txt", sb.ToString());
        Debug.Log("[Wing C] Object list written.");
    }

    static void Walk(Transform t, Transform wing, int depth, StringBuilder sb)
    {
        var rs = t.GetComponentsInChildren<Renderer>();
        string b = "";
        if (rs.Length > 0)
        {
            var bounds = new Bounds(wing.InverseTransformPoint(rs[0].bounds.center), Vector3.zero);
            foreach (var r in rs)
            {
                bounds.Encapsulate(wing.InverseTransformPoint(r.bounds.min));
                bounds.Encapsulate(wing.InverseTransformPoint(r.bounds.max));
            }
            b = $"[{bounds.min.x:F2} {bounds.min.y:F2} {bounds.min.z:F2}]..[{bounds.max.x:F2} {bounds.max.y:F2} {bounds.max.z:F2}]";
        }
        var own = t.GetComponent<Renderer>();
        string mats = own ? " mat " + string.Join(",", own.sharedMaterials.Select(m => m ? m.name : "none")) : "";
        sb.AppendLine($"{new string(' ', depth * 2)}{t.name} {(t.gameObject.activeSelf ? "" : "(off) ")}{b} r{rs.Length}{mats}");
        if (depth < 4 && t.childCount < 60) foreach (Transform c in t) Walk(c, wing, depth + 1, sb);
    }

    public static Transform FindWing()
    {
        var root = EditorSceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(r => r.name == "WingC");
        return root ? root.transform : null;
    }

    static string PathOf(Transform t) => t.parent ? PathOf(t.parent) + "/" + t.name : t.name;
    static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
    static Vector3 Vec(string s)
    {
        var a = s.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries).Select(F).ToArray();
        return new Vector3(a[0], a[1], a[2]);
    }
}

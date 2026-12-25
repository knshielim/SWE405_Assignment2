#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

// The headset build must use the real controllers only, so the keyboard/mouse
// XR Interaction Simulator is switched off in the BUILT scene. The scene file
// itself is not changed, so the simulator still works in the Editor.
public class StripSimulatorOnBuild : IProcessSceneWithReport
{
    public int callbackOrder => 0;

    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (report == null) return;   // only during a player build, not when entering Play mode
        foreach (var root in scene.GetRootGameObjects())
        {
            string n = root.name;
            if (n.Contains("XR Interaction Simulator") || n.Contains("XR Device Simulator"))
            {
                root.SetActive(false);
                Debug.Log("[Build] Turned off " + n + " for the headset build");
            }
        }
    }
}
#endif

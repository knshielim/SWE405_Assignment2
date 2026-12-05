using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Tools > Greenhouse > Fix Selected Mesh For Real Ivy
// Select a mesh asset (or a prefab / object with a MeshFilter) in the Project or Hierarchy,
// then run this. It saves a copy named "<mesh>_Ivy.asset" next to the original that has
// everything Real Ivy reads from a leaf mesh: one submesh, normals, tangents, UV, UV2
// and vertex colours, all with one entry per vertex.
public static class FixIvyLeafMesh
{
    [MenuItem("Tools/Greenhouse/Fix Selected Mesh For Real Ivy")]
    static void Fix()
    {
        int made = 0;
        foreach (Object obj in Selection.objects)
        {
            Mesh src = obj as Mesh;
            if (src == null && obj is GameObject go)
            {
                var mf = go.GetComponentInChildren<MeshFilter>();
                if (mf != null) src = mf.sharedMesh;
            }
            if (src == null) continue;

            Mesh m = Object.Instantiate(src);
            m.name = src.name + "_Ivy";
            int n = m.vertexCount;

            // One submesh only.
            if (m.subMeshCount > 1)
            {
                var tris = new List<int>();
                for (int i = 0; i < m.subMeshCount; i++) tris.AddRange(m.GetTriangles(i));
                m.subMeshCount = 1;
                m.SetTriangles(tris, 0);
            }

            if (m.uv == null || m.uv.Length != n) m.uv = new Vector2[n];
            if (m.uv2 == null || m.uv2.Length != n) m.uv2 = m.uv;
            if (m.normals == null || m.normals.Length != n) m.RecalculateNormals();
            m.RecalculateTangents();
            if (m.colors == null || m.colors.Length != n)
            {
                var c = new Color[n];
                for (int i = 0; i < n; i++) c[i] = Color.white;
                m.colors = c;
            }
            m.RecalculateBounds();

            string srcPath = AssetDatabase.GetAssetPath(src);
            string dir = string.IsNullOrEmpty(srcPath) ? "Assets" : System.IO.Path.GetDirectoryName(srcPath).Replace('\\', '/');
            string newPath = AssetDatabase.GenerateUniqueAssetPath(dir + "/" + m.name + ".asset");
            AssetDatabase.CreateAsset(m, newPath);
            Debug.Log($"Fix Ivy Leaf Mesh: saved {newPath} ({n} vertices)");
            made++;
        }

        AssetDatabase.SaveAssets();
        if (made == 0) Debug.LogWarning("Fix Ivy Leaf Mesh: select a mesh asset or an object with a MeshFilter first.");
    }
}

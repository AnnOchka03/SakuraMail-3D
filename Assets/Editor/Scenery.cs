using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SakuraMail
{
    public static class Scenery
    {
        // Применяется при создании новой сцены. Пруд имеет собственную текстуру.
        public static void Bake(Transform island, Transform lake)
        {
            var pieces = new List<CombineInstance>();
            var colors = new List<Color32>();
            foreach (var f in island.GetComponentsInChildren<MeshFilter>())
            {
                if (f.transform == lake) continue;
                var mesh = f.sharedMesh;
                var mat = f.GetComponent<MeshRenderer>().sharedMaterial;
                Color32 tint = mat.color;
                for (int i=0; i<mesh.vertexCount; i++) colors.Add(tint);
                var part = new CombineInstance { mesh = mesh };
                part.transform = f.transform.localToWorldMatrix;
                pieces.Add(part);
            }
            var result = new Mesh { indexFormat = IndexFormat.UInt32 };
            result.CombineMeshes(pieces.ToArray(), true, true);
            result.SetColors(colors);
            result.RecalculateBounds();
            var file = "Assets/Models/Grove.asset";
            var stored = AssetDatabase.LoadAssetAtPath<Mesh>(file);
            if (stored)
            {
                EditorUtility.CopySerialized(result, stored);
                EditorUtility.SetDirty(stored);
            }
            else
            {
                AssetDatabase.CreateAsset(result, file);
                stored = result;
            }
            lake.SetParent(null, true);
            Object.DestroyImmediate(island.gameObject);
            var grove = new GameObject("Garden scenery");
            grove.AddComponent<MeshFilter>().sharedMesh = stored;
            var material=Clay.Paint("FFFFFF");
            var painted = AssetDatabase.LoadAssetAtPath<Material>("Assets/Models/Painted.mat");
            if (!painted)
            {
                painted=new Material(material);
                painted.EnableKeyword("_PAINTED");
                AssetDatabase.CreateAsset(painted,"Assets/Models/Painted.mat");
            }
            grove.AddComponent<MeshRenderer>().sharedMaterial=painted;
            Debug.Log("MAIL STATIC PARTS "+pieces.Count+" VERTICES "+result.vertexCount);
        }
    }
}

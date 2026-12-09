#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using WaterParty.Gameplay;

namespace WaterParty.EditorTools
{
    public static class WaterPartyDonutFix
    {
        [MenuItem("Tools/WaterParty/Simit ve Materyalleri Duzelt")]
        public static void FixPrefabs()
        {
            FixAsset("Assets/_Project/Prefabs/DonutPrefab.prefab", new Color(1f, 0.38f, 0.15f), true);
            FixAsset("Assets/_Project/Prefabs/GoldenDonutPrefab.prefab", new Color(1f, 0.82f, 0.1f), true);
            FixAsset("Assets/_Project/Prefabs/PowerUpPrefab.prefab", new Color(0.15f, 0.95f, 0.75f), false);
            Debug.Log("[WaterParty] Simit fizigi ve URP materyalleri guncellendi!");
        }

        private static void FixAsset(string path, Color col, bool addDonut)
        {
            GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (p == null) return;
            if (addDonut && p.GetComponent<DonutBall>() == null) p.AddComponent<DonutBall>();
            var rp = GraphicsSettings.defaultRenderPipeline;
            Material m = rp != null && rp.defaultMaterial != null ? new Material(rp.defaultMaterial) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.color = col;
            string matPath = path.Replace(".prefab", "_Mat.mat");
            AssetDatabase.CreateAsset(m, matPath);
            Material savedMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            foreach (var r in p.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = savedMat;
            PrefabUtility.SavePrefabAsset(p);
        }
    }
}
#endif
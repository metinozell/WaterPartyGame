#if UNITY_EDITOR
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WaterParty.Gameplay;
using WaterParty.Network;
using WaterParty.UI;

namespace WaterParty.EditorTools
{
    public static class WaterPartyFaz4Setup
    {
        [MenuItem("Tools/WaterParty/Faz 4 Sahne ve Gorunur Kaleleri Kur")]
        public static void BuildFaz4Scene()
        {
            BuildGoal("Goal_Orange", new Vector3(-16.5f, 0f, 0f), TeamSide.Orange, new Color(1f, 0.42f, 0.12f));
            BuildGoal("Goal_Blue", new Vector3(16.5f, 0f, 0f), TeamSide.Blue, new Color(0.15f, 0.72f, 1f));

            Transform[] oSpawns = EnsureSpawns("OrangeSpawns", new Vector3(-9f, 1f, 0f), 90f);
            Transform[] bSpawns = EnsureSpawns("BlueSpawns", new Vector3(9f, 1f, 0f), -90f);
            Transform[] pSpawns = new[] { EnsurePt("PowerUpSpawn_North", new Vector3(0f, 0.5f, 7.5f)), EnsurePt("PowerUpSpawn_South", new Vector3(0f, 0.5f, -7.5f)) };

            GameObject player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/PlayerPrefab.prefab");
            GameObject donut = EnsureDonut("Assets/_Project/Prefabs/DonutPrefab.prefab", new Color(1f, 0.35f, 0.55f));
            GameObject golden = EnsureDonut("Assets/_Project/Prefabs/GoldenDonutPrefab.prefab", new Color(1f, 0.84f, 0.1f));
            GameObject powerUp = EnsurePowerUp("Assets/_Project/Prefabs/PowerUpPrefab.prefab");

            WireDrop(donut);
            WireDrop(golden);
            WireDropInScene(donut);

            if (player != null && player.GetComponent<DiegeticPlayerHUD>() == null)
            {
                player.AddComponent<DiegeticPlayerHUD>();
                PrefabUtility.SavePrefabAsset(player);
            }

            GameObject mgrGo = GameObject.Find("NetworkMatchManager");
            if (mgrGo == null) mgrGo = new GameObject("NetworkMatchManager");
            if (mgrGo.GetComponent<NetworkObject>() == null) mgrGo.AddComponent<NetworkObject>();
            NetworkMatchManager mgr = mgrGo.GetComponent<NetworkMatchManager>();
            if (mgr == null) mgr = mgrGo.AddComponent<NetworkMatchManager>();
            mgr.SetReferences(donut, golden, powerUp, oSpawns, bSpawns, pSpawns);

            GameObject hudGo = GameObject.Find("BroadcastScoreboardUI");
            if (hudGo == null) hudGo = new GameObject("BroadcastScoreboardUI");
            if (hudGo.GetComponent<BroadcastScoreboardUI>() == null) hudGo.AddComponent<BroadcastScoreboardUI>();

            NetworkManager net = Object.FindFirstObjectByType<NetworkManager>();
            if (net != null)
            {
                RegPrefab(net, player); RegPrefab(net, donut); RegPrefab(net, golden); RegPrefab(net, powerUp);
                if (net.NetworkConfig.PlayerPrefab == null && player != null) net.NetworkConfig.PlayerPrefab = player;
                EditorUtility.SetDirty(net);
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[WaterParty] Faz 4 sahnesi, gorunur kaleler ve HUD basariyla kuruldu!");
        }
        static void WireDrop(GameObject prefab)
        {
            if (prefab == null) return;
            Rigidbody rb = prefab.GetComponent<Rigidbody>();
            if (rb == null) return;
            bool ch = false;
            foreach (var mb in prefab.GetComponentsInChildren<MonoBehaviour>(true))
                if (mb != null && mb.GetType().Name == "DropIndicator") { SetRb(mb, rb); ch = true; }
            if (ch) PrefabUtility.SavePrefabAsset(prefab);
        }

        static void WireDropInScene(GameObject fb)
        {
            Rigidbody fbRb = fb != null ? fb.GetComponent<Rigidbody>() : null;
            foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (mb != null && mb.GetType().Name == "DropIndicator")
                {
                    Rigidbody rb = mb.GetComponentInParent<Rigidbody>();
                    SetRb(mb, rb != null ? rb : fbRb);
                }
        }

        static void SetRb(MonoBehaviour t, Rigidbody rb)
        {
            if (rb == null) return;
            SerializedObject so = new SerializedObject(t);
            SerializedProperty p = so.GetIterator();
            while (p.NextVisible(true))
                if (p.propertyType == SerializedPropertyType.ObjectReference && (p.name.ToLower().Contains("rigidbody") || p.name.ToLower().Contains("donut")))
                    p.objectReferenceValue = rb;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(t);
        }

        static Material LitMat(Color c)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");
            Material m = new Material(s); m.color = c; return m;
        }

        static void BuildGoal(string n, Vector3 pos, TeamSide team, Color c)
        {
            GameObject g = GameObject.Find(n);
            if (g == null) g = new GameObject(n);
            g.transform.position = pos;
            BoxCollider col = g.GetComponent<BoxCollider>();
            if (col == null) col = g.AddComponent<BoxCollider>();
            col.isTrigger = true; col.center = new Vector3(0f, 1.5f, 0f); col.size = new Vector3(1.6f, 3f, 6.4f);
            if (g.GetComponent<NetworkObject>() == null) g.AddComponent<NetworkObject>();
            GoalTrigger gt = g.GetComponent<GoalTrigger>();
            if (gt == null) gt = g.AddComponent<GoalTrigger>();
            gt.DefendingTeam = team;
            for (int i = g.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(g.transform.GetChild(i).gameObject);
            Material m = LitMat(c);
            Bar(g.transform, "LeftPost", new Vector3(0f, 1.5f, -3.2f), new Vector3(0.35f, 3f, 0.35f), m);
            Bar(g.transform, "RightPost", new Vector3(0f, 1.5f, 3.2f), new Vector3(0.35f, 3f, 0.35f), m);
            Bar(g.transform, "Crossbar", new Vector3(0f, 3f, 0f), new Vector3(0.35f, 0.35f, 6.75f), m);
            Bar(g.transform, "GoalLine", new Vector3(0f, 0.03f, 0f), new Vector3(0.25f, 0.04f, 6.4f), m);
        }

        static void Bar(Transform p, string n, Vector3 lp, Vector3 sc, Material m)
        {
            GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = n; b.transform.SetParent(p, false); b.transform.localPosition = lp; b.transform.localScale = sc;
            Object.DestroyImmediate(b.GetComponent<Collider>());
            b.GetComponent<Renderer>().sharedMaterial = m;
        }

        static Transform[] EnsureSpawns(string gn, Vector3 bp, float yr)
        {
            GameObject g = GameObject.Find(gn);
            if (g == null) g = new GameObject(gn);
            Transform[] arr = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                string cn = $"{gn}_{i + 1}";
                Transform t = g.transform.Find(cn);
                if (t == null) { GameObject p = new GameObject(cn); p.transform.SetParent(g.transform, false); t = p.transform; }
                t.position = bp + new Vector3(0f, 0f, (i - 1) * 4f); t.rotation = Quaternion.Euler(0f, yr, 0f); arr[i] = t;
            }
            return arr;
        }

        static Transform EnsurePt(string n, Vector3 pos) { GameObject g = GameObject.Find(n); if (g == null) g = new GameObject(n); g.transform.position = pos; return g.transform; }

        static GameObject EnsureDonut(string path, Color c)
        {
            GameObject ex = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (ex != null) return ex;
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = System.IO.Path.GetFileNameWithoutExtension(path);
            go.transform.localScale = new Vector3(1.1f, 0.25f, 1.1f);
            go.GetComponent<Renderer>().sharedMaterial = LitMat(c);
            go.AddComponent<Rigidbody>().mass = 1f;
            go.AddComponent<NetworkObject>();
            GameObject s = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go); return s;
        }

        static GameObject EnsurePowerUp(string path)
        {
            GameObject ex = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (ex != null) return ex;
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "PowerUpPrefab"; go.transform.localScale = Vector3.one * 0.85f;
            go.GetComponent<Collider>().isTrigger = true;
            go.GetComponent<Renderer>().sharedMaterial = LitMat(new Color(0.2f, 0.95f, 0.8f));
            go.AddComponent<NetworkObject>(); go.AddComponent<PowerUpPickup>();
            GameObject s = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go); return s;
        }

        static void RegPrefab(NetworkManager nm, GameObject p)
        {
            if (p == null) return;
            foreach (var item in nm.NetworkConfig.Prefabs.Prefabs) if (item.Prefab == p) return;
            nm.NetworkConfig.Prefabs.Add(new NetworkPrefab { Prefab = p });
        }
    }
}
#endif
#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace WaterParty.EditorTools
{
    public static class WaterPartyModelBinder
    {
        [MenuItem("Tools/WaterParty/3D Modelleri Prefablara Bagla")]
        public static void BindAllModels()
        {
            GameObject charModel = FindAsset("Assets/_Project/characters");
            GameObject hoseModel = FindAsset("Assets/_Project/equipment", "hose", "hortum", "nozzle") ?? FindAsset("Assets/_Project/equipment");
            GameObject donutModel = FindAsset("Assets/_Project/gameplay", "donut", "simit", "ring", "torus");
            GameObject goldenModel = FindAsset("Assets/_Project/gameplay", "gold", "altin");

            BindPlayerParts(charModel, hoseModel);
            BindSinglePrefab("Assets/_Project/Prefabs/DonutPrefab.prefab", donutModel, "Donut3DModel", 1.15f);
            BindSinglePrefab("Assets/_Project/Prefabs/GoldenDonutPrefab.prefab", goldenModel != null ? goldenModel : donutModel, "GoldenDonut3DModel", 1.15f);
            BindSceneArenasV3();
            PlaceAndBindGoalsV3();
            CreateBotPrefab();
            CleanupStraySceneModels();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[WaterParty] Yeni v3 3D arenalar, kaleler ve tum modeller basariyla baglandi!");
        }

        private static GameObject FindAsset(string folder, params string[] keywords)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return null;
            foreach (string g in AssetDatabase.FindAssets("t:GameObject", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                GameObject asset = AssetDatabase.LoadMainAssetAtPath(path) as GameObject;
                if (asset == null) continue;
                string n = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                if (keywords == null || keywords.Length == 0) return asset;
                foreach (string kw in keywords) if (n.Contains(kw)) return asset;
            }
            return null;
        }

        private static void BindPlayerParts(GameObject charModel, GameObject hoseModel)
        {
            string path = "Assets/_Project/Prefabs/PlayerPrefab.prefab";
            if (!File.Exists(path)) return;
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (root.GetComponent<WaterParty.Player.HoseVisualController>() == null) root.AddComponent<WaterParty.Player.HoseVisualController>();
            if (root.GetComponent<WaterParty.Player.SlapstickCharacterFX>() == null) root.AddComponent<WaterParty.Player.SlapstickCharacterFX>();
            Transform body = FindDeep(root.transform, "BodyPivot") ?? root.transform;
            DisablePrimitives(body);

            for (int i = body.childCount - 1; i >= 0; i--)
            {
                Transform ch = body.GetChild(i);
                if (ch.name.StartsWith("Mascot_") || ch.name == "Character3DModel")
                    Object.DestroyImmediate(ch.gameObject);
            }

            string[] charPaths =
            {
                "Assets/_Project/characters/firefighter_penguin.glb",
                "Assets/_Project/characters/lifeguard_corgi.glb",
                "Assets/_Project/characters/glacier_seal.glb",
                "Assets/_Project/characters/inflatable_frog.glb"
            };

            int idx = 0;
            foreach (string cp in charPaths)
            {
                GameObject asset = AssetDatabase.LoadMainAssetAtPath(cp) as GameObject;
                if (asset == null) continue;
                GameObject inst = ReplaceChildModel(body, asset, "Mascot_" + idx);
                Bounds b = GetBounds(inst);
                if (b.size.y > 0.01f) inst.transform.localScale *= (1.65f / b.size.y);
                b = GetBounds(inst);
                inst.transform.position += new Vector3(0f, -b.min.y, 0f);
                inst.SetActive(idx == 0);
                idx++;
            }

            if (idx == 0 && charModel != null)
            {
                GameObject inst = ReplaceChildModel(body, charModel, "Mascot_0");
                Bounds b = GetBounds(inst);
                if (b.size.y > 0.01f) inst.transform.localScale *= (1.65f / b.size.y);
                b = GetBounds(inst);
                inst.transform.position += new Vector3(0f, -b.min.y, 0f);
            }

            if (hoseModel != null)
            {
                Transform hose = FindDeep(root.transform, "HosePivot");
                if (hose != null)
                {
                    for (int i = hose.childCount - 1; i >= 0; i--)
                    {
                        Transform hc = hose.GetChild(i);
                        if (hc.name != "HoseMuzzle") Object.DestroyImmediate(hc.gameObject);
                    }
                    DisablePrimitives(hose);
                    GameObject inst = ReplaceChildModel(hose, hoseModel, "Hose3DModel");
                    Bounds b = GetBounds(inst);
                    if (b.size.y > 0.01f) inst.transform.localScale *= (0.45f / b.size.y);
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void BindSinglePrefab(string path, GameObject model, string holderName, float targetWidth)
        {
            if (model == null || !File.Exists(path)) return;
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (root.GetComponent<WaterParty.Player.HoseVisualController>() == null) root.AddComponent<WaterParty.Player.HoseVisualController>();
            if (root.GetComponent<WaterParty.Player.SlapstickCharacterFX>() == null) root.AddComponent<WaterParty.Player.SlapstickCharacterFX>();
            DisablePrimitives(root.transform);
            GameObject inst = ReplaceChildModel(root.transform, model, holderName);
            Bounds b = GetBounds(inst);
            float maxXZ = Mathf.Max(b.size.x, b.size.z);
            if (maxXZ > 0.01f) inst.transform.localScale *= (targetWidth / maxXZ);
            b = GetBounds(inst);
            inst.transform.position += (root.transform.position - b.center);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void BindSceneArenasV3()
        {
            GameObject arena = GameObject.Find("Arena");
            if (arena == null) return;

            Transform oldSingle = arena.transform.Find("Arena3DModel");
            if (oldSingle != null) Object.DestroyImmediate(oldSingle.gameObject);

            string[] arenaPaths =
            {
                "Assets/_Project/arenas/arena1_foamy_car_wash.glb",
                "Assets/_Project/arenas/arena2_giant_kitchen_counter.glb",
                "Assets/_Project/arenas/arena3_glacier_research_ship.glb"
            };

            for (int idx = 0; idx < arenaPaths.Length; idx++)
            {
                GameObject asset = AssetDatabase.LoadMainAssetAtPath(arenaPaths[idx]) as GameObject;
                if (asset == null) continue;
                GameObject inst = ReplaceChildModel(arena.transform, asset, "ArenaModel_" + idx);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one;
                inst.SetActive(idx == 0);
            }

            Transform floor = arena.transform.Find("Floor");
            if (floor != null)
            {
                floor.position = new Vector3(0f, -0.25f, 0f);
                floor.localScale = new Vector3(34.4f, 0.5f, 22.4f);
                var r = floor.GetComponent<Renderer>();
                if (r != null) r.enabled = false;
            }
            string[] wallNames = { "Walls/Wall_North", "Walls/Wall_South", "Walls/Wall_East", "Walls/Wall_West" };
            foreach (string wn in wallNames)
            {
                Transform w = arena.transform.Find(wn);
                if (w != null && w.GetComponent<Renderer>() != null)
                    w.GetComponent<Renderer>().enabled = false;
            }
        }

        private static void PlaceAndBindGoalsV3()
        {
            GameObject orangeGoal = AssetDatabase.LoadMainAssetAtPath("Assets/_Project/gameplay/goal_coral_orange.glb") as GameObject;
            GameObject blueGoal = AssetDatabase.LoadMainAssetAtPath("Assets/_Project/gameplay/goal_ice_blue.glb") as GameObject;

            BindGoalObject("Goal_Orange", -16.8f, 90f, orangeGoal);
            BindGoalObject("Goal_Blue", 16.8f, -90f, blueGoal);
            UpdateSpawns("OrangeSpawns", -10.5f, 90f);
            UpdateSpawns("BlueSpawns", 10.5f, -90f);
            SetPos("PowerUpSpawn_North", new Vector3(0f, 0.5f, 7.8f));
            SetPos("PowerUpSpawn_South", new Vector3(0f, 0.5f, -7.8f));
        }

        private static void BindGoalObject(string goalName, float goalX, float yawDeg, GameObject goalAsset)
        {
            GameObject g = GameObject.Find(goalName);
            if (g == null) return;
            g.transform.rotation = Quaternion.identity;
            g.transform.position = new Vector3(goalX, 0f, 0f);

            BoxCollider col = g.GetComponent<BoxCollider>();
            if (col == null) col = g.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 1.75f, 0f);
            col.size = new Vector3(2.8f, 3.5f, 6.8f);

            DisablePrimitives(g.transform);
            if (goalAsset == null) return;

            GameObject inst = ReplaceChildModel(g.transform, goalAsset, "Goal3DModel");
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            inst.transform.localScale = Vector3.one;
            inst.SetActive(true);
        }

        private static void UpdateSpawns(string gn, float xPos, float yRot)
        {
            GameObject grp = GameObject.Find(gn);
            if (grp == null) return;
            for (int i = 0; i < grp.transform.childCount; i++)
            {
                Transform c = grp.transform.GetChild(i);
                c.position = new Vector3(xPos, 1f, (i - 1) * 5.0f);
                c.rotation = Quaternion.Euler(0f, yRot, 0f);
            }
        }

        private static void SetPos(string n, Vector3 p) { GameObject go = GameObject.Find(n); if (go != null) go.transform.position = p; }

        private static GameObject ReplaceChildModel(Transform parent, GameObject asset, string childName)
        {
            Transform old = parent.Find(childName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            inst.name = childName;
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            return inst;
        }

        private static Bounds GetBounds(GameObject go)
        {
            Bounds b = new Bounds(go.transform.position, Vector3.zero);
            bool init = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!init) { b = r.bounds; init = true; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }

        private static void DisablePrimitives(Transform root)
        {
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                if (r.GetComponent<MeshFilter>() != null && r.GetComponent<MeshFilter>().sharedMesh != null)
                {
                    string mn = r.GetComponent<MeshFilter>().sharedMesh.name;
                    if (mn == "Capsule" || mn == "Cylinder" || mn == "Cube" || mn == "Sphere") r.enabled = false;
                }
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        private static void CleanupStraySceneModels()
        {
            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (go == null) continue;
                if (go.name == "Hose3DModel" || PrefabUtility.GetPrefabInstanceStatus(go) == PrefabInstanceStatus.MissingAsset)
                {
                    GameObject root = PrefabUtility.GetOutermostPrefabInstanceRoot(go) ?? go;
                    if (root != null && root.scene.IsValid())
                        Object.DestroyImmediate(root);
                }
            }
        }

        private static void CreateBotPrefab()
        {
            string pPath = "Assets/_Project/Prefabs/PlayerPrefab.prefab";
            string bPath = "Assets/_Project/Prefabs/BotPrefab.prefab";
            if (!File.Exists(pPath)) return;
            AssetDatabase.CopyAsset(pPath, bPath);
            GameObject root = PrefabUtility.LoadPrefabContents(bPath);
            if (root.GetComponent<WaterParty.Player.WaterPartyBotAI>() == null)
                root.AddComponent<WaterParty.Player.WaterPartyBotAI>();
            PrefabUtility.SaveAsPrefabAsset(root, bPath);
            PrefabUtility.UnloadPrefabContents(root);

            GameObject botAsset = AssetDatabase.LoadAssetAtPath<GameObject>(bPath);
            var net = Object.FindFirstObjectByType<Unity.Netcode.NetworkManager>();
            if (net != null && botAsset != null)
            {
                bool exists = false;
                foreach (var item in net.NetworkConfig.Prefabs.Prefabs)
                    if (item.Prefab == botAsset) exists = true;
                if (!exists)
                    net.NetworkConfig.Prefabs.Add(new Unity.Netcode.NetworkPrefab { Prefab = botAsset });
                EditorUtility.SetDirty(net);
            }
            var mgr = Object.FindFirstObjectByType<WaterParty.Network.NetworkMatchManager>();
            if (mgr != null && botAsset != null)
            {
                mgr.SetBotPrefab(botAsset);
                EditorUtility.SetDirty(mgr);
            }
        }
    }
}
#endif
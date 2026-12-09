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
            GameObject donutModel = FindAsset("Assets/_Project/gameplay", "donut", "simit", "ring");
            GameObject goldenModel = FindAsset("Assets/_Project/gameplay", "gold", "altin");
            GameObject goalModel = FindAsset("Assets/_Project/gameplay", "goal", "kale");
            GameObject arenaModel = FindAsset("Assets/_Project/arenas");

            BindPlayerParts(charModel, hoseModel);
            BindSinglePrefab("Assets/_Project/Prefabs/DonutPrefab.prefab", donutModel, "Donut3DModel", 1.15f);
            BindSinglePrefab("Assets/_Project/Prefabs/GoldenDonutPrefab.prefab", goldenModel != null ? goldenModel : donutModel, "GoldenDonut3DModel", 1.15f);
            BindSceneArena(arenaModel);
            PlaceAndBindGoals(goalModel);
            CreateBotPrefab();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[WaterParty] Tum 3D modeller, maskotlar ve kaleler basariyla baglandi!");
        }

        private static GameObject FindAsset(string folder, params string[] keywords)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return null;
            foreach (string g in AssetDatabase.FindAssets("t:GameObject", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                string n = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset == null) continue;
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
            Transform body = FindDeep(root.transform, "BodyPivot") ?? root.transform;
            DisablePrimitives(body);

            for (int i = body.childCount - 1; i >= 0; i--)
            {
                Transform ch = body.GetChild(i);
                if (ch.name.StartsWith("Mascot_") || ch.name == "Character3DModel")
                    Object.DestroyImmediate(ch.gameObject);
            }

            string[] charGuids = AssetDatabase.IsValidFolder("Assets/_Project/characters")
                ? AssetDatabase.FindAssets("t:GameObject", new[] { "Assets/_Project/characters" })
                : new string[0];

            int idx = 0;
            foreach (string g in charGuids)
            {
                GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g));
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

                private static void BindSceneArena(GameObject arenaModel)
        {
            GameObject arena = GameObject.Find("Arena");
            if (arena == null) return;
            string[] guids = AssetDatabase.IsValidFolder("Assets/_Project/arenas")
                ? AssetDatabase.FindAssets("t:GameObject", new[] { "Assets/_Project/arenas" })
                : new string[0];
            if (guids.Length > 1)
            {
                Transform oldSingle = arena.transform.Find("Arena3DModel");
                if (oldSingle != null) Object.DestroyImmediate(oldSingle.gameObject);
                int idx = 0;
                foreach (string g in guids)
                {
                    GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g));
                    if (asset == null) continue;
                    GameObject inst = ReplaceChildModel(arena.transform, asset, "ArenaModel_" + idx);
                    inst.SetActive(idx == 0);
                    idx++;
                }
            }
            else if (arenaModel != null && arena.GetComponentInChildren<MeshRenderer>(true) == null)
            {
                ReplaceChildModel(arena.transform, arenaModel, "Arena3DModel");
            }
        }

        private static void PlaceAndBindGoals(GameObject goalModel)
        {
            float leftInnerX = -9.6f, rightInnerX = 9.6f, minZ = -6f, maxZ = 6f;
            GameObject arena = GameObject.Find("Arena");
            if (arena != null)
            {
                foreach (var r in arena.GetComponentsInChildren<Renderer>(true))
                {
                    Bounds b = r.bounds;
                    if (b.size.z > b.size.x * 2f && b.size.y > 0.3f)
                    {
                        if (b.center.x < -3f) leftInnerX = Mathf.Max(leftInnerX, b.max.x);
                        else if (b.center.x > 3f) rightInnerX = Mathf.Min(rightInnerX, b.min.x);
                    }
                    else if (b.size.x > b.size.z * 2f && b.size.y > 0.3f)
                    {
                        if (b.center.z < -2f) minZ = Mathf.Max(minZ, b.max.z);
                        else if (b.center.z > 2f) maxZ = Mathf.Min(maxZ, b.min.z);
                    }
                }
            }

            float goalWidthZ = Mathf.Clamp((maxZ - minZ) * 0.44f, 4.2f, 5.6f);
            SetupGoal("Goal_Orange", leftInnerX, true, goalWidthZ, goalModel);
            SetupGoal("Goal_Blue", rightInnerX, false, goalWidthZ, goalModel);
            UpdateSpawns("OrangeSpawns", leftInnerX * 0.55f, 90f);
            UpdateSpawns("BlueSpawns", rightInnerX * 0.55f, -90f);
            SetPos("PowerUpSpawn_North", new Vector3(0f, 0.5f, maxZ * 0.65f));
            SetPos("PowerUpSpawn_South", new Vector3(0f, 0.5f, minZ * 0.65f));
        }

        private static void SetupGoal(string name, float wallInnerX, bool isLeftSide, float targetWidthZ, GameObject goalModel)
        {
            GameObject g = GameObject.Find(name);
            if (g == null) return;
            g.transform.rotation = Quaternion.identity;
            float sign = isLeftSide ? 1f : -1f;
            g.transform.position = new Vector3(wallInnerX + sign * 0.9f, 0f, 0f);

            BoxCollider col = g.GetComponent<BoxCollider>();
            if (col != null) { col.center = new Vector3(0f, 1.3f, 0f); col.size = new Vector3(1.5f, 2.6f, targetWidthZ); }

            if (goalModel == null) return;
            DisablePrimitives(g.transform);
            GameObject inst = ReplaceChildModel(g.transform, goalModel, "Goal3DModel");

            Bounds b = GetBounds(inst);
            if (b.size.x > b.size.z) inst.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            b = GetBounds(inst);
            if (b.size.z > 0.01f) inst.transform.localScale *= (targetWidthZ / b.size.z);

            b = GetBounds(inst);
            float avgX = GetVertexAverageX(inst);
            bool backIsMinusX = avgX > b.center.x;
            if ((isLeftSide && !backIsMinusX) || (!isLeftSide && backIsMinusX))
                inst.transform.Rotate(0f, 180f, 0f, Space.World);

            b = GetBounds(inst);
            float targetBackX = wallInnerX + sign * 0.12f;
            float currentBackX = isLeftSide ? b.min.x : b.max.x;
            g.transform.position += new Vector3(targetBackX - currentBackX, 0f, 0f);
            b = GetBounds(inst);
            inst.transform.position += new Vector3(0f, -b.min.y, -b.center.z);

            Color gCol = isLeftSide ? new Color(1f, 0.45f, 0.12f) : new Color(0.15f, 0.72f, 1f);
            foreach (var mr in inst.GetComponentsInChildren<Renderer>(true))
            {
                var mats = mr.sharedMaterials;
                for (int k = 0; k < mats.Length; k++)
                {
                    if (mats[k] != null)
                    {
                        Material cm = new Material(mats[k]);
                        cm.color = Color.Lerp(cm.color, gCol, 0.75f);
                        mats[k] = cm;
                    }
                }
                mr.sharedMaterials = mats;
            }
        }

        private static float GetVertexAverageX(GameObject go)
        {
            double sumX = 0; int count = 0;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var verts = mf.sharedMesh.vertices;
                for (int i = 0; i < verts.Length; i += 4)
                {
                    sumX += mf.transform.TransformPoint(verts[i]).x;
                    count++;
                }
            }
            return count > 0 ? (float)(sumX / count) : GetBounds(go).center.x;
        }

        private static void UpdateSpawns(string gn, float xPos, float yRot)
        {
            GameObject grp = GameObject.Find(gn);
            if (grp == null) return;
            for (int i = 0; i < grp.transform.childCount; i++)
            {
                Transform c = grp.transform.GetChild(i);
                c.position = new Vector3(xPos, 1f, (i - 1) * 3f);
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
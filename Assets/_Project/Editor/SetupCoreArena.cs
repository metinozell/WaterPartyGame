using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;

namespace WaterParty.Editor
{
    public static class SetupCoreArena
    {
        private const string PhysicsMatDir = "Assets/_Project/PhysicsMaterials";
        private const string ScenePath = "Assets/_Project/Scenes/Arena_CarWash.unity";

        [MenuItem("Tools/WaterParty/Setup Core Arena")]
        public static void Run()
        {
            if (!Directory.Exists(PhysicsMatDir))
                Directory.CreateDirectory(PhysicsMatDir);

            var iceFloor = CreatePhysicsMaterial(
                $"{PhysicsMatDir}/IceFloor.physicMaterial",
                0.04f, 0.04f, 0.1f, PhysicsMaterialCombine.Minimum, PhysicsMaterialCombine.Average);

            CreatePhysicsMaterial(
                $"{PhysicsMatDir}/DonutGlide.physicMaterial",
                0.02f, 0.02f, 0.65f, PhysicsMaterialCombine.Average, PhysicsMaterialCombine.Maximum);

            var arenaBumper = CreatePhysicsMaterial(
                $"{PhysicsMatDir}/ArenaBumper.physicMaterial",
                0.1f, 0.1f, 0.85f, PhysicsMaterialCombine.Average, PhysicsMaterialCombine.Maximum);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                var camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                mainCam = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
            }
            mainCam.fieldOfView = 45f;
            mainCam.transform.position = new Vector3(0f, 22f, -24f);
            mainCam.transform.rotation = Quaternion.Euler(42f, 0f, 0f);

            var nmObj = new GameObject("NetworkManager");
            var networkManager = nmObj.AddComponent<NetworkManager>();
            var transport = nmObj.AddComponent<UnityTransport>();
            networkManager.NetworkConfig = new NetworkConfig { NetworkTransport = transport };

            var arenaRoot = new GameObject("Arena");

            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.SetParent(arenaRoot.transform);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(36f, 1f, 22f);
            floor.GetComponent<Collider>().sharedMaterial = iceFloor;

            var wallsRoot = new GameObject("Walls");
            wallsRoot.transform.SetParent(arenaRoot.transform);
            CreateWall("Wall_North", wallsRoot.transform, new Vector3(0f, 1f, 11.5f), new Vector3(38f, 2f, 1f), arenaBumper);
            CreateWall("Wall_South", wallsRoot.transform, new Vector3(0f, 1f, -11.5f), new Vector3(38f, 2f, 1f), arenaBumper);
            CreateWall("Wall_East", wallsRoot.transform, new Vector3(18.5f, 1f, 0f), new Vector3(1f, 2f, 22f), arenaBumper);
            CreateWall("Wall_West", wallsRoot.transform, new Vector3(-18.5f, 1f, 0f), new Vector3(1f, 2f, 22f), arenaBumper);

            var goalsRoot = new GameObject("Goals");
            goalsRoot.transform.SetParent(arenaRoot.transform);
            CreateTriggerBox("TeamOrange_Goal", goalsRoot.transform, new Vector3(-17f, 1.5f, 0f), new Vector3(2f, 3f, 8f));
            CreateTriggerBox("TeamBlue_Goal", goalsRoot.transform, new Vector3(17f, 1.5f, 0f), new Vector3(2f, 3f, 8f));

            var hydrantsRoot = new GameObject("Hydrants");
            hydrantsRoot.transform.SetParent(arenaRoot.transform);
            CreateTriggerBox("Hydrant_NW", hydrantsRoot.transform, new Vector3(-15f, 1f, 8.5f), new Vector3(2.5f, 2f, 2.5f));
            CreateTriggerBox("Hydrant_NE", hydrantsRoot.transform, new Vector3(15f, 1f, 8.5f), new Vector3(2.5f, 2f, 2.5f));
            CreateTriggerBox("Hydrant_SW", hydrantsRoot.transform, new Vector3(-15f, 1f, -8.5f), new Vector3(2.5f, 2f, 2.5f));
            CreateTriggerBox("Hydrant_SE", hydrantsRoot.transform, new Vector3(15f, 1f, -8.5f), new Vector3(2.5f, 2f, 2.5f));

            var spawnsRoot = new GameObject("SpawnPoints");
            spawnsRoot.transform.SetParent(arenaRoot.transform);
            float[] zOffsets = { -4f, 0f, 4f };
            for (int i = 0; i < 3; i++)
            {
                CreateSpawnPoint($"TeamOrange_Spawn_{i + 1}", spawnsRoot.transform, new Vector3(-10f, 0.5f, zOffsets[i]), Quaternion.Euler(0f, 90f, 0f));
                CreateSpawnPoint($"TeamBlue_Spawn_{i + 1}", spawnsRoot.transform, new Vector3(10f, 0.5f, zOffsets[i]), Quaternion.Euler(0f, -90f, 0f));
            }

            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[SetupCoreArena] Scene saved: {saved} at {ScenePath}");
        }

        private static PhysicsMaterial CreatePhysicsMaterial(
            string path, float dynamicFriction, float staticFriction, float bounciness,
            PhysicsMaterialCombine frictionCombine, PhysicsMaterialCombine bounceCombine)
        {
            var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (mat == null)
            {
                mat = new PhysicsMaterial();
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.dynamicFriction = dynamicFriction;
            mat.staticFriction = staticFriction;
            mat.bounciness = bounciness;
            mat.frictionCombine = frictionCombine;
            mat.bounceCombine = bounceCombine;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void CreateWall(string name, Transform parent, Vector3 pos, Vector3 scale, PhysicsMaterial mat)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.SetParent(parent);
            wall.transform.position = pos;
            wall.transform.localScale = scale;
            wall.GetComponent<Collider>().sharedMaterial = mat;
        }

        private static void CreateTriggerBox(string name, Transform parent, Vector3 pos, Vector3 size)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent);
            obj.transform.position = pos;
            var col = obj.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = size;
        }

        private static void CreateSpawnPoint(string name, Transform parent, Vector3 pos, Quaternion rot)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent);
            obj.transform.position = pos;
            obj.transform.rotation = rot;
        }
    }
}

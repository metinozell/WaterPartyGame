using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using WaterParty.Network;
using WaterParty.Player;

namespace WaterParty.Core
{
    public class ArenaThemeManager : NetworkBehaviour
    {
        public static ArenaThemeManager Instance { get; private set; }
        public NetworkVariable<int> CurrentArena = new NetworkVariable<int>(0);

        public static readonly string[] ArenaNames = { "OTO YIKAMA (DENGELİ)", "DEV MUTFAK (YAĞLI ZEMİN)", "BUZUL GEMİSİ (EKSTREM BUZ)" };
        private static readonly float[] ArenaDrags = { 0.65f, 0.40f, 0.16f };
        private static readonly float[] ArenaMaxSpeeds = { 14.5f, 16.5f, 18.0f };
        private static readonly Color[] LightColors = { new Color(1f, 0.99f, 0.96f), new Color(1f, 0.95f, 0.88f), new Color(0.86f, 0.96f, 1f) };

        private GameObject _propsRoot;
        private readonly List<Transform> _spinners = new List<Transform>();
        private readonly List<Transform> _dancers = new List<Transform>();
        private bool _arenaExpanded;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            EnsureExpandedArena();
        }

        public override void OnNetworkSpawn()
        {
            EnsureExpandedArena();
            CurrentArena.OnValueChanged += (prev, cur) => ApplyThemeVisuals(cur);
            if (IsServer) CurrentArena.Value = PlayerPreferencesStore.SelectedArena;
            ApplyThemeVisuals(CurrentArena.Value);
        }

        private void EnsureExpandedArena()
        {
            if (_arenaExpanded) return;
            _arenaExpanded = true;

            GameObject arena = GameObject.Find("Arena");
            if (arena != null)
            {
                // Eski kucuk greybox ve Arena3DModel parcalarini tamamen gizle/kapat
                for (int i = 0; i < arena.transform.childCount; i++)
                {
                    Transform ch = arena.transform.GetChild(i);
                    if (ch.name != "Floor" && ch.name != "Walls")
                        ch.gameObject.SetActive(false);
                }

                Transform floor = arena.transform.Find("Floor");
                if (floor != null)
                {
                    floor.gameObject.SetActive(true);
                    floor.position = new Vector3(0f, -0.25f, 0f);
                    floor.localScale = new Vector3(34.4f, 0.5f, 22.4f);
                }

                Transform walls = arena.transform.Find("Walls");
                if (walls != null)
                {
                    walls.gameObject.SetActive(true);
                    for (int i = 0; i < walls.childCount; i++)
                    {
                        Transform w = walls.GetChild(i);
                        if (w.name != "Wall_North" && w.name != "Wall_South" && w.name != "Wall_East" && w.name != "Wall_West")
                            w.gameObject.SetActive(false);
                    }
                }

                SetWallTransform(arena.transform, "Walls/Wall_North", new Vector3(0f, 1.5f, 11.25f), new Vector3(35.0f, 3.0f, 0.5f));
                SetWallTransform(arena.transform, "Walls/Wall_South", new Vector3(0f, 1.5f, -11.25f), new Vector3(35.0f, 3.0f, 0.5f));
                SetWallTransform(arena.transform, "Walls/Wall_East", new Vector3(17.25f, 1.5f, 0f), new Vector3(0.5f, 3.0f, 23.0f));
                SetWallTransform(arena.transform, "Walls/Wall_West", new Vector3(-17.25f, 1.5f, 0f), new Vector3(0.5f, 3.0f, 23.0f));
            }

            ConfigureGoal("Goal_Orange", -16.0f);
            ConfigureGoal("Goal_Blue", 16.0f);
            ShiftSpawns("OrangeSpawns", -10.5f);
            ShiftSpawns("BlueSpawns", 10.5f);

            GameObject pN = GameObject.Find("PowerUpSpawn_North");
            if (pN != null) pN.transform.position = new Vector3(0f, 0.5f, 7.8f);
            GameObject pS = GameObject.Find("PowerUpSpawn_South");
            if (pS != null) pS.transform.position = new Vector3(0f, 0.5f, -7.8f);
        }

        private static void SetWallTransform(Transform root, string path, Vector3 pos, Vector3 sc)
        {
            Transform w = root.Find(path);
            if (w == null) return;
            w.gameObject.SetActive(true);
            w.position = pos;
            w.localScale = sc;
        }

        private static void ConfigureGoal(string goalName, float targetX)
        {
            GameObject g = GameObject.Find(goalName);
            if (g == null) return;

            g.transform.rotation = Quaternion.identity;
            g.transform.position = new Vector3(targetX, 0f, 0f);

            BoxCollider trig = g.GetComponent<BoxCollider>();
            if (trig == null) trig = g.AddComponent<BoxCollider>();
            trig.isTrigger = true;
            trig.center = new Vector3(0f, 1.75f, 0f);
            trig.size = new Vector3(2.8f, 3.5f, 6.8f);

            // Eski cift kale modellerini ve ic collider'lari kapat (tek temiz neon kale kullanilir)
            for (int i = 0; i < g.transform.childCount; i++)
                g.transform.GetChild(i).gameObject.SetActive(false);
        }

        private static void ShiftSpawns(string groupName, float xPos)
        {
            GameObject grp = GameObject.Find(groupName);
            if (grp == null) return;
            for (int i = 0; i < grp.transform.childCount; i++)
            {
                Transform c = grp.transform.GetChild(i);
                c.position = new Vector3(xPos, 1f, (i - 1) * 5.0f);
            }
        }

        private void Update()
        {
            for (int i = 0; i < _spinners.Count; i++)
                if (_spinners[i] != null) _spinners[i].Rotate(Vector3.up, 160f * Time.deltaTime, Space.World);

            for (int i = 0; i < _dancers.Count; i++)
            {
                if (_dancers[i] == null) continue;
                float bob = Mathf.Sin(Time.time * 4.5f + i * 1.3f) * 0.25f;
                float sway = Mathf.Sin(Time.time * 3.2f + i * 0.9f) * 14f;
                Vector3 lp = _dancers[i].localPosition;
                _dancers[i].localPosition = new Vector3(lp.x, 1.65f + bob, lp.z);
                _dancers[i].localRotation = Quaternion.Euler(0f, 0f, sway);
            }

            if (!IsServer) return;
            int req = -1;
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) req = 0;
                else if (kb.digit2Key.wasPressedThisFrame) req = 1;
                else if (kb.digit3Key.wasPressedThisFrame) req = 2;
            }
#else
            if (Input.GetKeyDown(KeyCode.Alpha1)) req = 0;
            else if (Input.GetKeyDown(KeyCode.Alpha2)) req = 1;
            else if (Input.GetKeyDown(KeyCode.Alpha3)) req = 2;
#endif
            if (req >= 0 && req != CurrentArena.Value)
            {
                CurrentArena.Value = req;
                ShowBanner("ARENA: " + ArenaNames[req]);
            }
        }

        private void FixedUpdate()
        {
            if (!IsServer) return;
            int idx = Mathf.Clamp(CurrentArena.Value, 0, 2);
            foreach (var m in FindObjectsByType<SlipperyPlayerMotor>(FindObjectsSortMode.None))
                m.ApplyArenaPhysics(ArenaDrags[idx], ArenaMaxSpeeds[idx]);
        }

        private void ApplyThemeVisuals(int idx)
        {
            idx = Mathf.Clamp(idx, 0, 2);
            Material floorMat = idx == 0 ? ProceduralSurfaceTextures.GetCarWashTile()
                : (idx == 1 ? ProceduralSurfaceTextures.GetKitchenTile() : ProceduralSurfaceTextures.GetShipWood());
            Material wallMat = idx == 0 ? ProceduralSurfaceTextures.GetCarWashWall()
                : (idx == 1 ? ProceduralSurfaceTextures.GetKitchenWall() : ProceduralSurfaceTextures.GetShipWood());

            GameObject arena = GameObject.Find("Arena");
            if (arena != null)
            {
                Transform floor = arena.transform.Find("Floor");
                if (floor != null && floor.GetComponent<Renderer>() != null)
                    floor.GetComponent<Renderer>().sharedMaterial = floorMat;

                SetWallVisual(arena.transform, "Walls/Wall_North", idx == 0, wallMat);
                SetWallVisual(arena.transform, "Walls/Wall_South", idx != 2, wallMat);
                SetWallVisual(arena.transform, "Walls/Wall_East", idx != 2, wallMat);
                SetWallVisual(arena.transform, "Walls/Wall_West", idx != 2, wallMat);
            }

            Light sun = FindFirstObjectByType<Light>();
            if (sun != null) sun.color = LightColors[idx];

            if (_propsRoot != null) Destroy(_propsRoot);
            _spinners.Clear();
            _dancers.Clear();
            _propsRoot = new GameObject("ArenaThemeProps");

            ArenaPropsBuilder.BuildPartyStadiumFrame(_propsRoot.transform, _dancers, idx == 0);

            if (idx == 0)
            {
                ArenaPropsBuilder.BuildCarWash(_propsRoot.transform, _spinners);
                SpawnAtmosphereParticles(_propsRoot.transform, new Color(0.85f, 0.97f, 1f, 0.65f), 0.9f, 0.28f, 22f);
            }
            else if (idx == 1)
            {
                ArenaPropsBuilder.BuildKitchen(_propsRoot.transform);
                SpawnAtmosphereParticles(_propsRoot.transform, new Color(1f, 0.95f, 0.88f, 0.35f), 1.3f, 0.65f, 16f);
            }
            else
            {
                ArenaPropsBuilder.BuildIceShip(_propsRoot.transform);
                SpawnAtmosphereParticles(_propsRoot.transform, new Color(0.95f, 0.99f, 1f, 0.85f), -2.4f, 0.16f, 38f);
            }

            ArenaPostProcessPolish.ApplyArenaAtmosphere(idx);
        }

        private static void SetWallVisual(Transform root, string path, bool visible, Material mat)
        {
            Transform w = root.Find(path);
            if (w == null) return;
            var r = w.GetComponent<Renderer>();
            if (r == null) return;
            r.enabled = visible;
            if (visible) r.sharedMaterial = mat;
        }

        private static void SpawnAtmosphereParticles(Transform parent, Color col, float velY, float size, float rate)
        {
            GameObject go = new GameObject("ArenaAtmosphereVFX");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, velY < 0f ? 6.5f : 0.6f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 4.2f;
            main.startSpeed = Mathf.Abs(velY);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.3f);
            main.startColor = col;
            main.maxParticles = 130;
            var em = ps.emission;
            em.rateOverTime = rate;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(28f, 0.5f, 18f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.y = velY;

            Material mat = new Material(Shader.Find("Sprites/Default"));
            int sz = 24; Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            Vector2 c = new Vector2(11.5f, 11.5f);
            for (int y = 0; y < sz; y++)
                for (int x = 0; x < sz; x++)
                {
                    float a = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, y), c) / 11f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            tex.Apply(); mat.mainTexture = tex;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
        }

        private void ShowBanner(string txt)
        {
            var mgr = NetworkMatchManager.Instance;
            if (mgr == null) return;
            var ev = typeof(NetworkMatchManager).GetField("OnBannerEvent", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            (ev?.GetValue(mgr) as System.Action<string>)?.Invoke(txt);
        }
    }
}
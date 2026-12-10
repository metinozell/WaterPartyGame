using System.Collections;
using Unity.Netcode;
using UnityEngine;

namespace WaterParty.Player
{
    [DefaultExecutionOrder(60)]
    public class HoseVisualController : MonoBehaviour
    {
        public Vector3 fpvHoseOffset = new Vector3(0.28f, -0.16f, 0.44f);
        public float fpvHoseLength = 0.68f;
        public Vector3 fpvHoseRotAdjust = Vector3.zero;

        private NetworkObject _netObj;
        private WaterHoseController _hose;
        private FirstPersonCameraRig _fpv;
        private Transform _hosePivot;
        private Transform _nozzleTip;
        private LineRenderer _outerBeam;
        private LineRenderer _coreBeam;
        private ParticleSystem _dripParticles;
        private ParticleSystem _splashParticles;
        private float _recoilOffset;
        private float _puddleTimer;
        private bool _ready;
        private bool _isLocalPlayer;

        private static Material _sharedOuterMat;
        private static Material _sharedCoreMat;
        private static Material _sharedDropMat;
        private static Material _sharedPuddleMat;

        private const int PuddlePoolSize = 18;
        private readonly GameObject[] _puddlePool = new GameObject[PuddlePoolSize];
        private readonly float[] _puddleLife = new float[PuddlePoolSize];
        private readonly float[] _puddleBaseSize = new float[PuddlePoolSize];
        private int _puddleCursor;

        private IEnumerator Start()
        {
            yield return null;
            _netObj = GetComponent<NetworkObject>();
            _hose = GetComponent<WaterHoseController>();
            _fpv = GetComponent<FirstPersonCameraRig>();
            _isLocalPlayer = _netObj != null && _netObj.IsOwner && GetComponent("WaterPartyBotAI") == null;

            foreach (Transform t in GetComponentsInChildren<Transform>(true))
                if (t.name == "HosePivot") { _hosePivot = t; break; }
            if (_hosePivot == null) yield break;

            if (_isLocalPlayer && _fpv != null && _fpv.AimOrigin != null)
            {
                _hosePivot.SetParent(_fpv.AimOrigin, false);
                _hosePivot.localPosition = fpvHoseOffset;
                _hosePivot.localRotation = Quaternion.identity;
                _hosePivot.localScale = Vector3.one;
            }

            GameObject aligner = new GameObject("HoseHorizontalAligner");
            aligner.transform.SetParent(_hosePivot, false);

            for (int i = _hosePivot.childCount - 1; i >= 0; i--)
            {
                Transform c = _hosePivot.GetChild(i);
                if (c == aligner.transform || c.name == "NozzleTip") continue;
                c.SetParent(aligner.transform, false);
                c.localPosition = Vector3.zero;
                c.localRotation = Quaternion.identity;
                c.localScale = Vector3.one;
            }

            int enabledRenderers = 0;
            foreach (var r in aligner.GetComponentsInChildren<Renderer>(true))
            {
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null && mf.sharedMesh.name == "Cylinder")
                {
                    r.enabled = false;
                    continue;
                }
                r.gameObject.SetActive(true);
                r.enabled = true;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                enabledRenderers++;
            }

            if (enabledRenderers == 0)
                BuildFallbackNozzleMesh(aligner.transform);

            aligner.transform.localRotation = Quaternion.identity;
            aligner.transform.localScale = Vector3.one;
            Bounds rawB = CalcLocalMeshBounds(aligner.transform);
            if (rawB.size.y >= rawB.size.x && rawB.size.y >= rawB.size.z)
                aligner.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            else if (rawB.size.x > rawB.size.z)
                aligner.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);

            aligner.transform.localRotation = Quaternion.Euler(fpvHoseRotAdjust) * aligner.transform.localRotation;
            Bounds wb = CalcWorldBounds(aligner.transform);
            float maxDim = Mathf.Max(0.01f, Mathf.Max(wb.size.x, Mathf.Max(wb.size.y, wb.size.z)));
            aligner.transform.localScale = Vector3.one * (fpvHoseLength / maxDim);

            wb = CalcWorldBounds(aligner.transform);
            aligner.transform.position -= (wb.center - _hosePivot.position);
            aligner.transform.localPosition += new Vector3(0f, 0f, 0.14f);

            GameObject tip = new GameObject("NozzleTip");
            tip.transform.SetParent(_hosePivot, false);
            tip.transform.localPosition = new Vector3(0f, 0f, 0.48f);
            _nozzleTip = tip.transform;

            BuildWaterVFX();
            InitPuddlePool();
            _ready = true;
        }

        private static void BuildFallbackNozzleMesh(Transform parent)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material redMat = new Material(lit); redMat.color = new Color(0.95f, 0.25f, 0.16f);
            Material yellowMat = new Material(lit); yellowMat.color = new Color(1f, 0.82f, 0.12f);
            Material darkMat = new Material(lit); darkMat.color = new Color(0.14f, 0.17f, 0.22f);

            AddPart(parent, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.18f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.12f, 0.24f, 0.12f), redMat);
            AddPart(parent, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.44f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.08f, 0.08f, 0.08f), yellowMat);
            AddPart(parent, PrimitiveType.Cube, new Vector3(0f, -0.09f, 0.12f), Quaternion.Euler(18f, 0f, 0f), new Vector3(0.05f, 0.14f, 0.06f), darkMat);
        }

        private static void AddPart(Transform p, PrimitiveType pt, Vector3 pos, Quaternion rot, Vector3 sc, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(pt);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = sc;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static Bounds CalcLocalMeshBounds(Transform root)
        {
            Bounds b = new Bounds(Vector3.zero, Vector3.zero);
            bool init = false;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var mr = mf.GetComponent<MeshRenderer>();
                if (mf.sharedMesh == null || mr == null || !mr.enabled) continue;
                if (!init) { b = mf.sharedMesh.bounds; init = true; }
                else b.Encapsulate(mf.sharedMesh.bounds);
            }
            return init ? b : new Bounds(Vector3.zero, Vector3.one * 0.5f);
        }

        private static Bounds CalcWorldBounds(Transform root)
        {
            Bounds b = new Bounds(root.position, Vector3.zero);
            bool init = false;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.enabled) continue;
                if (!init) { b = r.bounds; init = true; }
                else b.Encapsulate(r.bounds);
            }
            return init ? b : new Bounds(root.position, Vector3.one * 0.5f);
        }

        private void OnDestroy()
        {
            for (int i = 0; i < PuddlePoolSize; i++)
                if (_puddlePool[i] != null) Destroy(_puddlePool[i]);
        }

        private static void EnsureSharedMaterials()
        {
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            if (_sharedOuterMat == null) { _sharedOuterMat = new Material(unlit); _sharedOuterMat.color = new Color(0.12f, 0.86f, 1f, 0.55f); }
            if (_sharedCoreMat == null) { _sharedCoreMat = new Material(unlit); _sharedCoreMat.color = new Color(0.92f, 0.99f, 1f, 0.92f); }
            if (_sharedPuddleMat == null) { _sharedPuddleMat = new Material(unlit); _sharedPuddleMat.color = new Color(0.75f, 0.96f, 1f, 0.55f); }
            if (_sharedDropMat == null)
            {
                _sharedDropMat = new Material(Shader.Find("Sprites/Default"));
                int sz = 24;
                Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
                Vector2 c = new Vector2(11.5f, 11.5f);
                for (int y = 0; y < sz; y++)
                    for (int x = 0; x < sz; x++)
                    {
                        float a = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, y), c) / 11f);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                    }
                tex.Apply();
                _sharedDropMat.mainTexture = tex;
            }
        }

        private void InitPuddlePool()
        {
            EnsureSharedMaterials();
            for (int i = 0; i < PuddlePoolSize; i++)
            {
                GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                p.name = "PooledFoamPuddle_" + i;
                Destroy(p.GetComponent<Collider>());
                p.GetComponent<Renderer>().sharedMaterial = _sharedPuddleMat;
                p.SetActive(false);
                _puddlePool[i] = p;
            }
        }

        private void BuildWaterVFX()
        {
            EnsureSharedMaterials();
            _outerBeam = CreateBeam("WaterOuterBeam", _sharedOuterMat, 14);
            _coreBeam = CreateBeam("WaterCoreBeam", _sharedCoreMat, 14);

            GameObject dripGo = new GameObject("NozzleDripVFX");
            dripGo.transform.SetParent(_nozzleTip, false);
            _dripParticles = dripGo.AddComponent<ParticleSystem>();
            var dm = _dripParticles.main;
            dm.simulationSpace = ParticleSystemSimulationSpace.World;
            dm.startLifetime = 0.35f; dm.startSpeed = 1.1f; dm.startSize = 0.06f; dm.gravityModifier = 0.9f;
            dm.startColor = new Color(0.65f, 0.95f, 1f, 0.8f);
            dripGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = _sharedDropMat;

            GameObject splashGo = new GameObject("WaterImpactSplashVFX");
            splashGo.transform.SetParent(_nozzleTip, false);
            _splashParticles = splashGo.AddComponent<ParticleSystem>();
            var sm = _splashParticles.main;
            sm.simulationSpace = ParticleSystemSimulationSpace.World;
            sm.startLifetime = 0.28f; sm.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 5.5f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f); sm.gravityModifier = 0.85f;
            sm.startColor = new Color(0.82f, 0.98f, 1f, 0.9f);
            var sh = _splashParticles.shape; sh.shapeType = ParticleSystemShapeType.Hemisphere; sh.radius = 0.18f;
            splashGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = _sharedDropMat;
        }

        private LineRenderer CreateBeam(string n, Material mat, int pts)
        {
            GameObject go = new GameObject(n);
            go.transform.SetParent(_nozzleTip, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true; lr.positionCount = pts; lr.sharedMaterial = mat;
            lr.numCapVertices = 4; lr.enabled = false;
            return lr;
        }

        private void LateUpdate()
        {
            UpdatePooledPuddles();
            if (!_ready || _hosePivot == null) return;
            bool firing = _hose != null && _hose.IsFiring.Value;

            Vector3 origin = (_isLocalPlayer && _fpv != null) ? _fpv.AimOrigin.position : _nozzleTip.position;
            Vector3 dir = (_isLocalPlayer && _fpv != null) ? _fpv.AimOrigin.forward : transform.forward;
            bool hasHit = false; RaycastHit hit = default; float bestDist = 14.5f;
            foreach (var h in Physics.RaycastAll(origin, dir, 14.5f, ~0, QueryTriggerInteraction.Ignore))
                if (h.collider != null && !h.collider.transform.IsChildOf(transform) && h.distance < bestDist)
                { bestDist = h.distance; hit = h; hasHit = true; }
            Vector3 endPt = hasHit ? hit.point : origin + dir * 14.5f;

            if (_isLocalPlayer && _fpv != null && _fpv.AimOrigin != null)
            {
                if (_hosePivot.parent != _fpv.AimOrigin)
                    _hosePivot.SetParent(_fpv.AimOrigin, false);

                float targetRecoil = firing ? -0.05f : 0f;
                _recoilOffset = Mathf.Lerp(_recoilOffset, targetRecoil, Time.deltaTime * 18f);
                float swayX = Mathf.Sin(Time.time * 2.4f) * 0.005f;
                float swayY = Mathf.Cos(Time.time * 4.8f) * 0.004f;
                Vector3 jitter = firing ? new Vector3(Random.Range(-0.004f, 0.004f), Random.Range(-0.004f, 0.004f), 0f) : Vector3.zero;
                _hosePivot.localPosition = new Vector3(fpvHoseOffset.x + swayX, fpvHoseOffset.y + swayY, fpvHoseOffset.z + _recoilOffset) + jitter;
                _hosePivot.LookAt(endPt);
            }

            _outerBeam.enabled = firing;
            _coreBeam.enabled = firing;
            var dripEm = _dripParticles.emission;
            dripEm.rateOverTime = firing ? 0f : 6f;

            var splashEm = _splashParticles.emission;
            if (firing && hasHit)
            {
                _splashParticles.transform.position = hit.point + hit.normal * 0.05f;
                _splashParticles.transform.rotation = Quaternion.LookRotation(hit.normal);
                splashEm.rateOverTime = 65f;

                _puddleTimer -= Time.deltaTime;
                if (_puddleTimer <= 0f && hit.normal.y > 0.7f)
                {
                    _puddleTimer = 0.14f;
                    ActivatePooledPuddle(hit.point + Vector3.up * 0.02f);
                }
            }
            else splashEm.rateOverTime = 0f;

            if (!firing) return;

            float pulse = 1f + Mathf.Sin(Time.time * 42f) * 0.12f;
            _outerBeam.startWidth = 0.085f * pulse; _outerBeam.endWidth = 0.22f * pulse;
            _coreBeam.startWidth = 0.038f; _coreBeam.endWidth = 0.095f;

            Vector3 start = _nozzleTip.position;
            for (int i = 0; i < _outerBeam.positionCount; i++)
            {
                float t = i / (float)(_outerBeam.positionCount - 1);
                Vector3 p = Vector3.Lerp(start, endPt, t);
                p.y -= Mathf.Sin(t * Mathf.PI) * 0.07f;
                float wave = Mathf.Sin(t * 14f - Time.time * 28f) * 0.025f * t;
                p += _hosePivot.right * wave;
                _outerBeam.SetPosition(i, p);
                _coreBeam.SetPosition(i, Vector3.Lerp(start, endPt, t) - Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.06f));
            }
        }

        private void ActivatePooledPuddle(Vector3 pos)
        {
            GameObject p = _puddlePool[_puddleCursor];
            if (p == null) return;
            p.transform.position = pos;
            float sz = Random.Range(0.55f, 0.90f);
            _puddleBaseSize[_puddleCursor] = sz;
            _puddleLife[_puddleCursor] = 2.0f;
            p.transform.localScale = new Vector3(sz, 0.01f, sz);
            p.SetActive(true);
            _puddleCursor = (_puddleCursor + 1) % PuddlePoolSize;
        }

        private void UpdatePooledPuddles()
        {
            for (int i = 0; i < PuddlePoolSize; i++)
            {
                if (_puddleLife[i] <= 0f) continue;
                _puddleLife[i] -= Time.deltaTime;
                GameObject p = _puddlePool[i];
                if (p == null) continue;
                if (_puddleLife[i] <= 0f) p.SetActive(false);
                else
                {
                    float s = _puddleBaseSize[i] * (_puddleLife[i] / 2.0f);
                    p.transform.localScale = new Vector3(s, 0.01f, s);
                }
            }
        }
    }
}
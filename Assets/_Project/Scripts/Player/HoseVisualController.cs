using System.Collections;
using Unity.Netcode;
using UnityEngine;

namespace WaterParty.Player
{
    public class HoseVisualController : MonoBehaviour
    {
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

        private IEnumerator Start()
        {
            yield return null;
            _netObj = GetComponent<NetworkObject>();
            _hose = GetComponent<WaterHoseController>();
            _fpv = GetComponent<FirstPersonCameraRig>();

            foreach (Transform t in GetComponentsInChildren<Transform>(true))
                if (t.name == "HosePivot") { _hosePivot = t; break; }
            if (_hosePivot == null) yield break;

            bool isOwner = _netObj != null && _netObj.IsOwner && GetComponent("WaterPartyBotAI") == null;
            if (isOwner && _fpv != null && _fpv.AimOrigin != null)
            {
                _hosePivot.SetParent(_fpv.AimOrigin, false);
                _hosePivot.localPosition = new Vector3(0.32f, -0.24f, 0.36f);
                _hosePivot.localRotation = Quaternion.identity;
            }

            foreach (var r in _hosePivot.GetComponentsInChildren<Renderer>(true))
            {
                r.enabled = true;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }

            GameObject aligner = new GameObject("HoseHorizontalAligner");
            aligner.transform.SetParent(_hosePivot, false);

            for (int i = _hosePivot.childCount - 1; i >= 0; i--)
            {
                Transform c = _hosePivot.GetChild(i);
                if (c == aligner.transform || c.name == "NozzleTip" || c.name == "HoseHorizontalRoot") continue;
                c.SetParent(aligner.transform, false);
                c.localPosition = Vector3.zero;
                c.localRotation = Quaternion.identity;
            }

            aligner.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            aligner.transform.localScale = Vector3.one;
            Bounds wb = CalcWorldBounds(aligner.transform);
            float maxDim = Mathf.Max(0.01f, Mathf.Max(wb.size.x, Mathf.Max(wb.size.y, wb.size.z)));
            aligner.transform.localScale = Vector3.one * (0.64f / maxDim);

            wb = CalcWorldBounds(aligner.transform);
            aligner.transform.position -= (wb.center - _hosePivot.position);
            aligner.transform.localPosition += new Vector3(0f, 0f, 0.30f);

            GameObject tip = new GameObject("NozzleTip");
            tip.transform.SetParent(_hosePivot, false);
            tip.transform.localPosition = new Vector3(0f, 0f, 0.62f);
            _nozzleTip = tip.transform;

            BuildWaterVFX();
            _ready = true;
        }

        private static Bounds CalcWorldBounds(Transform root)
        {
            Bounds b = new Bounds(root.position, Vector3.zero);
            bool init = false;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!init) { b = r.bounds; init = true; }
                else b.Encapsulate(r.bounds);
            }
            return init ? b : new Bounds(root.position, Vector3.one * 0.5f);
        }

        private void BuildWaterVFX()
        {
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            Material outerMat = new Material(unlit); outerMat.color = new Color(0.12f, 0.86f, 1f, 0.55f);
            Material coreMat = new Material(unlit); coreMat.color = new Color(0.92f, 0.99f, 1f, 0.92f);

            _outerBeam = CreateBeam("WaterOuterBeam", outerMat, 14);
            _coreBeam = CreateBeam("WaterCoreBeam", coreMat, 14);

            Material dropMat = CreateSoftDropMat();
            GameObject dripGo = new GameObject("NozzleDripVFX");
            dripGo.transform.SetParent(_nozzleTip, false);
            _dripParticles = dripGo.AddComponent<ParticleSystem>();
            var dm = _dripParticles.main;
            dm.simulationSpace = ParticleSystemSimulationSpace.World;
            dm.startLifetime = 0.35f; dm.startSpeed = 1.1f; dm.startSize = 0.06f; dm.gravityModifier = 0.9f;
            dm.startColor = new Color(0.65f, 0.95f, 1f, 0.8f);
            dripGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = dropMat;

            GameObject splashGo = new GameObject("WaterImpactSplashVFX");
            splashGo.transform.SetParent(_nozzleTip, false);
            _splashParticles = splashGo.AddComponent<ParticleSystem>();
            var sm = _splashParticles.main;
            sm.simulationSpace = ParticleSystemSimulationSpace.World;
            sm.startLifetime = 0.28f; sm.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 5.5f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f); sm.gravityModifier = 0.85f;
            sm.startColor = new Color(0.82f, 0.98f, 1f, 0.9f);
            var sh = _splashParticles.shape; sh.shapeType = ParticleSystemShapeType.Hemisphere; sh.radius = 0.18f;
            splashGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = dropMat;
        }

        private LineRenderer CreateBeam(string n, Material mat, int pts)
        {
            GameObject go = new GameObject(n);
            go.transform.SetParent(_nozzleTip, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true; lr.positionCount = pts; lr.material = mat;
            lr.numCapVertices = 4; lr.enabled = false;
            return lr;
        }

        private void LateUpdate()
        {
            if (!_ready || _hosePivot == null) return;
            bool isOwner = _netObj != null && _netObj.IsOwner && GetComponent("WaterPartyBotAI") == null;
            bool firing = _hose != null && _hose.IsFiring.Value;

            Vector3 origin = (isOwner && _fpv != null) ? _fpv.AimOrigin.position : _nozzleTip.position;
            Vector3 dir = (isOwner && _fpv != null) ? _fpv.AimOrigin.forward : transform.forward;
            bool hasHit = Physics.Raycast(origin, dir, out RaycastHit hit, 14.5f, ~0, QueryTriggerInteraction.Ignore);
            Vector3 endPt = hasHit ? hit.point : origin + dir * 14.5f;

            if (isOwner)
            {
                float targetRecoil = firing ? -0.045f : 0f;
                _recoilOffset = Mathf.Lerp(_recoilOffset, targetRecoil, Time.deltaTime * 18f);
                float swayX = Mathf.Sin(Time.time * 2.4f) * 0.005f;
                float swayY = Mathf.Cos(Time.time * 4.8f) * 0.004f;
                Vector3 jitter = firing ? new Vector3(Random.Range(-0.004f, 0.004f), Random.Range(-0.004f, 0.004f), 0f) : Vector3.zero;
                _hosePivot.localPosition = new Vector3(0.32f + swayX, -0.24f + swayY, 0.36f + _recoilOffset) + jitter;
                _hosePivot.LookAt(endPt);
            }

            _outerBeam.enabled = firing;
            _coreBeam.enabled = firing;
            var dripEm = _dripParticles.emission;
            dripEm.rateOverTime = firing ? 0f : 7f;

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
                    StartCoroutine(SpawnFoamPuddle(hit.point + Vector3.up * 0.02f));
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

        private IEnumerator SpawnFoamPuddle(Vector3 pos)
        {
            GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(p.GetComponent<Collider>());
            p.transform.position = pos;
            float sz = Random.Range(0.55f, 0.95f);
            p.transform.localScale = new Vector3(sz, 0.01f, sz);
            Shader s = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            Material m = new Material(s);
            m.color = new Color(0.75f, 0.96f, 1f, 0.55f);
            p.GetComponent<Renderer>().sharedMaterial = m;

            float t = 0f;
            while (t < 2.2f && p != null)
            {
                t += Time.deltaTime;
                float k = 1f - (t / 2.2f);
                p.transform.localScale = new Vector3(sz * k, 0.01f, sz * k);
                yield return null;
            }
            if (p != null) Destroy(p);
        }

        private static Material CreateSoftDropMat()
        {
            Material m = new Material(Shader.Find("Sprites/Default"));
            int sz = 24; Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            Vector2 c = new Vector2(11.5f, 11.5f);
            for (int y = 0; y < sz; y++)
                for (int x = 0; x < sz; x++)
                {
                    float a = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, y), c) / 11f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            tex.Apply(); m.mainTexture = tex; return m;
        }
    }
}
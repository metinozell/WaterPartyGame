using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using WaterParty.Core;

namespace WaterParty.Player
{
    [DefaultExecutionOrder(70)]
    public class SlapstickCharacterFX : NetworkBehaviour
    {
        private Rigidbody _rb;
        private Transform _bodyPivot;
        private Transform _dizzyRing;
        private readonly List<Transform> _orbitItems = new List<Transform>();

        private Transform _leftEyeRoot, _rightEyeRoot, _leftPupil, _rightPupil;
        private Vector2 _pupilPos, _pupilVel;
        private Vector3 _prevVel;

        private float _squashValue, _squashVel;
        private Vector2 _impactTilt, _impactTiltVel;
        private Quaternion _bodyBaseRot;
        private bool _hasSpringAnim;

        private float _spinTimer, _wetStagger, _spinCooldown, _lastBumpTime;
        private float _spinDuration = 1.55f;
        private float _spinTotalAngle = 900f;
        private bool _isLocalHuman;

        private AudioSource _sfxSource;
        private static AudioClip _boingClip, _squeakClip;
        private static Material _matWhite, _matBlack, _matDuckYellow, _matDuckOrange, _matStarGold;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _bodyPivot = transform.Find("BodyPivot") ?? transform;
            _bodyBaseRot = _bodyPivot.localRotation;
            foreach (var mb in GetComponentsInChildren<MonoBehaviour>(true)) if (mb != null && mb.GetType().Name == "PivotSpringAnimator") { _hasSpringAnim = true; break; }
            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0.7f;
            _sfxSource.maxDistance = 24f;
            EnsureAudioClips();
        }

        public override void OnNetworkSpawn()
        {
            _isLocalHuman = IsOwner && GetComponent("WaterPartyBotAI") == null;
            EnsureMaterials();
            BuildGooglyEyes();
            BuildDizzyDucksAndStars();
        }

        private static void EnsureMaterials()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (_matWhite == null) { _matWhite = new Material(lit); _matWhite.color = Color.white; }
            if (_matBlack == null) { _matBlack = new Material(lit); _matBlack.color = new Color(0.06f, 0.07f, 0.10f); }
            if (_matDuckYellow == null) { _matDuckYellow = new Material(lit); _matDuckYellow.color = new Color(1f, 0.86f, 0.12f); }
            if (_matDuckOrange == null) { _matDuckOrange = new Material(lit); _matDuckOrange.color = new Color(1f, 0.42f, 0.08f); }
            if (_matStarGold == null)
            {
                _matStarGold = new Material(lit);
                _matStarGold.color = new Color(1f, 0.92f, 0.25f);
                if (_matStarGold.HasProperty("_EmissionColor"))
                {
                    _matStarGold.EnableKeyword("_EMISSION");
                    _matStarGold.SetColor("_EmissionColor", new Color(0.85f, 0.65f, 0.05f));
                }
            }
        }
        private void BuildGooglyEyes()
        {
            if (_leftEyeRoot != null) return;
            _leftEyeRoot = CreateSingleGooglyEye("GooglyEye_L", new Vector3(-0.125f, 1.32f, 0.34f), out _leftPupil);
            _rightEyeRoot = CreateSingleGooglyEye("GooglyEye_R", new Vector3(0.125f, 1.32f, 0.34f), out _rightPupil);
            if (_isLocalHuman) { _leftEyeRoot.gameObject.SetActive(false); _rightEyeRoot.gameObject.SetActive(false); }
        }

        private Transform CreateSingleGooglyEye(string name, Vector3 localPos, out Transform pupilOut)
        {
            GameObject eye = new GameObject(name);
            eye.transform.SetParent(_bodyPivot, false);
            eye.transform.localPosition = localPos;
            AddPart(eye.transform, PrimitiveType.Sphere, Vector3.zero, Quaternion.identity, new Vector3(0.155f, 0.165f, 0.075f), _matBlack);
            AddPart(eye.transform, PrimitiveType.Sphere, new Vector3(0f, 0f, 0.012f), Quaternion.identity, new Vector3(0.138f, 0.148f, 0.072f), _matWhite);
            pupilOut = AddPart(eye.transform, PrimitiveType.Sphere, new Vector3(0f, 0f, 0.036f), Quaternion.identity, new Vector3(0.068f, 0.072f, 0.042f), _matBlack);
            return eye.transform;
        }

        private void BuildDizzyDucksAndStars()
        {
            if (_dizzyRing != null) return;
            GameObject ring = new GameObject("DizzyDucksAndStars");
            ring.transform.SetParent(transform, false);
            ring.transform.localPosition = new Vector3(0f, 1.94f, 0f);
            _dizzyRing = ring.transform;

            int count = 6;
            float radius = _isLocalHuman ? 0.56f : 0.42f;
            for (int i = 0; i < count; i++)
            {
                float ang = (i / (float)count) * Mathf.PI * 2f;
                Vector3 pos = new Vector3(Mathf.Cos(ang) * radius, 0f, Mathf.Sin(ang) * radius);
                Transform item = (i % 2 == 0) ? CreateRubberDuck(ring.transform, i) : CreateCartoonStar(ring.transform, i);
                item.localPosition = pos;
                item.localRotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(ang), 0f, Mathf.Cos(ang)));
                _orbitItems.Add(item);
            }
            _dizzyRing.gameObject.SetActive(false);
        }

        private static Transform CreateRubberDuck(Transform parent, int idx)
        {
            GameObject duck = new GameObject("RubberDuck_" + idx);
            duck.transform.SetParent(parent, false);
            duck.transform.localScale = Vector3.one * 0.85f;
            AddPart(duck.transform, PrimitiveType.Sphere, Vector3.zero, Quaternion.identity, new Vector3(0.13f, 0.10f, 0.16f), _matDuckYellow);
            AddPart(duck.transform, PrimitiveType.Sphere, new Vector3(0f, 0.075f, 0.055f), Quaternion.identity, new Vector3(0.095f, 0.095f, 0.095f), _matDuckYellow);
            AddPart(duck.transform, PrimitiveType.Cube, new Vector3(0f, 0.068f, 0.115f), Quaternion.Euler(10f, 0f, 0f), new Vector3(0.055f, 0.026f, 0.055f), _matDuckOrange);
            AddPart(duck.transform, PrimitiveType.Cube, new Vector3(0f, 0.035f, -0.085f), Quaternion.Euler(-28f, 0f, 0f), new Vector3(0.045f, 0.045f, 0.05f), _matDuckYellow);
            return duck.transform;
        }

        private static Transform CreateCartoonStar(Transform parent, int idx)
        {
            GameObject star = new GameObject("DizzyStar_" + idx);
            star.transform.SetParent(parent, false);
            AddPart(star.transform, PrimitiveType.Cube, Vector3.zero, Quaternion.Euler(0f, 0f, 45f), new Vector3(0.095f, 0.095f, 0.026f), _matStarGold);
            AddPart(star.transform, PrimitiveType.Cube, Vector3.zero, Quaternion.identity, new Vector3(0.085f, 0.085f, 0.028f), _matStarGold);
            return star.transform;
        }

        private static Transform AddPart(Transform p, PrimitiveType pt, Vector3 pos, Quaternion rot, Vector3 sc, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(pt);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = sc;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.transform;
        }
        private void OnCollisionEnter(Collision collision)
        {
            if (!IsServer || Time.time - _lastBumpTime < 0.25f) return;
            float speed = collision.relativeVelocity.magnitude;
            if (speed < 2.6f) return;
            _lastBumpTime = Time.time;
            float intensity = Mathf.Clamp01((speed - 2.6f) / 8f);
            Vector3 normal = collision.contactCount > 0 ? collision.GetContact(0).normal : Vector3.up;
            TriggerImpactClientRpc(-0.34f - intensity * 0.24f, normal, true);
        }

        public void ApplyWaterImpactServer(Vector3 pushDir, bool triggerSingleSpin)
        {
            if (!IsServer) return;
            if (Time.time - _lastBumpTime > 0.18f)
            {
                _lastBumpTime = Time.time;
                TriggerImpactClientRpc(-0.24f, pushDir, false);
            }
            if (triggerSingleSpin)
            {
                TriggerSpinOutClientRpc(Random.value > 0.5f ? 1f : -1f);
            }
        }

        [ClientRpc]
        private void TriggerImpactClientRpc(float squashImpulse, Vector3 worldPushDir, bool playBoing)
        {
            _squashVel = Mathf.Clamp(_squashVel + squashImpulse * 9f, -7f, 7f);
            Vector3 localDir = transform.InverseTransformDirection(worldPushDir);
            _impactTiltVel = Vector2.ClampMagnitude(_impactTiltVel + new Vector2(-localDir.z * 48f, localDir.x * 48f), 110f);
            _pupilVel += new Vector2(Random.Range(-1.2f, 1.2f), Random.Range(0.6f, 1.4f));
            if (playBoing && _boingClip != null && _sfxSource != null)
                _sfxSource.PlayOneShot(_boingClip, 0.45f * PlayerPreferencesStore.MasterVolume);
        }

        [ClientRpc]
        private void TriggerSpinOutClientRpc(float dirSign)
        {
            _spinDuration = 0.85f;
            _spinTimer = _spinDuration;
            _spinTotalAngle = dirSign * 360f;
            _squashVel = -7.5f;
            if (_dizzyRing != null) _dizzyRing.gameObject.SetActive(true);
            if (_squeakClip != null && _sfxSource != null)
                _sfxSource.PlayOneShot(_squeakClip, 0.65f * PlayerPreferencesStore.MasterVolume);
        }

        private void FixedUpdate()
        {
            if (!IsServer) return;
            if (_spinCooldown > 0f) _spinCooldown -= Time.fixedDeltaTime;
            _wetStagger = Mathf.Max(0f, _wetStagger - Time.fixedDeltaTime * 0.65f);
        }
        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0.0001f || _bodyPivot == null) return;

            _squashVel += (-170f * _squashValue - 11f * _squashVel) * dt;
            _squashValue = Mathf.Clamp(_squashValue + _squashVel * dt, -0.45f, 0.45f);
            float sy = 1f + _squashValue;
            float sxz = 1f / Mathf.Sqrt(Mathf.Max(0.45f, sy));
            _bodyPivot.localScale = new Vector3(sxz, sy, sxz);

            _impactTiltVel += (-150f * _impactTilt - 12f * _impactTiltVel) * dt;
            _impactTilt += _impactTiltVel * dt;
            _impactTilt = new Vector2(Mathf.Clamp(_impactTilt.x, -18f, 18f), Mathf.Clamp(_impactTilt.y, -18f, 18f));

            float spinYaw = 0f, spinWobble = 0f;
            if (_spinTimer > 0f)
            {
                _spinTimer -= dt;
                float norm = 1f - Mathf.Clamp01(_spinTimer / _spinDuration);
                spinYaw = (1f - Mathf.Pow(1f - norm, 2.4f)) * _spinTotalAngle;
                spinWobble = Mathf.Sin(norm * Mathf.PI * 6f) * 14f * (1f - norm);
            }
            else if (_dizzyRing != null && _dizzyRing.gameObject.activeSelf)
                _dizzyRing.gameObject.SetActive(false);

            
            _bodyPivot.localRotation = _bodyBaseRot * Quaternion.Euler(_impactTilt.x + spinWobble, spinYaw, _impactTilt.y);

            if (_dizzyRing != null && _dizzyRing.gameObject.activeSelf)
            {
                _dizzyRing.Rotate(Vector3.up, 270f * dt, Space.Self);
                for (int i = 0; i < _orbitItems.Count; i++)
                {
                    Transform item = _orbitItems[i];
                    if (item == null) continue;
                    Vector3 lp = item.localPosition;
                    lp.y = Mathf.Sin(Time.time * 9f + i * 1.1f) * 0.07f;
                    item.localPosition = lp;
                    if (i % 2 == 1) item.Rotate(Vector3.forward, 360f * dt, Space.Self);
                }
            }
            UpdateGooglyEyes(dt);
        }

        private void UpdateGooglyEyes(float dt)
        {
            if (_leftPupil == null || _rightPupil == null || !_leftEyeRoot.gameObject.activeSelf) return;
            Vector3 accel = Vector3.zero;
            if (_rb != null) { accel = (_rb.linearVelocity - _prevVel) / dt; _prevVel = _rb.linearVelocity; }
            Vector3 localAccel = transform.InverseTransformDirection(accel);
            Vector2 target = _spinTimer > 0f
                ? new Vector2(Mathf.Sin(Time.time * 22f) * 0.032f, Mathf.Cos(Time.time * 19f) * 0.032f)
                : new Vector2(Mathf.Clamp(-localAccel.x * 0.0035f, -0.028f, 0.028f), Mathf.Clamp(-localAccel.y * 0.0035f - _squashValue * 0.04f, -0.032f, 0.032f));

            _pupilVel += (-130f * (_pupilPos - target) - 8f * _pupilVel) * dt;
            _pupilPos = Vector2.ClampMagnitude(_pupilPos + _pupilVel * dt, 0.034f);
            _leftPupil.localPosition = new Vector3(_pupilPos.x + 0.006f, _pupilPos.y, 0.036f);
            _rightPupil.localPosition = new Vector3(-_pupilPos.x - 0.006f, _pupilPos.y * 0.9f, 0.036f);
        }

        private static void EnsureAudioClips()
        {
            if (_boingClip == null) _boingClip = MakeSynthClip("SlapstickBoing", 0.24f, t => (150f + Mathf.Sin(t * Mathf.PI * 3.5f) * 140f + t * 220f, (1f - t) * 0.6f));
            if (_squeakClip == null) _squeakClip = MakeSynthClip("RubberDuckSqueak", 0.32f, t => (680f + Mathf.Sin(t * Mathf.PI * 2f) * 320f, Mathf.Sin(Mathf.Clamp01(t * 2.2f) * Mathf.PI) * (1f - t * 0.5f) * 0.55f));
        }

        private static AudioClip MakeSynthClip(string name, float dur, System.Func<float, (float, float)> eval)
        {
            int sr = 22050, len = (int)(sr * dur);
            float[] data = new float[len];
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                var step = eval(i / (float)len);
                phase += step.Item1 / sr;
                data[i] = Mathf.Sin(phase * Mathf.PI * 2f) * step.Item2;
            }
            AudioClip c = AudioClip.Create(name, len, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }
    }
}

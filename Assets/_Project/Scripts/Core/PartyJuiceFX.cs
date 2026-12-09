using System.Collections;
using Unity.Netcode;
using UnityEngine;
using WaterParty.Network;
using WaterParty.Player;

namespace WaterParty.Core
{
    [DefaultExecutionOrder(200)]
    public class PartyJuiceFX : MonoBehaviour
    {
        public static PartyJuiceFX Instance { get; private set; }
        private float _shakeTrauma;
        private float _currentFov = 72f;
        private bool _sub;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (_sub && NetworkMatchManager.Instance != null)
                NetworkMatchManager.Instance.OnBannerEvent -= HandleBannerJuice;
        }

        public void AddShake(float amount) => _shakeTrauma = Mathf.Clamp01(_shakeTrauma + amount);

        private void HandleBannerJuice(string msg)
        {
            if (msg.Contains("GOL"))
            {
                AddShake(0.65f);
                SpawnGoalConfetti();
            }
            else if (msg.Contains("KAZANDI"))
            {
                AddShake(0.8f);
                SpawnGoalConfetti();
            }
        }

        private void SpawnGoalConfetti()
        {
            Color[] cols = { new Color(1f, 0.45f, 0.12f), new Color(0.15f, 0.78f, 1f), new Color(1f, 0.85f, 0.15f), new Color(0.3f, 0.95f, 0.5f) };
            foreach (string gName in new[] { "Goal_Orange", "Goal_Blue" })
            {
                GameObject g = GameObject.Find(gName);
                if (g == null) continue;
                for (int i = 0; i < 24; i++)
                {
                    GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Destroy(p.GetComponent<Collider>());
                    p.transform.position = g.transform.position + Vector3.up * 2.2f + Random.insideUnitSphere * 1.4f;
                    p.transform.localScale = new Vector3(0.18f, 0.04f, 0.12f);
                    p.transform.rotation = Random.rotation;
                    Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    Material m = new Material(s); m.color = cols[i % cols.Length];
                    p.GetComponent<Renderer>().sharedMaterial = m;
                    StartCoroutine(AnimateConfettiPiece(p));
                }
            }
        }

        private IEnumerator AnimateConfettiPiece(GameObject piece)
        {
            Vector3 vel = new Vector3(Random.Range(-4.5f, 4.5f), Random.Range(4f, 8.5f), Random.Range(-4.5f, 4.5f));
            Vector3 rotSpd = Random.insideUnitSphere * 360f;
            float t = 0f;
            while (t < 2.2f && piece != null)
            {
                t += Time.deltaTime;
                vel.y -= 9.8f * Time.deltaTime;
                vel *= (1f - Time.deltaTime * 0.8f);
                piece.transform.position += vel * Time.deltaTime;
                piece.transform.Rotate(rotSpd * Time.deltaTime);
                yield return null;
            }
            if (piece != null) Destroy(piece);
        }

        private void LateUpdate()
        {
            if (!_sub && NetworkMatchManager.Instance != null)
            {
                NetworkMatchManager.Instance.OnBannerEvent += HandleBannerJuice;
                _sub = true;
            }

            Camera cam = Camera.main;
            if (cam == null) return;

            float targetFov = 72f;
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.SpawnManager != null)
            {
                var localObj = NetworkManager.Singleton.SpawnManager.GetLocalPlayerObject();
                if (localObj != null)
                {
                    var rb = localObj.GetComponent<Rigidbody>();
                    var motor = localObj.GetComponent<SlipperyPlayerMotor>();
                    var hose = localObj.GetComponent<WaterHoseController>();
                    float spd = rb != null ? new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z).magnitude : 0f;
                    targetFov += Mathf.Clamp(spd * 0.55f, 0f, 7.5f);
                    if (motor != null && motor.HasDonut.Value) targetFov += 3f;
                    if (hose != null && hose.IsFiring.Value) _shakeTrauma = Mathf.Max(_shakeTrauma, 0.11f);
                }
            }

            _currentFov = Mathf.Lerp(_currentFov, targetFov, Time.deltaTime * 8f);
            cam.fieldOfView = _currentFov;

            if (_shakeTrauma > 0.001f)
            {
                float mag = _shakeTrauma * _shakeTrauma * 1.4f;
                cam.transform.localRotation *= Quaternion.Euler(Random.Range(-mag, mag), Random.Range(-mag, mag), 0f);
                _shakeTrauma = Mathf.Max(0f, _shakeTrauma - Time.deltaTime * 2.2f);
            }
        }
    }
}
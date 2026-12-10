using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;
using WaterParty.Player;

namespace WaterParty.Gameplay
{
    [RequireComponent(typeof(Rigidbody))]
    public class DonutBall : NetworkBehaviour
    {
        public NetworkVariable<bool> IsCarried = new NetworkVariable<bool>(false);
        public NetworkVariable<ulong> CarrierClientId = new NetworkVariable<ulong>(ulong.MaxValue);

        private Rigidbody _rb;
        private Collider _col;
        private Transform _beacon;
        private float _pickupCooldown;
        private bool _isGolden;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _col = GetComponent<Collider>();
            _isGolden = gameObject.name.Contains("Golden");
            transform.localScale = Vector3.one * (_isGolden ? 1.55f : 1.35f);
            FixUrpMaterial();
            BuildGroundBeacon();
        }

        private void FixUrpMaterial()
        {
            var rp = GraphicsSettings.defaultRenderPipeline;
            Material baseMat = rp != null ? rp.defaultMaterial : null;
            Color targetCol = _isGolden ? new Color(1f, 0.86f, 0.12f) : new Color(1f, 0.28f, 0.55f);
            Color emitCol = _isGolden ? new Color(0.95f, 0.72f, 0.05f) : new Color(0.85f, 0.15f, 0.42f);
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                Material m = baseMat != null ? new Material(baseMat) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                m.color = targetCol;
                if (m.HasProperty("_EmissionColor"))
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", emitCol);
                }
                r.sharedMaterial = m;
            }
        }

        private void BuildGroundBeacon()
        {
            GameObject b = new GameObject("BallBeacon");
            b.transform.SetParent(transform, false);
            b.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            _beacon = b.transform;

            GameObject diamond = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(diamond.GetComponent<Collider>());
            diamond.transform.SetParent(b.transform, false);
            diamond.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
            diamond.transform.localScale = new Vector3(0.32f, 0.32f, 0.32f);

            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(sh);
            m.color = _isGolden ? new Color(1f, 0.92f, 0.2f) : new Color(0.2f, 1f, 0.9f);
            if (m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", m.color * 0.9f);
            }
            diamond.GetComponent<Renderer>().sharedMaterial = m;
        }

        public override void OnNetworkSpawn()
        {
            IsCarried.OnValueChanged += OnCarryStateChanged;
            ApplyCarryPhysics(IsCarried.Value);
        }

        public override void OnNetworkDespawn()
        {
            IsCarried.OnValueChanged -= OnCarryStateChanged;
        }

        private void OnCarryStateChanged(bool prev, bool current)
        {
            ApplyCarryPhysics(current);
        }

        private void ApplyCarryPhysics(bool carried)
        {
            if (_rb != null)
            {
                _rb.isKinematic = carried;
                if (!carried)
                {
                    _rb.linearVelocity = Vector3.zero;
                    _rb.angularVelocity = Vector3.zero;
                }
            }
            if (_col != null) _col.enabled = !carried;
            if (_beacon != null) _beacon.gameObject.SetActive(!carried);

            bool hideForLocalFpv = carried && NetworkManager.Singleton != null && CarrierClientId.Value == NetworkManager.Singleton.LocalClientId;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (_beacon != null && r.transform.IsChildOf(_beacon)) continue;
                r.shadowCastingMode = hideForLocalFpv ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            }
        }

        private void FixedUpdate()
        {
            if (!IsServer) return;
            if (_pickupCooldown > 0f) _pickupCooldown -= Time.fixedDeltaTime;

            if (!IsCarried.Value && _pickupCooldown <= 0f)
            {
                Collider[] hits = Physics.OverlapSphere(transform.position, 1.35f, ~0, QueryTriggerInteraction.Ignore);
                foreach (var h in hits)
                {
                    var motor = h.GetComponentInParent<SlipperyPlayerMotor>();
                    if (motor != null && !motor.HasDonut.Value)
                    {
                        AttachToPlayer(motor);
                        break;
                    }
                }
            }
        }

        private void LateUpdate()
        {
            if (_beacon != null && _beacon.gameObject.activeSelf)
            {
                _beacon.Rotate(Vector3.up, 180f * Time.deltaTime, Space.World);
                _beacon.localPosition = new Vector3(0f, 1.35f + Mathf.Sin(Time.time * 4.5f) * 0.18f, 0f);
            }

            if (!IsCarried.Value || NetworkManager.Singleton == null) return;
            if (NetworkManager.Singleton.ConnectedClients.TryGetValue(CarrierClientId.Value, out var client) && client.PlayerObject != null)
            {
                transform.position = client.PlayerObject.transform.position + Vector3.up * 2.15f;
                transform.rotation = client.PlayerObject.transform.rotation;
            }
        }

        public void AttachToPlayer(SlipperyPlayerMotor motor)
        {
            if (!IsServer || IsCarried.Value) return;
            IsCarried.Value = true;
            CarrierClientId.Value = motor.OwnerClientId;
            motor.HasDonut.Value = true;
        }

        public void ApplyWaterPush(Vector3 impulse, ulong shooterId)
        {
            if (!IsServer) return;
            if (IsCarried.Value)
            {
                if (shooterId != CarrierClientId.Value) KnockOff();
                return;
            }
            _rb.AddForce(impulse, ForceMode.Impulse);
        }

        public void KnockOff()
        {
            if (!IsServer || !IsCarried.Value) return;
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.ConnectedClients.TryGetValue(CarrierClientId.Value, out var client) && client.PlayerObject != null)
            {
                var motor = client.PlayerObject.GetComponent<SlipperyPlayerMotor>();
                if (motor != null) motor.HasDonut.Value = false;
            }
            IsCarried.Value = false;
            CarrierClientId.Value = ulong.MaxValue;
            _pickupCooldown = 0.85f;
            transform.position += Vector3.up * 0.4f;
            _rb.AddForce((Vector3.up * 5f) + (Random.insideUnitSphere * 3f), ForceMode.Impulse);
        }
    }
}
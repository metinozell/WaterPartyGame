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
        private float _pickupCooldown;
        private bool _isGolden;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _col = GetComponent<Collider>();
            _isGolden = gameObject.name.Contains("Golden");
            FixUrpMaterial();
        }

        private void FixUrpMaterial()
        {
            var rp = GraphicsSettings.defaultRenderPipeline;
            Material baseMat = rp != null ? rp.defaultMaterial : null;
            Color targetCol = _isGolden ? new Color(1f, 0.82f, 0.1f) : new Color(1f, 0.38f, 0.15f);
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r.sharedMaterial == null || r.sharedMaterial.shader.name.Contains("Error") || r.sharedMaterial.shader.name == "Standard")
                {
                    Material m = baseMat != null ? new Material(baseMat) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    m.color = targetCol;
                    r.sharedMaterial = m;
                }
            }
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

            bool hideForLocalFpv = carried && NetworkManager.Singleton != null && CarrierClientId.Value == NetworkManager.Singleton.LocalClientId;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = hideForLocalFpv ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            }
        }
        private void FixedUpdate()
        {
            if (!IsServer) return;
            if (_pickupCooldown > 0f) _pickupCooldown -= Time.fixedDeltaTime;

            if (!IsCarried.Value && _pickupCooldown <= 0f)
            {
                Collider[] hits = Physics.OverlapSphere(transform.position, 1.25f, ~0, QueryTriggerInteraction.Ignore);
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
            if (!IsCarried.Value || NetworkManager.Singleton == null) return;
            if (NetworkManager.Singleton.ConnectedClients.TryGetValue(CarrierClientId.Value, out var client) && client.PlayerObject != null)
            {
                transform.position = client.PlayerObject.transform.position + Vector3.up * 2.05f;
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
using Unity.Netcode;
using UnityEngine;
using WaterParty.Gameplay;

namespace WaterParty.Player
{
    [RequireComponent(typeof(Rigidbody))]
    public class WaterHoseController : NetworkBehaviour
    {
        [SerializeField] private float maxPressure = 5f;
        [SerializeField] private float selfRecoilForce = 7.5f;
        [SerializeField] private float selfDashImpulse = 1.6f;
        [SerializeField] private float streamRange = 15f;
        [SerializeField] private float enemyPushForce = 30f;
        [SerializeField] private float enemyKnockbackImpulse = 4.2f;

        public NetworkVariable<float> CurrentPressure = new NetworkVariable<float>(5f);
        public NetworkVariable<bool> IsFiring = new NetworkVariable<bool>(false);
        public NetworkVariable<bool> HasSpinShot = new NetworkVariable<bool>(false);
        public void GrantSpinShotServer() { if (IsServer) HasSpinShot.Value = true; }

        private Rigidbody _rb;
        private FirstPersonCameraRig _fpvRig;
        private Vector3 _serverAimDir = Vector3.forward;
        private bool _wasFiring;
        private bool _inHydrantZone;
        private bool _isBot; private float _lastHitRpcTime;
        private readonly System.Collections.Generic.Dictionary<Rigidbody, float> _knockCooldowns = new System.Collections.Generic.Dictionary<Rigidbody, float>();

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _fpvRig = GetComponent<FirstPersonCameraRig>();
            _isBot = GetComponent("WaterPartyBotAI") != null;
        }

        private void Update()
        {
            if (!IsOwner || _isBot) return;
            bool fire = SlipperyPlayerMotor.ReadFireHeld() && Cursor.lockState == CursorLockMode.Locked;
            Vector3 aim = _fpvRig != null ? _fpvRig.AimOrigin.forward : transform.forward;
            UpdateFiringServerRpc(fire, aim);
        }

        public void SetBotFiring(bool fire, Vector3 aimDir)
        {
            if (!IsServer) return;
            if (_isBot && WaterParty.Network.NetworkMatchManager.Instance != null && WaterParty.Network.NetworkMatchManager.Instance.BotsFrozen) { if (IsFiring.Value) IsFiring.Value = false; return; }
            _serverAimDir = aimDir.sqrMagnitude > 0.01f ? aimDir.normalized : transform.forward;
            IsFiring.Value = fire && CurrentPressure.Value > 0.02f;
        }

        [ServerRpc]
        private void UpdateFiringServerRpc(bool fire, Vector3 aimDir)
        {
            _serverAimDir = aimDir.sqrMagnitude > 0.01f ? aimDir.normalized : transform.forward;
            IsFiring.Value = fire && CurrentPressure.Value > 0.02f;
        }

        private void FixedUpdate()
        {
            if (!IsServer) return;
            if (_isBot && WaterParty.Network.NetworkMatchManager.Instance != null && WaterParty.Network.NetworkMatchManager.Instance.BotsFrozen) { if (IsFiring.Value) IsFiring.Value = false; return; }
            if (_inHydrantZone)
                CurrentPressure.Value = Mathf.Min(maxPressure, CurrentPressure.Value + (maxPressure / 1.5f) * Time.fixedDeltaTime);

            if (IsFiring.Value && CurrentPressure.Value > 0f)
            {
                CurrentPressure.Value = Mathf.Max(0f, CurrentPressure.Value - Time.fixedDeltaTime);
                if (CurrentPressure.Value <= 0f) IsFiring.Value = false;

                Vector3 recoilDir = new Vector3(-_serverAimDir.x, 0f, -_serverAimDir.z).normalized;
                if (!_wasFiring) _rb.AddForce(recoilDir * selfDashImpulse, ForceMode.VelocityChange);
                _rb.AddForce(recoilDir * selfRecoilForce, ForceMode.Acceleration);
                ApplyWaterStreamHit();
            }
            _wasFiring = IsFiring.Value;
        }

        private void ApplyWaterStreamHit()
        {
            Vector3 origin = transform.position + Vector3.up * 1.1f;
            Vector3 pushDir = new Vector3(_serverAimDir.x, 0.16f, _serverAimDir.z).normalized;

            foreach (var col in Physics.OverlapSphere(origin + _serverAimDir * 1.3f, 1.1f, ~0, QueryTriggerInteraction.Ignore))
                if (TryPushTarget(col, pushDir)) return;

            foreach (var hit in Physics.SphereCastAll(origin, 0.75f, _serverAimDir, streamRange, ~0, QueryTriggerInteraction.Ignore))
                if (TryPushTarget(hit.collider, pushDir)) return;
        }

        private bool TryPushTarget(Collider col, Vector3 pushDir)
        {
            var donut = col.GetComponentInParent<DonutBall>();
            if (donut != null) { donut.ApplyWaterPush(pushDir * 1.25f, OwnerClientId); TriggerOwnerHit(false); return true; }

            Rigidbody hitRb = col.attachedRigidbody;
            if (hitRb != null && hitRb != _rb)
            {
                Vector3 flatPush = new Vector3(pushDir.x, 0f, pushDir.z).normalized;
                hitRb.AddForce(flatPush * enemyPushForce, ForceMode.Acceleration);
                if (!_knockCooldowns.TryGetValue(hitRb, out float nextKnock) || Time.time >= nextKnock)
                {
                    _knockCooldowns[hitRb] = Time.time + 0.45f;
                    hitRb.AddForce((flatPush + Vector3.up * 0.22f).normalized * enemyKnockbackImpulse, ForceMode.Impulse);
                }
                if (hitRb.linearVelocity.y > 4.2f)
                    hitRb.linearVelocity = new Vector3(hitRb.linearVelocity.x, 4.2f, hitRb.linearVelocity.z);
                var carried = FindFirstObjectByType<DonutBall>();
                bool knockedDonut = false;
                if (carried != null && carried.IsCarried.Value)
                {
                    var netObj = hitRb.GetComponent<NetworkObject>();
                    if (netObj != null && carried.CarrierClientId.Value == netObj.OwnerClientId) { carried.KnockOff(); knockedDonut = true; }
                }
                bool triggerSpin = false;
                if (HasSpinShot.Value)
                {
                    HasSpinShot.Value = false;
                    triggerSpin = true;
                }
                var slap = hitRb.GetComponent<SlapstickCharacterFX>();
                if (slap != null) slap.ApplyWaterImpactServer(pushDir, triggerSpin);
                TriggerOwnerHit(true);
                return true;
            }
            return false;
        }

                private void TriggerOwnerHit(bool isEnemy)
        {
            if (_isBot || Time.time - _lastHitRpcTime < 0.16f) return;
            _lastHitRpcTime = Time.time;
            var send = new ClientRpcParams { Send = new ClientRpcSendParams { TargetClientIds = new[] { OwnerClientId } } };
            NotifyHitClientRpc(isEnemy, send);
        }

        [ClientRpc]
        private void NotifyHitClientRpc(bool isEnemy, ClientRpcParams rpcParams = default)
        {
            WaterParty.Core.PartyAudioSynthesizer.Instance?.PlayHit(isEnemy);
            WaterParty.UI.BroadcastScoreboardUI.Instance?.ShowHitMarker(isEnemy);
        }

        private void OnTriggerEnter(Collider other) { if (IsServer && other.name.Contains("Hydrant")) _inHydrantZone = true; }
        private void OnTriggerExit(Collider other) { if (IsServer && other.name.Contains("Hydrant")) _inHydrantZone = false; }
    }
}
using Unity.Netcode;
using WaterParty.Player;
using UnityEngine;

namespace WaterPartyGame.Player
{
    public class PivotSpringAnimator : MonoBehaviour
    {
        [SerializeField] private Transform bodyPivot;
        [SerializeField] private Transform headPivot;
        [SerializeField] private Transform hosePivot;
        [SerializeField] private Rigidbody rootRigidbody;
        [SerializeField] private WaterHoseController hoseController;

        [SerializeField] private float springStiffness = 140f;
        [SerializeField] private float springDamping = 14f;
        [SerializeField] private float bodyAccelTiltStrength = 0.85f;
        [SerializeField] private float headAccelTiltStrength = 1.25f;
        [SerializeField] private float recoilTiltAngle = 14f;
        [SerializeField] private float maxTiltAngle = 28f;
        [SerializeField] private float vibrationFrequency = 48f;
        [SerializeField] private float vibrationAngleAmplitude = 3.5f;

        private Vector3 _previousVelocity;
        private Vector2 _currentSpringAngle;
        private Vector2 _springVelocity;
        private Quaternion _hoseBaseLocalRotation;
        private Quaternion _bodyBaseLocalRotation;
        private Quaternion _headBaseLocalRotation;
        private NetworkObject _netObj;
        private bool _isBot;

        private void Awake()
        {
            _netObj = GetComponentInParent<NetworkObject>();
            _isBot = GetComponentInParent<WaterPartyBotAI>() != null;
            if (rootRigidbody == null) rootRigidbody = GetComponentInParent<Rigidbody>();
            if (hoseController == null) hoseController = GetComponentInParent<WaterHoseController>();
            if (bodyPivot != null) _bodyBaseLocalRotation = bodyPivot.localRotation;
            if (headPivot != null) _headBaseLocalRotation = headPivot.localRotation;
            if (hosePivot != null) _hoseBaseLocalRotation = hosePivot.localRotation;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0.0001f) return;

            Vector3 accelWorld = Vector3.zero;
            if (rootRigidbody != null)
            {
                Vector3 currentVel = rootRigidbody.linearVelocity;
                accelWorld = (currentVel - _previousVelocity) / dt;
                _previousVelocity = currentVel;
            }

            Vector3 localAccel = transform.InverseTransformDirection(accelWorld);
            bool isFiring = hoseController != null && hoseController.IsFiring.Value;

            float targetPitch = Mathf.Clamp(-localAccel.z * bodyAccelTiltStrength + (isFiring ? -recoilTiltAngle : 0f), -maxTiltAngle, maxTiltAngle);
            float targetRoll = Mathf.Clamp(localAccel.x * bodyAccelTiltStrength, -maxTiltAngle, maxTiltAngle);
            Vector2 targetAngle = new Vector2(targetPitch, targetRoll);

            Vector2 displacement = _currentSpringAngle - targetAngle;
            Vector2 springForce = -springStiffness * displacement - springDamping * _springVelocity;
            _springVelocity += springForce * dt;
            _currentSpringAngle += _springVelocity * dt;

            if (bodyPivot != null)
                bodyPivot.localRotation = _bodyBaseLocalRotation * Quaternion.Euler(_currentSpringAngle.x, 0f, _currentSpringAngle.y);

            if (headPivot != null)
            {
                float headScale = headAccelTiltStrength / Mathf.Max(0.01f, bodyAccelTiltStrength);
                headPivot.localRotation = _headBaseLocalRotation * Quaternion.Euler(
                    Mathf.Clamp(_currentSpringAngle.x * headScale, -maxTiltAngle, maxTiltAngle), 0f,
                    Mathf.Clamp(_currentSpringAngle.y * headScale, -maxTiltAngle, maxTiltAngle));
            }

            bool isLocalFpv = _netObj != null && _netObj.IsOwner && !_isBot;
            if (hosePivot != null && !isLocalFpv)
            {
                if (isFiring)
                {
                    float t = Time.time * vibrationFrequency;
                    hosePivot.localRotation = _hoseBaseLocalRotation * Quaternion.Euler(Mathf.Sin(t) * vibrationAngleAmplitude, Mathf.Cos(t * 1.37f) * vibrationAngleAmplitude * 0.7f, 0f);
                }
                else
                    hosePivot.localRotation = Quaternion.Slerp(hosePivot.localRotation, _hoseBaseLocalRotation, 18f * dt);
            }
        }
    }
}
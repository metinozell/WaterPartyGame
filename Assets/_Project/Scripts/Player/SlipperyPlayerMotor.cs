using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using WaterParty.Core;
using WaterParty.Network;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace WaterParty.Player
{
    [RequireComponent(typeof(Rigidbody))]
    public class SlipperyPlayerMotor : NetworkBehaviour
    {
        [SerializeField] private float moveAcceleration = 26f;
        [SerializeField] private float maxSlipSpeed = 13f;
        [SerializeField] private float iceDrag = 0.65f;

        public NetworkVariable<bool> HasDonut = new NetworkVariable<bool>(false);
        public NetworkVariable<int> TeamIndex = new NetworkVariable<int>(0);
        public NetworkVariable<int> MascotIndex = new NetworkVariable<int>(0);
        public NetworkVariable<FixedString32Bytes> PlayerDisplayName = new NetworkVariable<FixedString32Bytes>("Oyuncu");

        private Rigidbody _rb;
        private Vector2 _serverMoveInput;
        private float _serverYaw;
        private bool _isBot;

        public void ApplyArenaPhysics(float drag, float maxSpd)
        {
            iceDrag = drag;
            maxSlipSpeed = maxSpd;
            if (_rb != null) _rb.linearDamping = drag;
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.freezeRotation = true;
            _rb.linearDamping = iceDrag;
            _isBot = GetComponent("WaterPartyBotAI") != null; if (GetComponent<PlayerOverheadTag>() == null) gameObject.AddComponent<PlayerOverheadTag>(); if (GetComponent<ContactShadowGrounder>() == null) gameObject.AddComponent<ContactShadowGrounder>(); if (GetComponent<HoseVisualController>() == null) gameObject.AddComponent<HoseVisualController>();
        }

        public override void OnNetworkSpawn()
        {
            MascotIndex.OnValueChanged += (prev, cur) => ApplyMascotVisual(cur);
            ApplyMascotVisual(MascotIndex.Value);

            if (IsOwner && !_isBot)
            {
                if (PlayerPreferencesStore.MouseSensitivity < 0.15f) PlayerPreferencesStore.MouseSensitivity = 1.0f;
            SubmitProfileServerRpc(PlayerPreferencesStore.PlayerName, PlayerPreferencesStore.SelectedTeam, PlayerPreferencesStore.SelectedMascot);
            }
        }

        [ServerRpc]
        private void SubmitProfileServerRpc(FixedString32Bytes nick, int team, int mascot)
        {
            PlayerDisplayName.Value = nick;
            TeamIndex.Value = Mathf.Clamp(team, 0, 1);
            MascotIndex.Value = Mathf.Max(0, mascot);
            NetworkMatchManager.Instance?.OnPlayerProfileUpdated(this);
        }

        public void ApplyMascotVisual(int index)
        {
            Transform body = transform.Find("BodyPivot");
            if (body == null) return;
            List<Transform> mascots = new List<Transform>();
            for (int i = 0; i < body.childCount; i++)
            {
                Transform c = body.GetChild(i);
                if (c.name.StartsWith("Mascot_") || c.name == "Character3DModel") mascots.Add(c);
            }
            if (mascots.Count <= 1) return;
            int activeIdx = Mathf.Abs(index) % mascots.Count;
            for (int i = 0; i < mascots.Count; i++)
                mascots[i].gameObject.SetActive(i == activeIdx);
        }

        private void Update()
        {
            if (!IsOwner || _isBot) return;
            var rig = GetComponent<FirstPersonCameraRig>(); SendInputServerRpc(ReadMoveInput(), rig != null ? rig.Yaw : transform.eulerAngles.y);
        }

        public void SetBotInput(Vector2 move, float yaw)
        {
            if (!IsServer) return;
            _serverMoveInput = Vector2.ClampMagnitude(move, 1f);
            _serverYaw = yaw;
        }

        [ServerRpc]
        private void SendInputServerRpc(Vector2 move, float yaw)
        {
            _serverMoveInput = Vector2.ClampMagnitude(move, 1f);
            _serverYaw = yaw;
        }

        private void FixedUpdate()
        {
            if (!IsServer) return;
            if (_isBot && NetworkMatchManager.Instance != null && NetworkMatchManager.Instance.BotsFrozen) { _serverMoveInput = Vector2.zero; return; }
            transform.rotation = Quaternion.Euler(0f, _serverYaw, 0f);
            Vector3 wishDir = (transform.forward * _serverMoveInput.y + transform.right * _serverMoveInput.x).normalized;
            float speedBonus = HasDonut.Value ? 1.15f : 1f;
            _rb.AddForce(wishDir * (moveAcceleration * speedBonus), ForceMode.Acceleration);

            Vector3 flatVel = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
            float limit = maxSlipSpeed * speedBonus;
            if (flatVel.magnitude > limit)
            {
                Vector3 clamped = flatVel.normalized * limit;
                _rb.linearVelocity = new Vector3(clamped.x, _rb.linearVelocity.y, clamped.z);
            }
        }

        public static Vector2 ReadMoveInput()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null) return Vector2.zero;
            return new Vector2((kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f), (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f));
#else
            return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
        }

        public static Vector2 ReadLookDelta()
        {
            float keyYaw = 0f;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.rightArrowKey.isPressed) keyYaw += 14f;
                if (kb.leftArrowKey.isPressed) keyYaw -= 14f;
            }
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            Vector2 md = Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
            return new Vector2(md.x + keyYaw, md.y);
#else
            if (Input.GetKey(KeyCode.RightArrow)) keyYaw += 14f;
            if (Input.GetKey(KeyCode.LeftArrow)) keyYaw -= 14f;
            if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            return new Vector2(Input.GetAxis("Mouse X") * 15f + keyYaw, Input.GetAxis("Mouse Y") * 15f);
#endif
        }

        public static bool ReadFireHeld()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.leftButton.isPressed;
#else
            return Input.GetMouseButton(0);
#endif
        }

        public static bool ReadEscapePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }
    }
}
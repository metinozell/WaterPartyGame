using Unity.Netcode;
using UnityEngine;
using WaterParty.Core;
using WaterParty.UI;

namespace WaterParty.Player
{
    public class FirstPersonCameraRig : NetworkBehaviour
    {
        public Transform AimOrigin { get; private set; }
        private float _pitch;

        private void Awake()
        {
            Transform existing = transform.Find("AimOrigin");
            if (existing != null) AimOrigin = existing;
            else
            {
                GameObject go = new GameObject("AimOrigin");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, 1.58f, 0.30f);
                AimOrigin = go.transform;
            }
        }

        public override void OnNetworkSpawn()
        {
            if (!IsOwner || GetComponent("WaterPartyBotAI") != null) return;

            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject cGo = new GameObject("Main Camera");
                cGo.tag = "MainCamera";
                cam = cGo.AddComponent<Camera>();
            }
            cam.transform.SetParent(AimOrigin, false);
            cam.transform.localPosition = Vector3.zero;
            cam.transform.localRotation = Quaternion.identity;
            cam.nearClipPlane = 0.16f;
            AudioListener.volume = PlayerPreferencesStore.MasterVolume;

            Transform body = transform.Find("BodyPivot");
            if (body != null)
            {
                foreach (var r in body.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            }
        }

        private void Update()
        {
            if (!IsOwner || GetComponent("WaterPartyBotAI") != null) return;
            if (BroadcastScoreboardUI.IsAnyModalOpen) return;

            if (SlipperyPlayerMotor.ReadFireHeld() && Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            if (Cursor.lockState != CursorLockMode.Locked) return;

            Vector2 look = SlipperyPlayerMotor.ReadLookDelta() * (0.14f * PlayerPreferencesStore.MouseSensitivity);
            transform.Rotate(Vector3.up, look.x, Space.World);
            _pitch = Mathf.Clamp(_pitch - look.y, -75f, 75f);
            AimOrigin.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }
    }
}
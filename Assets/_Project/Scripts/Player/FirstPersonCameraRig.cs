using System;
using System.Reflection;
using Unity.Netcode;
using UnityEngine;
using WaterParty.Core;
using WaterParty.UI;

namespace WaterParty.Player
{
    public class FirstPersonCameraRig : NetworkBehaviour
    {
        public Transform AimOrigin { get; private set; }
        public float Yaw { get; private set; }
        private float _pitch;
        private bool _yawInit;

        private void Awake()
        {
            Transform existing = transform.Find("AimOrigin");
            if (existing != null) AimOrigin = existing;
            else
            {
                GameObject go = new GameObject("AimOrigin");
                go.transform.SetParent(transform, false);
                AimOrigin = go.transform;
            }
            AimOrigin.localPosition = new Vector3(0f, 1.56f, 0.34f);
        }

        public void SyncYawFromTransform() { Yaw = transform.eulerAngles.y; _yawInit = true; }

        public override void OnNetworkSpawn()
        {
            if (!IsOwner || GetComponent("WaterPartyBotAI") != null) return;
            SyncYawFromTransform();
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
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 500f;
            cam.fieldOfView = 64f;
            cam.allowHDR = true;
            cam.allowMSAA = true;
            cam.clearFlags = RenderSettings.skybox != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            EnableUrpCameraQuality(cam);
            AudioListener.volume = PlayerPreferencesStore.MasterVolume;
            UpdateFirstPersonBodyVisibility();
        }

        private static void EnableUrpCameraQuality(Camera cam)
        {
            Type urpCamType = Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
            if (urpCamType == null) return;
            Component data = cam.GetComponent(urpCamType) ?? cam.gameObject.AddComponent(urpCamType);
            urpCamType.GetProperty("renderPostProcessing")?.SetValue(data, true);
            PropertyInfo aaProp = urpCamType.GetProperty("antialiasing");
            if (aaProp != null && aaProp.PropertyType.IsEnum)
                aaProp.SetValue(data, Enum.ToObject(aaProp.PropertyType, 2));
        }

        private void LateUpdate()
        {
            if (!IsOwner || GetComponent("WaterPartyBotAI") != null) return;
            UpdateFirstPersonBodyVisibility();
        }

        private void UpdateFirstPersonBodyVisibility()
        {
            Transform head = transform.Find("HeadPivot");
            if (head != null)
                foreach (var r in head.GetComponentsInChildren<Renderer>(true))
                    if (r.enabled) r.enabled = false;

            float headCutY = transform.position.y + 1.18f;
            foreach (string rootName in new[] { "BodyPivot", "BackpackSocket", "VisualRoot" })
            {
                Transform part = transform.Find(rootName);
                if (part == null) continue;
                foreach (var r in part.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.GetComponentInParent<HoseVisualController>() != null && IsInsideHosePivot(r.transform)) continue;
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null && mf.sharedMesh.name == "Capsule" && r.transform.childCount == 0)
                    { r.enabled = false; continue; }
                    r.enabled = !(r.bounds.center.y > headCutY || r.bounds.max.y > (transform.position.y + 1.38f));
                }
            }
        }

        private static bool IsInsideHosePivot(Transform t)
        {
            while (t != null) { if (t.name == "HosePivot") return true; t = t.parent; }
            return false;
        }

        private void Update()
        {
            if (!IsOwner || GetComponent("WaterPartyBotAI") != null) return;
            if (BroadcastScoreboardUI.IsAnyModalOpen) return;
            if (!_yawInit) SyncYawFromTransform();

            Vector2 look = SlipperyPlayerMotor.ReadLookDelta() * (0.15f * Mathf.Max(0.2f, PlayerPreferencesStore.MouseSensitivity));
            if (Mathf.Abs(look.x) > 0.0001f || Mathf.Abs(look.y) > 0.0001f)
            {
                Yaw = Mathf.Repeat(Yaw + look.x, 360f);
                transform.rotation = Quaternion.Euler(0f, Yaw, 0f);
                _pitch = Mathf.Clamp(_pitch - look.y, -80f, 75f);
                AimOrigin.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
        }
    }
}
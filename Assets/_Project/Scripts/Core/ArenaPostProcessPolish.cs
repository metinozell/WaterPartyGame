using System;
using System.Reflection;
using UnityEngine;

namespace WaterParty.Core
{
    public static class ArenaPostProcessPolish
    {
        private static GameObject _volumeGo;

        private static readonly Color[] SkyColors =
        {
            new Color(0.32f, 0.76f, 0.98f),
            new Color(0.45f, 0.80f, 0.98f),
            new Color(0.36f, 0.74f, 0.96f)
        };

        private static readonly Color[] FogColors =
        {
            new Color(0.68f, 0.90f, 1.00f),
            new Color(0.76f, 0.91f, 0.99f),
            new Color(0.70f, 0.90f, 1.00f)
        };

        private static readonly Color[] AmbientColors =
        {
            new Color(0.56f, 0.66f, 0.76f),
            new Color(0.64f, 0.62f, 0.60f),
            new Color(0.58f, 0.70f, 0.80f)
        };

        private static readonly float[] FloorSmoothness = { 0.80f, 0.62f, 0.92f };

        public static void ApplyArenaAtmosphere(int idx)
        {
            idx = Mathf.Clamp(idx, 0, 2);
            EnsureGlobalPostProcess();

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = FogColors[idx];
            RenderSettings.fogDensity = idx == 2 ? 0.0045f : 0.0028f;
            RenderSettings.ambientLight = AmbientColors[idx];

            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = SkyColors[idx];
            }

            Light sun = UnityEngine.Object.FindFirstObjectByType<Light>();
            if (sun != null)
            {
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = 0.68f;
                sun.intensity = 1.25f;
            }

            GameObject arena = GameObject.Find("Arena");
            if (arena != null)
            {
                Transform floor = arena.transform.Find("Floor");
                if (floor != null && floor.GetComponent<Renderer>() != null)
                {
                    Material m = floor.GetComponent<Renderer>().sharedMaterial;
                    if (m != null && m.HasProperty("_Smoothness"))
                        m.SetFloat("_Smoothness", FloorSmoothness[idx]);
                }
            }
        }

        private static void EnsureGlobalPostProcess()
        {
            if (_volumeGo != null) return;
            Type volType = Type.GetType("UnityEngine.Rendering.Volume, Unity.RenderPipelines.Core.Runtime");
            Type profType = Type.GetType("UnityEngine.Rendering.VolumeProfile, Unity.RenderPipelines.Core.Runtime");
            if (volType == null || profType == null) return;

            _volumeGo = new GameObject("WaterPartyGlobalVolume");
            UnityEngine.Object.DontDestroyOnLoad(_volumeGo);
            Component vol = _volumeGo.AddComponent(volType);
            volType.GetProperty("isGlobal")?.SetValue(vol, true);
            volType.GetProperty("priority")?.SetValue(vol, 10f);

            object profile = ScriptableObject.CreateInstance(profType);
            volType.GetProperty("sharedProfile")?.SetValue(vol, profile);

            MethodInfo addComp = profType.GetMethod("Add", new[] { typeof(Type), typeof(bool) });
            if (addComp == null) return;

            Type bloomType = Type.GetType("UnityEngine.Rendering.Universal.Bloom, Unity.RenderPipelines.Universal.Runtime");
            if (bloomType != null)
            {
                object bloom = addComp.Invoke(profile, new object[] { bloomType, true });
                SetParam(bloom, "intensity", 0.42f);
                SetParam(bloom, "threshold", 0.95f);
                SetParam(bloom, "scatter", 0.60f);
            }

            Type toneType = Type.GetType("UnityEngine.Rendering.Universal.Tonemapping, Unity.RenderPipelines.Universal.Runtime");
            if (toneType != null)
            {
                object tone = addComp.Invoke(profile, new object[] { toneType, true });
                SetParam(tone, "mode", 2);
            }
        }

        private static void SetParam(object comp, string fieldName, object val)
        {
            if (comp == null) return;
            FieldInfo f = comp.GetType().GetField(fieldName, BindingFlags.Public | BindingFlags.Instance);
            if (f == null) return;
            object param = f.GetValue(comp);
            if (param == null) return;
            param.GetType().GetProperty("overrideState")?.SetValue(param, true);
            PropertyInfo vp = param.GetType().GetProperty("value");
            if (vp == null) return;
            if (vp.PropertyType.IsEnum && val is int iv)
                vp.SetValue(param, Enum.ToObject(vp.PropertyType, iv));
            else
                vp.SetValue(param, val);
        }
    }
}
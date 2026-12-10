using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

namespace WaterParty.Core
{
    public static class ArenaPostProcessPolish
    {
        private static GameObject _volumeGo;
        private static Material _skyMat;

        private static readonly Color[] SkyTintColors =
        {
            new Color(0.24f, 0.68f, 0.98f),
            new Color(0.45f, 0.78f, 0.98f),
            new Color(0.22f, 0.66f, 0.96f)
        };

        private static readonly Color[] GroundTintColors =
        {
            new Color(0.48f, 0.76f, 0.92f),
            new Color(0.76f, 0.72f, 0.66f),
            new Color(0.14f, 0.48f, 0.78f)
        };

        public static void ApplyArenaAtmosphere(int idx)
        {
            idx = Mathf.Clamp(idx, 0, 2);
            EnsureGlobalPostProcess();

            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.80f, 0.91f, 1.00f);
            RenderSettings.ambientEquatorColor = new Color(0.58f, 0.68f, 0.78f);
            RenderSettings.ambientGroundColor = new Color(0.34f, 0.42f, 0.50f);

            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                if (_skyMat == null) _skyMat = new Material(skyShader);
                if (_skyMat.HasProperty("_SkyTint")) _skyMat.SetColor("_SkyTint", SkyTintColors[idx]);
                if (_skyMat.HasProperty("_GroundColor")) _skyMat.SetColor("_GroundColor", GroundTintColors[idx]);
                if (_skyMat.HasProperty("_AtmosphereThickness")) _skyMat.SetFloat("_AtmosphereThickness", 0.85f);
                if (_skyMat.HasProperty("_Exposure")) _skyMat.SetFloat("_Exposure", 1.25f);
                RenderSettings.skybox = _skyMat;
            }

            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = RenderSettings.skybox != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
                cam.backgroundColor = SkyTintColors[idx];
                cam.farClipPlane = 500f;
            }

            Light sun = UnityEngine.Object.FindFirstObjectByType<Light>();
            if (sun != null)
            {
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = 0.72f;
                sun.intensity = 1.45f;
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
                SetParam(bloom, "intensity", 0.25f);
                SetParam(bloom, "threshold", 1.05f);
                SetParam(bloom, "scatter", 0.55f);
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
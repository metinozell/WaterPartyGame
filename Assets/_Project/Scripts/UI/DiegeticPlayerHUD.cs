using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace WaterParty.UI
{
    public class DiegeticPlayerHUD : NetworkBehaviour
    {
        private Image _ringBg;
        private Image _ringFill;
        private WaterParty.Player.WaterHoseController _hose;
        private System.Reflection.FieldInfo _pressureField;

        public override void OnNetworkSpawn()
        {
            CacheHose();
            if (IsOwner && GetComponent("WaterPartyBotAI") == null) BuildFpvCrosshair();
            
        }

        private void BuildFpvCrosshair()
        {
            GameObject cGo = new GameObject("FPV_CrosshairCanvas");
            cGo.transform.SetParent(transform, false);
            Canvas c = cGo.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 50;

            Sprite sp = CreateRingSprite();
            _ringBg = CreateRingImg(cGo.transform, "BgRing", sp, false, new Vector2(46f, 46f), new Color(0f, 0f, 0f, 0.45f));
            _ringFill = CreateRingImg(cGo.transform, "FillRing", sp, true, new Vector2(46f, 46f), new Color(0f, 0.92f, 1f, 0.9f));
        }

        private void BuildWorldRing()
        {
            GameObject cGo = new GameObject("WorldPressureCanvas");
            cGo.transform.SetParent(transform, false);
            cGo.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            cGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Canvas c = cGo.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            c.GetComponent<RectTransform>().sizeDelta = new Vector2(1.8f, 1.8f);

            Sprite sp = CreateRingSprite();
            _ringBg = CreateRingImg(cGo.transform, "BgRing", sp, false, Vector2.zero, new Color(0f, 0f, 0f, 0.4f), true);
            _ringFill = CreateRingImg(cGo.transform, "FillRing", sp, true, Vector2.zero, new Color(0f, 0.92f, 1f, 0.9f), true);
        }

        private Image CreateRingImg(Transform p, string n, Sprite sp, bool filled, Vector2 sz, Color col, bool stretch = false)
        {
            GameObject go = new GameObject(n);
            go.transform.SetParent(p, false);
            Image img = go.AddComponent<Image>();
            img.sprite = sp;
            img.color = col;
            img.raycastTarget = false;
            if (filled)
            {
                img.type = Image.Type.Filled;
                img.fillMethod = Image.FillMethod.Radial360;
                img.fillOrigin = (int)Image.Origin360.Top;
            }
            RectTransform rt = img.GetComponent<RectTransform>();
            if (stretch) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero; }
            else { rt.sizeDelta = sz; rt.anchoredPosition = Vector2.zero; }
            return img;
        }

        private void CacheHose()
        {
            foreach (var mb in GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb != null && mb.GetType().Name.Contains("WaterHose"))
                {
                    _hose = mb as WaterParty.Player.WaterHoseController;
                    _pressureField = mb.GetType().GetField("CurrentPressure");
                    break;
                }
            }
        }

        private void Update()
        {
            if (_ringFill == null) return;
            float ratio = 1f;
            if (_hose != null && _pressureField != null)
            {
                var nv = _pressureField.GetValue(_hose) as NetworkVariable<float>;
                if (nv != null) ratio = Mathf.Clamp01(nv.Value / 5f);
            }

            if (ratio <= 0.03f)
            {
                _ringFill.fillAmount = 1f;
                float blink = Mathf.PingPong(Time.time * 7f, 1f);
                _ringFill.color = Color.Lerp(new Color(1f, 0.1f, 0.15f, 0.95f), new Color(1f, 0.1f, 0.15f, 0.25f), blink);
            }
            else if (ratio < 0.35f)
            {
                _ringFill.fillAmount = ratio;
                _ringFill.color = Color.Lerp(new Color(1f, 0.15f, 0.15f, 0.95f), new Color(1f, 0.65f, 0f, 0.95f), ratio / 0.35f);
            }
            else
            {
                _ringFill.fillAmount = ratio;
                _ringFill.color = (_hose != null && _hose.HasSpinShot.Value) ? new Color(0.95f, 0.35f, 1f, 0.95f) : new Color(0f, 0.92f, 1f, 0.9f);
            }
        }

        private Sprite CreateRingSprite()
        {
            int s = 64; Texture2D t = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c);
                    t.SetPixel(x, y, (d <= s * 0.48f && d >= s * 0.33f) ? Color.white : Color.clear);
                }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
        }
    }
}
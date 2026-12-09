using UnityEngine;

namespace WaterParty.Player
{
    public class ContactShadowGrounder : MonoBehaviour
    {
        private GameObject _shadowDisc;
        private static Material _shadowMat;

        private void Start()
        {
            if (_shadowMat == null)
            {
                _shadowMat = new Material(Shader.Find("Sprites/Default"));
                int sz = 32; Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
                Vector2 c = new Vector2(15.5f, 15.5f);
                for (int y = 0; y < sz; y++)
                    for (int x = 0; x < sz; x++)
                    {
                        float a = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, y), c) / 14.5f);
                        tex.SetPixel(x, y, new Color(0f, 0f, 0f, a * a * 0.42f));
                    }
                tex.Apply();
                _shadowMat.mainTexture = tex;
            }

            _shadowDisc = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _shadowDisc.name = "ContactShadow";
            Destroy(_shadowDisc.GetComponent<Collider>());
            _shadowDisc.GetComponent<Renderer>().sharedMaterial = _shadowMat;
        }

        private void LateUpdate()
        {
            if (_shadowDisc == null) return;
            float h = Mathf.Clamp(transform.position.y, 0f, 3f);
            float scale = Mathf.Lerp(1.25f, 0.65f, h / 3f);
            _shadowDisc.transform.position = new Vector3(transform.position.x, 0.015f, transform.position.z);
            _shadowDisc.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            _shadowDisc.transform.localScale = new Vector3(scale, scale, 1f);
        }

        private void OnDestroy()
        {
            if (_shadowDisc != null) Destroy(_shadowDisc);
        }
    }
}
using System.Collections;
using Unity.Netcode;
using UnityEngine;

namespace WaterParty.Player
{
    public class PlayerOverheadTag : MonoBehaviour
    {
        private SlipperyPlayerMotor _motor;
        private NetworkObject _netObj;
        private TextMesh _textMesh;
        private TextMesh _shadowMesh;
        private GameObject _tagGo;
        private bool _isBot;

        private IEnumerator Start()
        {
            _motor = GetComponent<SlipperyPlayerMotor>();
            _netObj = GetComponent<NetworkObject>();
            _isBot = GetComponent("WaterPartyBotAI") != null;

            _tagGo = new GameObject("OverheadNameTag");
            _tagGo.transform.SetParent(transform, false);
            _tagGo.transform.localPosition = new Vector3(0f, 2.25f, 0f);

            _textMesh = CreateMesh(_tagGo.transform, Vector3.zero, 44);
            _shadowMesh = CreateMesh(_tagGo.transform, new Vector3(0.03f, -0.03f, 0.02f), 44);
            _shadowMesh.color = new Color(0.05f, 0.08f, 0.14f, 0.90f);

            HideGreyboxOuterShell();
            yield return null;
            HideGreyboxOuterShell();
        }

        private void HideGreyboxOuterShell()
        {
            bool hasChildCharacter = false;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r.transform == transform) continue;
                if (r.GetComponent<ParticleSystem>() != null || r.GetComponent<LineRenderer>() != null || r.GetComponent<TextMesh>() != null) continue;
                if (r.name == "ContactShadow") continue;
                hasChildCharacter = true;
                break;
            }

            if (!hasChildCharacter) return;

            var rootMr = GetComponent<MeshRenderer>();
            if (rootMr != null) rootMr.enabled = false;

            foreach (var mf in GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh != null && mf.sharedMesh.name == "Capsule" && mf.transform.childCount == 0)
                {
                    var mr = mf.GetComponent<MeshRenderer>();
                    if (mr != null) mr.enabled = false;
                }
            }
        }

        private static TextMesh CreateMesh(Transform parent, Vector3 offset, int size)
        {
            GameObject go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = offset;
            var tm = go.AddComponent<TextMesh>();
            tm.alignment = TextAlignment.Center;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.characterSize = 0.075f;
            tm.fontSize = size;
            tm.fontStyle = FontStyle.Bold;
            return tm;
        }

        private void LateUpdate()
        {
            if (_tagGo == null || _motor == null) return;
            if (_netObj != null && _netObj.IsOwner && !_isBot)
            {
                if (_tagGo.activeSelf) _tagGo.SetActive(false);
                return;
            }

            string rawName = _motor.PlayerDisplayName.Value.ToString();
            string label = _isBot ? "BOT" : (string.IsNullOrWhiteSpace(rawName) ? "OYUNCU" : rawName);
            _textMesh.text = label;
            _shadowMesh.text = label;
            _textMesh.color = _motor.TeamIndex.Value == 0 ? new Color(1f, 0.55f, 0.16f) : new Color(0.20f, 0.85f, 1f);

            Camera cam = Camera.main;
            if (cam != null)
                _tagGo.transform.rotation = Quaternion.LookRotation(_tagGo.transform.position - cam.transform.position);
        }
    }
}
using System.Collections;
using Unity.Netcode;
using UnityEngine;

namespace WaterParty.Gameplay
{
    public enum PowerUpType
    {
        SpinShot,
        TurboPressure,
        FoamBarrier,
        GiantDonut
    }

    public class PowerUpPickup : NetworkBehaviour
    {
        [SerializeField] private PowerUpType type = PowerUpType.SpinShot;
        [SerializeField] private float rotateSpeed = 140f;

        private void Update()
        {
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                type = Random.value < 0.55f ? PowerUpType.SpinShot : (PowerUpType)Random.Range(1, 4);
            }
            ApplyVisualStyle();
        }

        private void ApplyVisualStyle()
        {
            var r = GetComponent<Renderer>();
            if (r != null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                Material m = new Material(sh);
                m.color = type == PowerUpType.SpinShot ? new Color(0.85f, 0.25f, 1f) : new Color(0.2f, 0.95f, 0.8f);
                r.sharedMaterial = m;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsServer) return;
            NetworkObject playerNetObj = other.GetComponentInParent<NetworkObject>();
            if (playerNetObj == null || !playerNetObj.IsPlayerObject) return;

            ApplyEffect(playerNetObj);
            if (NetworkObject != null && NetworkObject.IsSpawned) NetworkObject.Despawn(true);
            else Destroy(gameObject);
        }

        private void ApplyEffect(NetworkObject player)
        {
            if (player.GetComponent("WaterPartyBotAI") == null && WaterParty.Network.NetworkMatchManager.Instance != null)
            {
                string msg = "EKLENTİ ALINDI!";
                if (type == PowerUpType.SpinShot) msg = "TOPAÇ ATIŞI ALINDI! (İLK VURUŞ DÖNDÜRÜR)";
                else if (type == PowerUpType.TurboPressure) msg = "TURBO BASINÇ ALINDI!";
                else if (type == PowerUpType.FoamBarrier) msg = "KÖPÜK BARİYERİ KURULDU!";
                else if (type == PowerUpType.GiantDonut) msg = "DEV SİMİT AKTİF!";
                WaterParty.Network.NetworkMatchManager.Instance.AnnounceToClient(player.OwnerClientId, msg);
            }

            switch (type)
            {
                case PowerUpType.SpinShot:
                    var hose = player.GetComponent<WaterParty.Player.WaterHoseController>();
                    if (hose != null) hose.GrantSpinShotServer();
                    break;
                case PowerUpType.TurboPressure:
                    Rigidbody rb = player.GetComponent<Rigidbody>();
                    if (rb != null) rb.AddForce(player.transform.forward * 14f, ForceMode.VelocityChange);
                    break;
                case PowerUpType.FoamBarrier:
                    bool isOrange = (player.OwnerClientId % 2 == 0);
                    SpawnFoamBarrier(isOrange ? new Vector3(-14.5f, 1.2f, 0f) : new Vector3(14.5f, 1.2f, 0f));
                    break;
                case PowerUpType.GiantDonut:
                    foreach (var d in Object.FindObjectsByType<DonutBall>(FindObjectsSortMode.None))
                        StartCoroutine(EnlargeDonutRoutine(d.gameObject));
                    break;
            }
        }

        private void SpawnFoamBarrier(Vector3 pos)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "FoamBarrier";
            wall.transform.position = pos;
            wall.transform.localScale = new Vector3(0.8f, 2.4f, 6.5f);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(shader);
            mat.color = new Color(0.85f, 0.97f, 1f, 0.85f);
            wall.GetComponent<Renderer>().sharedMaterial = mat;
            Destroy(wall, 5f);
        }

        private IEnumerator EnlargeDonutRoutine(GameObject donut)
        {
            if (donut == null) yield break;
            Vector3 origScale = donut.transform.localScale;
            Rigidbody rb = donut.GetComponent<Rigidbody>();
            float origMass = rb != null ? rb.mass : 1f;
            donut.transform.localScale = origScale * 1.8f;
            if (rb != null) rb.mass = origMass * 2.5f;
            yield return new WaitForSeconds(8f);
            if (donut != null) { donut.transform.localScale = origScale; if (rb != null) rb.mass = origMass; }
        }
    }
}
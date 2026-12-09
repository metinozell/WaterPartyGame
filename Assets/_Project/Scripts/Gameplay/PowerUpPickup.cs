using System.Collections;
using Unity.Netcode;
using UnityEngine;

namespace WaterParty.Gameplay
{
    public enum PowerUpType
    {
        TurboPressure,
        FoamBarrier,
        GiantDonut
    }

    public class PowerUpPickup : NetworkBehaviour
    {
        [SerializeField] private PowerUpType type = PowerUpType.TurboPressure;
        [SerializeField] private float rotateSpeed = 90f;

        private void Update()
        {
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                type = (PowerUpType)Random.Range(0, 3);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsServer) return;

            NetworkObject playerNetObj = other.GetComponentInParent<NetworkObject>();
            if (playerNetObj == null || !playerNetObj.IsPlayerObject) return;

            ApplyEffect(playerNetObj);

            if (NetworkObject != null && NetworkObject.IsSpawned)
                NetworkObject.Despawn(true);
            else
                Destroy(gameObject);
        }

        private void ApplyEffect(NetworkObject player)
        {
            switch (type)
            {
                case PowerUpType.TurboPressure:
                    Rigidbody rb = player.GetComponent<Rigidbody>();
                    if (rb != null)
                    {
                        rb.AddForce(player.transform.forward * 14f, ForceMode.VelocityChange);
                    }
                    break;

                case PowerUpType.FoamBarrier:
                    bool isOrange = (player.OwnerClientId % 2 == 0);
                    Vector3 barrierPos = isOrange ? new Vector3(-14.5f, 1.2f, 0f) : new Vector3(14.5f, 1.2f, 0f);
                    SpawnFoamBarrier(barrierPos);
                    break;

                case PowerUpType.GiantDonut:
                    foreach (GameObject go in Object.FindObjectsOfType<GameObject>())
                    {
                        if (go.name.Contains("Donut") && go.GetComponent<Rigidbody>() != null)
                        {
                            StartCoroutine(EnlargeDonutRoutine(go));
                        }
                    }
                    break;
            }
        }

        private void SpawnFoamBarrier(Vector3 pos)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "FoamBarrier";
            wall.transform.position = pos;
            wall.transform.localScale = new Vector3(0.8f, 2.4f, 6.5f);

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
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

            if (donut != null)
            {
                donut.transform.localScale = origScale;
                if (rb != null) rb.mass = origMass;
            }
        }
    }
}
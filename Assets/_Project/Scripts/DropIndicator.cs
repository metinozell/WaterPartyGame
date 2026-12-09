using Unity.Netcode;
using UnityEngine;

namespace WaterPartyGame.UI
{
    public class DropIndicator : NetworkBehaviour
    {
        [Header("Reference Settings")]
        [SerializeField] private Rigidbody donutRigidbody;
        [SerializeField] private Transform indicatorRoot;
        [SerializeField] private Material outerRingMaterial;
        [SerializeField] private Material innerRingMaterial;

        [Header("Visual Settings")]
        [SerializeField] private float activateHeight = 5.0f;
        [SerializeField] private float minActivateHeight = 1.0f;
        [SerializeField] private float maxActivateHeight = 15.0f;
        [Range(0.1f, 10.0f)] [SerializeField] private float outerRingRadius = 3.0f;
        [Range(0.1f, 5.0f)] [SerializeField] private float innerRingRadius = 1.5f;
        [Range(0.01f, 0.5f)] [SerializeField] private float minScaleFactor = 0.1f;

        [Header("Layer Settings")] [SerializeField] private LayerMask groundLayerMask = ~0;

        private Renderer outerRenderer;
        private Renderer innerRenderer;
        private bool isActive;

        private void Awake()
        {
            if (indicatorRoot != null)
            {
                outerRenderer = indicatorRoot.Find("OuterRing")?.GetComponent<Renderer>();
                innerRenderer = indicatorRoot.Find("InnerRing")?.GetComponent<Renderer>();
            }

            if (outerRenderer != null) outerRenderer.enabled = false;
            if (innerRenderer != null) innerRenderer.enabled = false;
            isActive = false;
        }

        private void Update()
        {
            if (donutRigidbody == null) return;
            float donutHeight = donutRigidbody.position.y;
            bool shouldActivate = donutHeight >= activateHeight;
            float clampedHeight = Mathf.Clamp(donutHeight, minActivateHeight, maxActivateHeight);
            UpdateIndicatorState(shouldActivate, clampedHeight);
        }

        private void UpdateIndicatorState(bool active, float height)
        {
            isActive = active;
            if (outerRenderer != null) outerRenderer.enabled = active;
            if (innerRenderer != null) innerRenderer.enabled = active;
            if (!active) return;

            float heightNormalized = Mathf.InverseLerp(minActivateHeight, maxActivateHeight, height);
            float scaleFactor = Mathf.Lerp(1.0f, minScaleFactor, heightNormalized);

            if (outerRenderer != null)
                outerRenderer.transform.localScale = new Vector3(outerRingRadius * scaleFactor,
                    outerRenderer.transform.localScale.y, outerRingRadius * scaleFactor);

            if (innerRenderer != null)
                innerRenderer.transform.localScale = new Vector3(innerRingRadius * scaleFactor,
                    innerRenderer.transform.localScale.y, innerRingRadius * scaleFactor);

            if (outerRenderer != null && outerRenderer.material != outerRingMaterial)
                outerRenderer.material = outerRingMaterial;
            if (innerRenderer != null && innerRenderer.material != innerRingMaterial)
                innerRenderer.material = innerRingMaterial;
        }

        public RaycastHit GetGroundRaycast()
        {
            if (donutRigidbody == null) return new RaycastHit();
            return Physics.Raycast(donutRigidbody.position, Vector3.down, out RaycastHit hit,
                float.MaxValue, groundLayerMask) ? hit : new RaycastHit();
        }

        public void ForceShowAtHeight(float height) => UpdateIndicatorState(true, height);

        public void ForceHide() => UpdateIndicatorState(false, 0.0f);
    }
}
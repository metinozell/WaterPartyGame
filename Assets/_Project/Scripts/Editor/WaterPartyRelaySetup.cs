#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace WaterParty.EditorTools
{
    public static class WaterPartyRelaySetup
    {
        private static AddRequest _relayReq;
        private static AddRequest _authReq;

        [MenuItem("Tools/WaterParty/Unity Relay Paketlerini Kur")]
        public static void InstallRelayPackages()
        {
            _relayReq = Client.Add("com.unity.services.relay");
            _authReq = Client.Add("com.unity.services.authentication");
            EditorApplication.update += TrackRequests;
            Debug.Log("[WaterParty] Unity Relay ve Authentication paketleri indiriliyor...");
        }

        private static void TrackRequests()
        {
            if (_relayReq != null && !_relayReq.IsCompleted) return;
            if (_authReq != null && !_authReq.IsCompleted) return;
            EditorApplication.update -= TrackRequests;
            Debug.Log("[WaterParty] Paket kurulumu tamamlandi! Simdi Edit -> Project Settings -> Services uzerinden Unity Projenizi baglayin.");
        }

        [MenuItem("Tools/WaterParty/Unity Services Baglantisini Ac")]
        public static void OpenServicesSettings()
        {
            SettingsService.OpenProjectSettings("Project/Services");
            if (string.IsNullOrEmpty(Application.cloudProjectId))
                Debug.LogWarning("[WaterParty] Henuz Unity Cloud Project ID baglanmamis. Acilan pencereden organizasyon secip 'Link project ID' butonuna basin.");
            else
                Debug.Log("[WaterParty] Unity Cloud Project ID bagli: " + Application.cloudProjectId);
        }
    }
}
#endif
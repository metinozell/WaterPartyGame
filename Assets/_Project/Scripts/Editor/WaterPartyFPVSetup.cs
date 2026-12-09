#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using WaterParty.Player;

namespace WaterParty.EditorTools
{
    public static class WaterPartyFPVSetup
    {
        [MenuItem("Tools/WaterParty/FPV Kamera ve Kontrolleri Kur")]
        public static void SetupFpv()
        {
            GameObject player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/PlayerPrefab.prefab");
            if (player == null) { Debug.LogError("PlayerPrefab bulunamadi!"); return; }
            if (player.GetComponent<FirstPersonCameraRig>() == null) player.AddComponent<FirstPersonCameraRig>();
            PrefabUtility.SavePrefabAsset(player);
            Debug.Log("[WaterParty] PlayerPrefab FPV moduna gecirildi!");
        }
    }
}
#endif
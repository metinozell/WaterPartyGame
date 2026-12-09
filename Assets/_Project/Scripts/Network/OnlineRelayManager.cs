using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

namespace WaterParty.Network
{
    public class OnlineRelayManager : MonoBehaviour
    {
        public static OnlineRelayManager Instance { get; private set; }

        public string CurrentRoomCode { get; private set; } = "";
        public string StatusText { get; private set; } = "";
        public bool IsBusy { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public async void StartOnlineHost()
        {
            if (IsBusy || NetworkManager.Singleton == null) return;
            IsBusy = true;
            CurrentRoomCode = "";
            StatusText = "ONLINE ODA OLUŞTURULUYOR...";

            var utp = NetworkManager.Singleton.GetComponent<UnityTransport>();
            try
            {
                await EnsureUgsSignedInAsync();
                Allocation allocation = await RelayService.Instance.CreateAllocationAsync(5);
                string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

                RelayServerEndpoint ep = PickEndpoint(allocation.ServerEndpoints);
                utp.SetHostRelayData(ep.Host, (ushort)ep.Port, allocation.AllocationIdBytes, allocation.Key, allocation.ConnectionData, ep.Secure);

                CurrentRoomCode = joinCode;
                GUIUtility.systemCopyBuffer = joinCode;
                StatusText = $"ODA KODU KOPYALANDI: {joinCode}";

                NetworkManager.Singleton.StartHost();
                IsBusy = false;
                return;
            }
            catch (Exception ex)
            {
                Debug.LogError("[WaterParty Relay] Oda kurma hatasi: " + ex);
                StatusText = "RELAY HATASI: " + ex.Message;
            }

            if (utp != null) utp.SetConnectionData("0.0.0.0", 7777);
            CurrentRoomCode = "YEREL:7777";
            NetworkManager.Singleton.StartHost();
            IsBusy = false;
        }

        public async void JoinOnlineGame(string codeOrIp)
        {
            if (IsBusy || NetworkManager.Singleton == null) return;
            string input = string.IsNullOrWhiteSpace(codeOrIp) ? "127.0.0.1" : codeOrIp.Trim();
            var utp = NetworkManager.Singleton.GetComponent<UnityTransport>();

            if (input.Contains(".") || input.Equals("localhost", StringComparison.OrdinalIgnoreCase))
            {
                StatusText = $"IP ADRESİNE BAĞLANILIYOR ({input})...";
                if (utp != null) utp.SetConnectionData(input, 7777);
                NetworkManager.Singleton.StartClient();
                return;
            }

            IsBusy = true;
            string joinCode = input.ToUpperInvariant();
            StatusText = $"ODA KODU DOĞRULANIYOR ({joinCode})...";

            try
            {
                await EnsureUgsSignedInAsync();
                JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(joinCode);

                RelayServerEndpoint ep = PickEndpoint(joinAllocation.ServerEndpoints);
                utp.SetClientRelayData(ep.Host, (ushort)ep.Port, joinAllocation.AllocationIdBytes, joinAllocation.Key, joinAllocation.ConnectionData, joinAllocation.HostConnectionData, ep.Secure);

                CurrentRoomCode = joinCode;
                StatusText = "ODAYA BAĞLANILIYOR...";
                NetworkManager.Singleton.StartClient();
            }
            catch (Exception ex)
            {
                Debug.LogError("[WaterParty Relay] Odaya katilma hatasi: " + ex);
                StatusText = "ODA BULUNAMADI VEYA KOD HATALI";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private static RelayServerEndpoint PickEndpoint(List<RelayServerEndpoint> endpoints)
        {
            foreach (var ep in endpoints)
                if (ep.ConnectionType == "dtls") return ep;
            return endpoints[0];
        }

        private static async Task EnsureUgsSignedInAsync()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
                await UnityServices.InitializeAsync();

            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
    }
}
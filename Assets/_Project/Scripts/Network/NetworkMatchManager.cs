using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace WaterParty.Network
{
    public enum TeamSide
    {
        Orange = 0,
        Blue = 1
    }

    public class NetworkMatchManager : NetworkBehaviour
    {
        public static NetworkMatchManager Instance { get; private set; }

        [Header("Match Settings")]
        [SerializeField] private float roundDuration = 90f;
        [SerializeField] private int roundsToWin = 2;
        [SerializeField] private float goldenDonutTriggerTime = 20f;
        [SerializeField] private float powerUpInterval = 14f;

        [Header("Prefabs")]
        [SerializeField] private GameObject donutPrefab;
        [SerializeField] private GameObject goldenDonutPrefab;
        [SerializeField] private GameObject powerUpPrefab; [SerializeField] private GameObject botPrefab; private readonly List<GameObject> _bots = new List<GameObject>(); private bool _botsEnabled = true; public bool BotsFrozen = true; public void SetBotPrefab(GameObject bp) => botPrefab = bp;

        [Header("Spawn Points")]
        [SerializeField] private Transform[] orangeSpawns;
        [SerializeField] private Transform[] blueSpawns;
        [SerializeField] private Transform[] powerUpSpawns;

        public NetworkVariable<float> RemainingTime = new NetworkVariable<float>(90f);
        public NetworkVariable<int> OrangeScore = new NetworkVariable<int>(0);
        public NetworkVariable<int> BlueScore = new NetworkVariable<int>(0);
        public NetworkVariable<int> OrangeRounds = new NetworkVariable<int>(0);
        public NetworkVariable<int> BlueRounds = new NetworkVariable<int>(0);
        public NetworkVariable<bool> IsGoldenGoal = new NetworkVariable<bool>(false);
        public NetworkVariable<bool> GoldenDonutActive = new NetworkVariable<bool>(false);
        public NetworkVariable<int> MatchWinnerTeam = new NetworkVariable<int>(-1);
        public NetworkVariable<bool> IsCountdownFreeze = new NetworkVariable<bool>(false);
        private Coroutine _countdownCo;

        public event System.Action<string> OnBannerEvent;

        private readonly List<GameObject> _activeDonuts = new List<GameObject>();
        private float _powerUpTimer;
        private bool _roundResetting;
        private bool _matchEnded;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this; if (GetComponent<WaterParty.Core.ArenaThemeManager>() == null) gameObject.AddComponent<WaterParty.Core.ArenaThemeManager>();
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;

            NetworkManager.Singleton.OnClientConnectedCallback += HandleClientConnected;
            StartNewRound();
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer && NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.OnClientConnectedCallback -= HandleClientConnected;
            }
        }

        private void HandleClientConnected(ulong clientId)
        {
            if (!IsServer) return;
            RepositionPlayer(clientId);
        }

        private void Update()
        {
            if (!IsServer || _roundResetting || _matchEnded) return;

            if (!IsGoldenGoal.Value)
            {
                RemainingTime.Value = Mathf.Max(0f, RemainingTime.Value - Time.deltaTime);

                if (RemainingTime.Value <= goldenDonutTriggerTime && !GoldenDonutActive.Value)
                {
                    SpawnGoldenDonut();
                }

                if (RemainingTime.Value <= 0f)
                {
                    EvaluateRoundEnd();
                }
            }

            _powerUpTimer += Time.deltaTime;
            if (_powerUpTimer >= powerUpInterval)
            {
                _powerUpTimer = 10f;
                SpawnRandomPowerUp();
            }
        }

                public void RestartMatch()
        {
            if (!IsServer) return;
            OrangeRounds.Value = 0;
            BlueRounds.Value = 0;
            MatchWinnerTeam.Value = -1;
            _matchEnded = false;
            StartNewRound();
        }

        private void StartNewRound()
        {
            _roundResetting = false;
            RemainingTime.Value = roundDuration;
            OrangeScore.Value = 0;
            BlueScore.Value = 0;
            IsGoldenGoal.Value = false;
            GoldenDonutActive.Value = false;
            _powerUpTimer = 10f;

            EnsureBots(); ResetAllPlayers(); if (_countdownCo != null) StopCoroutine(_countdownCo); _countdownCo = StartCoroutine(RoundCountdownCo());
            RespawnMainDonut();
            ShowBannerClientRpc("RAUNT BAŞLADI!");
        }

        public void OnGoalScored(TeamSide defendingTeam, bool isCrownedGoal)
        {
            if (!IsServer || _roundResetting || _matchEnded) return;

            TeamSide scoringTeam = defendingTeam == TeamSide.Orange ? TeamSide.Blue : TeamSide.Orange;
            int points = isCrownedGoal ? 2 : 1;

            if (scoringTeam == TeamSide.Orange)
                OrangeScore.Value += points;
            else
                BlueScore.Value += points;

            string banner = isCrownedGoal ? "TAÇLI GOL +2!" : "ŞUT GOLÜ +1!";
            ShowBannerClientRpc(banner);

            if (IsGoldenGoal.Value)
            {
                CompleteRoundForTeam(scoringTeam);
                return;
            }

            StartCoroutine(ResetAfterGoalRoutine());
        }

        private IEnumerator ResetAfterGoalRoutine()
        {
            _roundResetting = true;
            yield return new WaitForSeconds(3f);

            EnsureBots(); ResetAllPlayers(); if (_countdownCo != null) StopCoroutine(_countdownCo); _countdownCo = StartCoroutine(RoundCountdownCo());
            RespawnMainDonut();
            if (GoldenDonutActive.Value)
            {
                SpawnGoldenDonut(announce: false);
            }
            _roundResetting = false;
        }

        private void EvaluateRoundEnd()
        {
            if (OrangeScore.Value == BlueScore.Value)
            {
                IsGoldenGoal.Value = true;
                ShowBannerClientRpc("ALTIN GOL UZATMASI!");
                return;
            }

            TeamSide winner = OrangeScore.Value > BlueScore.Value ? TeamSide.Orange : TeamSide.Blue;
            CompleteRoundForTeam(winner);
        }

        private void CompleteRoundForTeam(TeamSide winner)
        {
            if (winner == TeamSide.Orange)
                OrangeRounds.Value++;
            else
                BlueRounds.Value++;

            if (OrangeRounds.Value >= roundsToWin || BlueRounds.Value >= roundsToWin)
            {
                MatchWinnerTeam.Value = winner == TeamSide.Orange ? 0 : 1;
                _matchEnded = true;
                string winText = winner == TeamSide.Orange ? "TURUNCU TAKIM KAZANDI!" : "MAVİ TAKIM KAZANDI!";
                ShowBannerClientRpc(winText);
                return;
            }

            string roundText = winner == TeamSide.Orange ? "RAUNT TURUNCU TAKIMIN!" : "RAUNT MAVİ TAKIMIN!";
            ShowBannerClientRpc(roundText);
            StartCoroutine(NextRoundRoutine());
        }

        private IEnumerator NextRoundRoutine()
        {
            _roundResetting = true;
            yield return new WaitForSeconds(3.5f);
            StartNewRound();
        }

        private void ClearDonuts()
        {
            for (int i = _activeDonuts.Count - 1; i >= 0; i--)
            {
                if (_activeDonuts[i] != null)
                {
                    var netObj = _activeDonuts[i].GetComponent<NetworkObject>();
                    if (netObj != null && netObj.IsSpawned) netObj.Despawn(true);
                    else Destroy(_activeDonuts[i]);
                }
            }
            _activeDonuts.Clear();
        }

        private void RespawnMainDonut()
        {
            ClearDonuts();
            if (donutPrefab == null) return;

            GameObject donut = Instantiate(donutPrefab, new Vector3(0f, 1.5f, 0f), Quaternion.identity);
            var netObj = donut.GetComponent<NetworkObject>();
            if (netObj != null) netObj.Spawn(true);
            _activeDonuts.Add(donut);
        }

        private void SpawnGoldenDonut(bool announce = true)
        {
            GoldenDonutActive.Value = true;
            GameObject prefabToUse = goldenDonutPrefab != null ? goldenDonutPrefab : donutPrefab;
            if (prefabToUse == null) return;

            GameObject golden = Instantiate(prefabToUse, new Vector3(0f, 5f, 0f), Quaternion.identity);
            var netObj = golden.GetComponent<NetworkObject>();
            if (netObj != null) netObj.Spawn(true);
            _activeDonuts.Add(golden);

            if (announce)
            {
                ShowBannerClientRpc("ALTIN SİMİT SAHADA!");
            }
        }

        private void SpawnRandomPowerUp()
        {
            if (powerUpPrefab == null || powerUpSpawns == null || powerUpSpawns.Length == 0) return;

            Transform spot = powerUpSpawns[Random.Range(0, powerUpSpawns.Length)];
            if (spot == null) return;

            GameObject pu = Instantiate(powerUpPrefab, spot.position + Vector3.up * 1f, Quaternion.identity);
            var netObj = pu.GetComponent<NetworkObject>();
            if (netObj != null) netObj.Spawn(true);
        }

                        private void LateUpdate()
        {
            if (!IsServer) return;
            bool bPressed = false;
#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.bKey.wasPressedThisFrame) bPressed = true;
#else
            if (Input.GetKeyDown(KeyCode.B)) bPressed = true;
#endif
            if (!bPressed) return;
            BotsFrozen = !BotsFrozen; ShowBannerClientRpc(BotsFrozen ? "BOTLAR SABİT" : "BOTLAR HAREKETLİ");
        }
                public void OnPlayerProfileUpdated(WaterParty.Player.SlipperyPlayerMotor motor)
        {
            if (!IsServer || motor == null) return;
            bool isOr = motor.TeamIndex.Value == 0;
            Transform[] sp = isOr ? orangeSpawns : blueSpawns;
            if (sp != null && sp.Length > 0 && sp[0] != null)
            {
                motor.transform.position = sp[0].position;
                motor.transform.rotation = sp[0].rotation;
            }
            RebuildBalancedBots();
        }

        private void RebuildBalancedBots()
        {
            for (int i = _bots.Count - 1; i >= 0; i--)
            {
                if (_bots[i] != null)
                {
                    var no = _bots[i].GetComponent<NetworkObject>();
                    if (no != null && no.IsSpawned) no.Despawn(true);
                    else Destroy(_bots[i]);
                }
            }
            _bots.Clear();
            EnsureBots();
        }
                private System.Collections.IEnumerator RoundCountdownCo()
        {
            IsCountdownFreeze.Value = true;
            ShowBannerClientRpc("3");
            yield return new WaitForSeconds(0.85f);
            ShowBannerClientRpc("2");
            yield return new WaitForSeconds(0.85f);
            ShowBannerClientRpc("1");
            yield return new WaitForSeconds(0.85f);
            IsCountdownFreeze.Value = false;
            ShowBannerClientRpc("BAŞLA!");
        }

        private void EnsureBots()
        {
            if (!IsServer || !_botsEnabled || botPrefab == null || _bots.Count > 0) return;
            int humanTeam = 0; foreach (var pm in FindObjectsByType<WaterParty.Player.SlipperyPlayerMotor>(FindObjectsSortMode.None)) if (pm.GetComponent("WaterPartyBotAI") == null) { humanTeam = pm.TeamIndex.Value; break; } int[] teams = humanTeam == 0 ? new[] { 0, 0, 1, 1, 1 } : new[] { 0, 0, 0, 1, 1 }; int[] slots = humanTeam == 0 ? new[] { 1, 2, 0, 1, 2 } : new[] { 0, 1, 2, 1, 2 };
            
            for (int i = 0; i < teams.Length; i++)
            {
                bool isOr = teams[i] == 0;
                Transform[] sp = isOr ? orangeSpawns : blueSpawns;
                Vector3 pos = (sp != null && sp.Length > slots[i] && sp[slots[i]] != null) ? sp[slots[i]].position : new Vector3(isOr ? -5f : 5f, 1f, (slots[i] - 1) * 3f);
                Quaternion rot = Quaternion.Euler(0f, isOr ? 90f : -90f, 0f);
                GameObject b = Instantiate(botPrefab, pos, rot);
                var motor = b.GetComponent<WaterParty.Player.SlipperyPlayerMotor>();
                if (motor != null) { motor.TeamIndex.Value = teams[i]; motor.MascotIndex.Value = i + 1; }
                b.GetComponent<NetworkObject>()?.Spawn(true);
                _bots.Add(b);
            }
        }
        private void ResetAllPlayers()
        {
            if (NetworkManager.Singleton == null) return;
            foreach (ulong clientId in NetworkManager.Singleton.ConnectedClientsIds)
            {
                RepositionPlayer(clientId);
            }
        }

        private void RepositionPlayer(ulong clientId)
        {
            if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client)) return;
            if (client.PlayerObject == null) return;

            bool isOrange = (clientId % 2 == 0);
            int slot = (int)(clientId / 2);

            Transform[] list = isOrange ? orangeSpawns : blueSpawns;
            Vector3 targetPos = isOrange ? new Vector3(-8f, 1f, (slot - 1) * 4f) : new Vector3(8f, 1f, (slot - 1) * 4f);
            Quaternion targetRot = isOrange ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.Euler(0f, -90f, 0f);

            if (list != null && list.Length > 0 && list[slot % list.Length] != null)
            {
                targetPos = list[slot % list.Length].position;
                targetRot = list[slot % list.Length].rotation;
            }

            Transform playerTf = client.PlayerObject.transform;
            playerTf.SetPositionAndRotation(targetPos, targetRot);

            Rigidbody rb = playerTf.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }

        public void AnnounceToClient(ulong clientId, string message)
        {
            if (!IsServer) return;
            var send = new ClientRpcParams { Send = new ClientRpcSendParams { TargetClientIds = new[] { clientId } } };
            ShowTargetedBannerClientRpc(message, send);
        }

        [ClientRpc]
        private void ShowTargetedBannerClientRpc(string message, ClientRpcParams rpcParams = default)
        {
            OnBannerEvent?.Invoke(message);
        }

        [ClientRpc]
        private void ShowBannerClientRpc(string message)
        {
            OnBannerEvent?.Invoke(message);
        }

        public void SetReferences(
            GameObject mainDonut,
            GameObject goldenDonut,
            GameObject powerUp,
            Transform[] orange,
            Transform[] blue,
            Transform[] powerUps)
        {
            donutPrefab = mainDonut;
            goldenDonutPrefab = goldenDonut;
            powerUpPrefab = powerUp;
            orangeSpawns = orange;
            blueSpawns = blue;
            powerUpSpawns = powerUps;
        }
    }
}

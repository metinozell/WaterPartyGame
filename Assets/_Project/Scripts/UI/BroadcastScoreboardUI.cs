using System;
using System.Collections;
using System.Reflection;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WaterParty.Core;
using WaterParty.Network;
using WaterParty.Player;

namespace WaterParty.UI
{
    public class BroadcastScoreboardUI : MonoBehaviour
    {
        public static BroadcastScoreboardUI Instance { get; private set; } public static bool IsAnyModalOpen { get; private set; } private Text _hitMarkerTxt; private float _hitMarkerTimer;
        public static string[] MascotNames = { "MASKOT 1", "MASKOT 2", "MASKOT 3", "MASKOT 4" };

        private Text _oScore, _bScore, _timer, _rounds, _banner, _winTitle, _winSub, _arenaLbl;
        private Text _teamBtnTxt, _mascotBtnTxt, _menuArenaBtnTxt, _sensValTxt, _volValTxt, _statusLbl, _hudRoomLbl, _escRoomLbl;
        private GameObject _hudRoot, _mainMenuPanel, _settingsPanel, _winPanel, _restartBtn;
        private InputField _nameInput, _ipInput;
        private Coroutine _co;
        private bool _sub, _settingsOpen;
        private float _connectTimer;

        private void Awake()
        {
            if (FindFirstObjectByType<PartyAudioSynthesizer>() == null) gameObject.AddComponent<PartyAudioSynthesizer>();
            if (FindFirstObjectByType<PartyJuiceFX>() == null) gameObject.AddComponent<PartyJuiceFX>();
            if (FindFirstObjectByType<OnlineRelayManager>() == null) gameObject.AddComponent<OnlineRelayManager>();
            AudioListener.volume = PlayerPreferencesStore.MasterVolume;

            var es = FindFirstObjectByType<EventSystem>();
            if (es == null) es = new GameObject("EventSystem").AddComponent<EventSystem>();
            if (es.GetComponent<BaseInputModule>() == null)
            {
                var t = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
                if (t != null)
                {
                    var m = es.gameObject.AddComponent(t);
                    t.GetMethod("AssignDefaultActions", BindingFlags.Public | BindingFlags.Instance)?.Invoke(m, null);
                }
                else es.gameObject.AddComponent<StandaloneInputModule>();
            }
        }

        private void Start() { Build(); TrySub(); }
        private void TrySub() { if (!_sub && NetworkMatchManager.Instance != null) { NetworkMatchManager.Instance.OnBannerEvent += OnBanner; _sub = true; } }
        private void OnDestroy() { if (_sub && NetworkMatchManager.Instance != null) NetworkMatchManager.Instance.OnBannerEvent -= OnBanner; }

        private void Update()
        {
            if (_mainMenuPanel == null) return;
            TrySub();

            var rm = OnlineRelayManager.Instance;
            if (_statusLbl != null && rm != null && !string.IsNullOrEmpty(rm.StatusText))
                _statusLbl.text = rm.StatusText;

            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsClient && !NetworkManager.Singleton.IsConnectedClient && !NetworkManager.Singleton.IsServer && (rm == null || !rm.IsBusy))
            {
                _connectTimer += Time.deltaTime;
                if (_connectTimer > 7f)
                {
                    _connectTimer = 0f;
                    NetworkManager.Singleton.Shutdown();
                    if (_statusLbl != null) _statusLbl.text = "SUNUCU BULUNAMADI VEYA ZAMAN AŞIMI";
                }
            }
            else if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsConnectedClient)
            {
                _connectTimer = 0f;
            }

            bool connected = NetworkManager.Singleton != null && (NetworkManager.Singleton.IsServer || NetworkManager.Singleton.IsConnectedClient);
            if (!connected)
            {
                _settingsOpen = false;
                _mainMenuPanel.SetActive(true);
                _settingsPanel.SetActive(false);
                _winPanel.SetActive(false);
                _hudRoot.SetActive(false);
            }
            else
            {
                _mainMenuPanel.SetActive(false);
                _hudRoot.SetActive(true);

                var m = NetworkMatchManager.Instance;
                int win = m != null ? m.MatchWinnerTeam.Value : -1;

                if (win < 0 && SlipperyPlayerMotor.ReadEscapePressed())
                    _settingsOpen = !_settingsOpen;

                _settingsPanel.SetActive(_settingsOpen && win < 0);

                if (win >= 0)
                {
                    _winPanel.SetActive(true);
                    _winTitle.text = win == 0 ? "TURUNCU TAKIM ŞAMPİYON!" : "MAVİ TAKIM ŞAMPİYON!";
                    _winTitle.color = win == 0 ? new Color(1f, 0.45f, 0.15f) : new Color(0.2f, 0.75f, 1f);
                    _winSub.text = $"RAUNT SKORU: {m.OrangeRounds.Value} - {m.BlueRounds.Value}";
                    if (_restartBtn != null) _restartBtn.SetActive(NetworkManager.Singleton.IsServer);
                }
                else _winPanel.SetActive(false);

                string rc = rm != null ? rm.CurrentRoomCode : "";
                if (_hudRoomLbl != null) _hudRoomLbl.text = string.IsNullOrEmpty(rc) ? "" : $"ODA KODU: {rc}";
                if (_escRoomLbl != null) _escRoomLbl.text = string.IsNullOrEmpty(rc) ? "ODA KODU: -" : $"ODA KODU: {rc}";

                if (_hitMarkerTxt != null && _hitMarkerTimer > 0f) { _hitMarkerTimer -= Time.deltaTime; if (_hitMarkerTimer <= 0f) _hitMarkerTxt.gameObject.SetActive(false); } UpdateScoreboard(m);
            }

            IsAnyModalOpen = _mainMenuPanel.activeSelf || _settingsPanel.activeSelf || _winPanel.activeSelf;
            if (IsAnyModalOpen)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }
                public void ShowHitMarker(bool isEnemy)
        {
            if (_hitMarkerTxt == null) return;
            _hitMarkerTxt.color = isEnemy ? new Color(1f, 0.35f, 0.15f) : new Color(0.25f, 0.95f, 1f);
            _hitMarkerTxt.gameObject.SetActive(true);
            _hitMarkerTimer = 0.16f;
        }

        private void UpdateScoreboard(NetworkMatchManager m)
        {
            if (m == null) return;
            _oScore.text = m.OrangeScore.Value.ToString();
            _bScore.text = m.BlueScore.Value.ToString();
            _rounds.text = $"R:{m.OrangeRounds.Value} - {m.BlueRounds.Value}";
            if (_arenaLbl != null && ArenaThemeManager.Instance != null)
            {
                int ai = Mathf.Clamp(ArenaThemeManager.Instance.CurrentArena.Value, 0, 2);
                _arenaLbl.text = $"ARENA: {ArenaThemeManager.ArenaNames[ai]}  ([1] [2] [3])";
            }

            if (m.IsGoldenGoal.Value) { _timer.text = "ALTIN GOL"; _timer.color = new Color(1f, 0.84f, 0f); }
            else
            {
                float t = m.RemainingTime.Value;
                _timer.text = $"{Mathf.FloorToInt(t / 60f):00}:{Mathf.FloorToInt(t % 60f):00}";
                _timer.color = t <= 20f ? new Color(1f, 0.84f, 0f) : Color.white;
            }
        }

        private void OnBanner(string msg)
        {
            if (msg.Contains("GOL")) PartyAudioSynthesizer.Instance?.PlayGoal();
            else if (msg.Contains("KAZANDI")) PartyAudioSynthesizer.Instance?.PlayWin();
            if (_co != null) StopCoroutine(_co);
            _co = StartCoroutine(BannerCo(msg));
        }

        private IEnumerator BannerCo(string msg) { _banner.text = msg; _banner.gameObject.SetActive(true); yield return new WaitForSeconds(1.8f); _banner.gameObject.SetActive(false); }

        private void Build()
        {
            var c = gameObject.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 100;
            var s = gameObject.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920f, 1080f);
            gameObject.AddComponent<GraphicRaycaster>();
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");

            _hudRoot = new GameObject("MatchHUD", typeof(RectTransform)); _hudRoot.transform.SetParent(transform, false);
            var hRt = _hudRoot.GetComponent<RectTransform>(); hRt.anchorMin = Vector2.zero; hRt.anchorMax = Vector2.one; hRt.offsetMin = Vector2.zero; hRt.offsetMax = Vector2.zero;

            var bar = Panel(_hudRoot.transform, new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(540f, 58f), new Color(0.08f, 0.1f, 0.14f, 0.88f));
            _oScore = Lbl(bar.transform, f, "0", 30, new Vector2(-190f, 0f), new Color(1f, 0.45f, 0.15f));
            _timer = Lbl(bar.transform, f, "01:30", 26, new Vector2(0f, 8f), Color.white);
            _rounds = Lbl(bar.transform, f, "R:0 - 0", 14, new Vector2(0f, -16f), new Color(0.75f, 0.82f, 0.9f));
            _bScore = Lbl(bar.transform, f, "0", 30, new Vector2(190f, 0f), new Color(0.2f, 0.75f, 1f));
            _arenaLbl = Lbl(_hudRoot.transform, f, "", 14, new Vector2(0f, 462f), new Color(0.9f, 0.95f, 1f));

            _hudRoomLbl = Lbl(_hudRoot.transform, f, "", 18, new Vector2(-720f, 502f), new Color(0.25f, 0.92f, 1f));
            _hudRoomLbl.alignment = TextAnchor.MiddleLeft;
            _hudRoomLbl.GetComponent<RectTransform>().sizeDelta = new Vector2(420f, 44f);

            Lbl(_hudRoot.transform, f, "WASD: Kay  |  Sol Tık: Su Sık  |  B: Bot Hareket  |  1-2-3: Arena  |  ESC: Ayarlar", 14, new Vector2(0f, -510f), new Color(1f, 1f, 1f, 0.75f));

            _banner = Lbl(_hudRoot.transform, f, "", 44, new Vector2(0f, 260f), new Color(1f, 0.88f, 0.2f));
            _banner.gameObject.SetActive(false); _hitMarkerTxt = Lbl(_hudRoot.transform, f, "X", 30, Vector2.zero, new Color(1f, 0.35f, 0.15f)); _hitMarkerTxt.gameObject.SetActive(false);

            BuildMainMenu(f);
            BuildSettingsMenu(f);

            _winPanel = Panel(transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 270f), new Color(0.06f, 0.08f, 0.12f, 0.94f));
            _winTitle = Lbl(_winPanel.transform, f, "", 38, new Vector2(0f, 60f), Color.white);
            _winSub = Lbl(_winPanel.transform, f, "", 22, new Vector2(0f, 5f), new Color(0.85f, 0.9f, 0.95f));
            _restartBtn = Btn(_winPanel.transform, f, "YENİDEN OYNA", new Vector2(0f, -68f), new Vector2(260f, 46f), new Color(0.18f, 0.78f, 0.42f), () => NetworkMatchManager.Instance?.RestartMatch());
            _winPanel.SetActive(false);
        }

        private void BuildMainMenu(Font f)
        {
            _mainMenuPanel = Panel(transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920f, 1080f), new Color(0.05f, 0.09f, 0.16f, 0.86f));
            var card = Panel(_mainMenuPanel.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 690f), new Color(0.08f, 0.12f, 0.20f, 0.96f));

            Lbl(card.transform, f, "WATER PARTY", 52, new Vector2(0f, 285f), new Color(0.22f, 0.88f, 1f));
            Lbl(card.transform, f, "TAZYİKLİ SU ARENASI", 18, new Vector2(0f, 238f), new Color(0.8f, 0.88f, 0.95f));

            Lbl(card.transform, f, "OYUNCU ADI", 15, new Vector2(-180f, 180f), Color.white);
            _nameInput = CreateInput(card.transform, f, PlayerPreferencesStore.PlayerName, new Vector2(105f, 180f), new Vector2(280f, 40f));

            Lbl(card.transform, f, "TAKIM SEÇİMİ", 15, new Vector2(-180f, 122f), Color.white);
            var teamBtn = Btn(card.transform, f, "", new Vector2(105f, 122f), new Vector2(280f, 42f), new Color(1f, 0.45f, 0.15f), () =>
            {
                PlayerPreferencesStore.SelectedTeam = (PlayerPreferencesStore.SelectedTeam + 1) % 2;
                RefreshMenuLabels();
            });
            _teamBtnTxt = teamBtn.GetComponentInChildren<Text>();

            Lbl(card.transform, f, "MASKOT SEÇİMİ", 15, new Vector2(-180f, 64f), Color.white);
            var mascotBtn = Btn(card.transform, f, "", new Vector2(105f, 64f), new Vector2(280f, 42f), new Color(0.22f, 0.55f, 0.85f), () =>
            {
                PlayerPreferencesStore.SelectedMascot = (PlayerPreferencesStore.SelectedMascot + 1) % Mathf.Max(1, MascotNames.Length);
                RefreshMenuLabels();
            });
            _mascotBtnTxt = mascotBtn.GetComponentInChildren<Text>();

            Lbl(card.transform, f, "BAŞLANGIÇ ARENASI", 15, new Vector2(-180f, 6f), Color.white);
            var arenaBtn = Btn(card.transform, f, "", new Vector2(105f, 6f), new Vector2(280f, 42f), new Color(0.25f, 0.65f, 0.58f), () =>
            {
                PlayerPreferencesStore.SelectedArena = (PlayerPreferencesStore.SelectedArena + 1) % 3;
                RefreshMenuLabels();
            });
            _menuArenaBtnTxt = arenaBtn.GetComponentInChildren<Text>();

            Btn(card.transform, f, "ODA KUR (HOST BAŞLAT)", new Vector2(0f, -72f), new Vector2(460f, 54f), new Color(0.16f, 0.78f, 0.42f), () =>
            {
                PlayerPreferencesStore.PlayerName = _nameInput.text;
                OnlineRelayManager.Instance?.StartOnlineHost();
            });

            _ipInput = CreateInput(card.transform, f, PlayerPreferencesStore.JoinIp, new Vector2(-115f, -146f), new Vector2(220f, 46f));
            Btn(card.transform, f, "ODAYA KATIL (CLIENT)", new Vector2(115f, -146f), new Vector2(220f, 46f), new Color(0.18f, 0.68f, 0.96f), () =>
            {
                PlayerPreferencesStore.PlayerName = _nameInput.text;
                PlayerPreferencesStore.JoinIp = _ipInput.text;
                _connectTimer = 0f;
                OnlineRelayManager.Instance?.JoinOnlineGame(PlayerPreferencesStore.JoinIp);
            });

            _statusLbl = Lbl(card.transform, f, "", 15, new Vector2(0f, -198f), new Color(1f, 0.78f, 0.25f));
            Btn(card.transform, f, "OYUNDAN ÇIK", new Vector2(0f, -245f), new Vector2(240f, 42f), new Color(0.75f, 0.22f, 0.25f), () =>
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            });

            RefreshMenuLabels();
        }

        private void RefreshMenuLabels()
        {
            if (_teamBtnTxt != null)
            {
                bool isOr = PlayerPreferencesStore.SelectedTeam == 0;
                _teamBtnTxt.text = isOr ? "TURUNCU TAKIM" : "MAVİ TAKIM";
                _teamBtnTxt.transform.parent.GetComponent<Image>().color = isOr ? new Color(1f, 0.45f, 0.15f) : new Color(0.18f, 0.68f, 0.96f);
            }
            if (_mascotBtnTxt != null)
            {
                int idx = PlayerPreferencesStore.SelectedMascot % Mathf.Max(1, MascotNames.Length);
                _mascotBtnTxt.text = MascotNames[idx];
            }
            if (_menuArenaBtnTxt != null)
            {
                string[] shortArenas = { "OTO YIKAMA", "DEV MUTFAK", "BUZUL GEMİSİ" };
                _menuArenaBtnTxt.text = shortArenas[Mathf.Clamp(PlayerPreferencesStore.SelectedArena, 0, 2)];
            }
        }

        private void BuildSettingsMenu(Font f)
        {
            _settingsPanel = Panel(transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 460f), new Color(0.06f, 0.09f, 0.15f, 0.95f));
            Lbl(_settingsPanel.transform, f, "AYARLAR & DURAKLAT", 30, new Vector2(0f, 180f), Color.white);

            _sensValTxt = Lbl(_settingsPanel.transform, f, $"FARE HASSASİYETİ: {PlayerPreferencesStore.MouseSensitivity:F1}", 17, new Vector2(0f, 118f), Color.white);
            CreateSlider(_settingsPanel.transform, new Vector2(0f, 84f), 0.2f, 3.0f, PlayerPreferencesStore.MouseSensitivity, v =>
            {
                PlayerPreferencesStore.MouseSensitivity = v;
                _sensValTxt.text = $"FARE HASSASİYETİ: {v:F1}";
            });

            _volValTxt = Lbl(_settingsPanel.transform, f, $"SES SEVİYESİ: %{Mathf.RoundToInt(PlayerPreferencesStore.MasterVolume * 100f)}", 17, new Vector2(0f, 34f), Color.white);
            CreateSlider(_settingsPanel.transform, new Vector2(0f, 0f), 0f, 1f, PlayerPreferencesStore.MasterVolume, v =>
            {
                PlayerPreferencesStore.MasterVolume = v;
                _volValTxt.text = $"SES SEVİYESİ: %{Mathf.RoundToInt(v * 100f)}";
            });

            _escRoomLbl = Lbl(_settingsPanel.transform, f, "ODA KODU: -", 16, new Vector2(-105f, -42f), new Color(0.25f, 0.92f, 1f));
            Btn(_settingsPanel.transform, f, "KOPYALA", new Vector2(125f, -42f), new Vector2(130f, 34f), new Color(0.22f, 0.55f, 0.85f), () =>
            {
                string code = OnlineRelayManager.Instance?.CurrentRoomCode;
                if (!string.IsNullOrEmpty(code)) { GUIUtility.systemCopyBuffer = code; _escRoomLbl.text = $"KOPYALANDI: {code}"; }
            });

            Btn(_settingsPanel.transform, f, "DEVAM ET", new Vector2(0f, -96f), new Vector2(280f, 46f), new Color(0.16f, 0.78f, 0.42f), () =>
            {
                _settingsOpen = false;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            });

            Btn(_settingsPanel.transform, f, "ANA MENÜYE DÖN", new Vector2(0f, -156f), new Vector2(280f, 46f), new Color(0.82f, 0.28f, 0.25f), () =>
            {
                _settingsOpen = false;
                NetworkManager.Singleton?.Shutdown();
            });

            _settingsPanel.SetActive(false);
        }

        private GameObject Panel(Transform p, Vector2 a, Vector2 pos, Vector2 sz, Color bg)
        {
            var go = new GameObject("Panel"); go.transform.SetParent(p, false);
            go.AddComponent<Image>().color = bg;
            var rt = go.GetComponent<RectTransform>(); rt.anchorMin = a; rt.anchorMax = a; rt.anchoredPosition = pos; rt.sizeDelta = sz;
            return go;
        }

        private Text Lbl(Transform p, Font f, string t, int sz, Vector2 pos, Color col)
        {
            var go = new GameObject("Text"); go.transform.SetParent(p, false);
            var txt = go.AddComponent<Text>(); txt.font = f; txt.text = t; txt.fontSize = sz; txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter; txt.color = col; txt.raycastTarget = false;
            var rt = txt.GetComponent<RectTransform>(); rt.sizeDelta = new Vector2(620f, 56f); rt.anchoredPosition = pos;
            return txt;
        }

        private GameObject Btn(Transform p, Font f, string lbl, Vector2 pos, Vector2 sz, Color bg, UnityEngine.Events.UnityAction act)
        {
            var go = new GameObject(lbl); go.transform.SetParent(p, false);
            var img = go.AddComponent<Image>(); img.color = bg;
            var b = go.AddComponent<Button>(); b.targetGraphic = img; b.onClick.AddListener(act);
            var rt = go.GetComponent<RectTransform>(); rt.sizeDelta = sz; rt.anchoredPosition = pos;
            Lbl(go.transform, f, lbl, 17, Vector2.zero, Color.white);
            return go;
        }

        private InputField CreateInput(Transform p, Font f, string initial, Vector2 pos, Vector2 sz)
        {
            var go = new GameObject("InputField"); go.transform.SetParent(p, false);
            var img = go.AddComponent<Image>(); img.color = new Color(0.16f, 0.22f, 0.34f, 1f);
            var rt = go.GetComponent<RectTransform>(); rt.sizeDelta = sz; rt.anchoredPosition = pos;
            var inp = go.AddComponent<InputField>();
            var txt = Lbl(go.transform, f, initial, 18, Vector2.zero, Color.white);
            txt.GetComponent<RectTransform>().sizeDelta = sz - new Vector2(16f, 6f);
            inp.targetGraphic = img; inp.textComponent = txt; inp.text = initial;
            return inp;
        }

        private void CreateSlider(Transform p, Vector2 pos, float min, float max, float val, UnityEngine.Events.UnityAction<float> onVal)
        {
            var go = new GameObject("Slider", typeof(RectTransform)); go.transform.SetParent(p, false);
            var rt = go.GetComponent<RectTransform>(); rt.sizeDelta = new Vector2(340f, 24f); rt.anchoredPosition = pos;
            var sl = go.AddComponent<Slider>(); sl.minValue = min; sl.maxValue = max; sl.value = val;

            Panel(go.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(340f, 10f), new Color(0.2f, 0.26f, 0.36f));
            var fillArea = new GameObject("FillArea", typeof(RectTransform)); fillArea.transform.SetParent(go.transform, false);
            fillArea.GetComponent<RectTransform>().sizeDelta = new Vector2(340f, 10f);
            var fill = Panel(fillArea.transform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.2f, 0.85f, 1f));
            var fillRt = fill.GetComponent<RectTransform>(); fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = Vector2.one; fillRt.sizeDelta = Vector2.zero;

            var handleArea = new GameObject("HandleArea", typeof(RectTransform)); handleArea.transform.SetParent(go.transform, false);
            handleArea.GetComponent<RectTransform>().sizeDelta = new Vector2(320f, 24f);
            var handle = Panel(handleArea.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 22f), Color.white);

            sl.fillRect = fillRt; sl.handleRect = handle.GetComponent<RectTransform>(); sl.targetGraphic = handle.GetComponent<Image>();
            sl.onValueChanged.AddListener(onVal);
        }
    }
}
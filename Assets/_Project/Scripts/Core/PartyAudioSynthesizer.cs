using Unity.Netcode;
using UnityEngine;
using WaterParty.Player;

namespace WaterParty.Core
{
    public class PartyAudioSynthesizer : MonoBehaviour
    {
        public static PartyAudioSynthesizer Instance { get; private set; }

        private AudioSource _sprayLoop;
        private AudioSource _ambienceLoop;
        private AudioSource _sfxSource;
        private AudioClip[] _arenaAmbienceClips;
        private AudioClip _pickupClip;
        private AudioClip _goalClip;
        private AudioClip _winClip;
        private AudioClip _hitClip;
        private int _lastArenaIdx = -1;
        private bool _hadDonutPrev;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            EnsureListener();

            _sprayLoop = gameObject.AddComponent<AudioSource>();
            _sprayLoop.clip = BuildNoiseClip(1.5f, 0.22f);
            _sprayLoop.loop = true;
            _sprayLoop.volume = 0f;
            _sprayLoop.Play();

            _arenaAmbienceClips = new[]
            {
                BuildAmbienceClip(0),
                BuildAmbienceClip(1),
                BuildAmbienceClip(2)
            };

            _ambienceLoop = gameObject.AddComponent<AudioSource>();
            _ambienceLoop.loop = true;
            _ambienceLoop.volume = 0.06f;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _pickupClip = BuildToneClip(new[] { 520f, 780f }, 0.14f, 0.28f);
            _goalClip = BuildToneClip(new[] { 330f, 440f, 660f }, 0.48f, 0.35f);
            _winClip = BuildToneClip(new[] { 440f, 554f, 659f, 880f }, 0.85f, 0.38f);
            _hitClip = BuildToneClip(new[] { 980f, 1320f }, 0.06f, 0.22f);
        }

        private void EnsureListener()
        {
            if (FindFirstObjectByType<AudioListener>() == null)
            {
                var cam = Camera.main;
                if (cam != null) cam.gameObject.AddComponent<AudioListener>();
                else gameObject.AddComponent<AudioListener>();
            }
        }

        private void Update()
        {
            EnsureListener();

            int arenaIdx = ArenaThemeManager.Instance != null ? Mathf.Clamp(ArenaThemeManager.Instance.CurrentArena.Value, 0, 2) : 0;
            if (arenaIdx != _lastArenaIdx && _ambienceLoop != null)
            {
                _lastArenaIdx = arenaIdx;
                _ambienceLoop.clip = _arenaAmbienceClips[arenaIdx];
                _ambienceLoop.Play();
            }

            if (NetworkManager.Singleton == null || NetworkManager.Singleton.SpawnManager == null) return;
            var localObj = NetworkManager.Singleton.SpawnManager.GetLocalPlayerObject();
            if (localObj == null) return;

            var hose = localObj.GetComponent<WaterHoseController>();
            float targetVol = (hose != null && hose.IsFiring.Value) ? 0.22f : 0f;
            _sprayLoop.volume = Mathf.MoveTowards(_sprayLoop.volume, targetVol, Time.deltaTime * 2.5f);

            var motor = localObj.GetComponent<SlipperyPlayerMotor>();
            if (motor != null)
            {
                if (motor.HasDonut.Value && !_hadDonutPrev) PlayPickup();
                _hadDonutPrev = motor.HasDonut.Value;
            }
        }

        public void PlayPickup() { if (_sfxSource != null && _pickupClip != null) _sfxSource.PlayOneShot(_pickupClip); }
        public void PlayGoal() { if (_sfxSource != null && _goalClip != null) _sfxSource.PlayOneShot(_goalClip); }
        public void PlayHit(bool isEnemy) { if (_sfxSource != null && _hitClip != null) { _sfxSource.pitch = isEnemy ? 1.15f : 0.9f; _sfxSource.PlayOneShot(_hitClip); _sfxSource.pitch = 1f; } }
        public void PlayWin() { if (_sfxSource != null && _winClip != null) _sfxSource.PlayOneShot(_winClip); }

        private static AudioClip BuildAmbienceClip(int arenaIdx)
        {
            int sr = 22050, len = sr * 3;
            float[] data = new float[len];
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float white = Random.Range(-1f, 1f);
                if (arenaIdx == 0)
                {
                    lp = Mathf.Lerp(lp, white, 0.14f);
                    data[i] = lp * (0.7f + 0.3f * Mathf.Sin(t * 7.5f));
                }
                else if (arenaIdx == 1)
                {
                    lp = Mathf.Lerp(lp, white, 0.08f);
                    data[i] = lp * 0.6f + Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.15f;
                }
                else
                {
                    lp = Mathf.Lerp(lp, white, 0.05f);
                    data[i] = lp * (0.5f + 0.5f * Mathf.Sin(t * 2.2f));
                }
            }
            AudioClip c = AudioClip.Create("ArenaAmbience_" + arenaIdx, len, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip BuildNoiseClip(float sec, float smooth)
        {
            int sr = 22050, len = Mathf.RoundToInt(sr * sec);
            float[] data = new float[len];
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                lp = Mathf.Lerp(lp, Random.Range(-1f, 1f), smooth);
                data[i] = lp;
            }
            AudioClip c = AudioClip.Create("WaterSprayLoop", len, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip BuildToneClip(float[] notes, float dur, float amp)
        {
            int sr = 22050, len = Mathf.RoundToInt(sr * dur);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                int idx = Mathf.Min(notes.Length - 1, Mathf.FloorToInt(t * notes.Length));
                float env = Mathf.Sin(Mathf.PI * t);
                data[i] = Mathf.Sin(2f * Mathf.PI * notes[idx] * (i / (float)sr)) * env * amp;
            }
            AudioClip c = AudioClip.Create("PartySfx", len, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }
    }
}
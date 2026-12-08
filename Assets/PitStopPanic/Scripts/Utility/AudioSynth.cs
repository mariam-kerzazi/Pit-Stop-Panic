using System;
using System.Collections.Generic;
using UnityEngine;

namespace PitStopPanic
{
    public enum Sfx { None, Click, Pickup, WheelGun, Jack, Success, Error, Radio, Tick, Fuel, Blower, Spray, Wrench, Engine, Win, Fail, Fit, Inspect }
    public enum MusicMode { None, Menu, Race }

    /// <summary>
    /// Generates every sound procedurally at start-up (no audio files needed):
    /// one-shot effects, a looping "work" channel for hold actions, a garage ambience bed,
    /// two music tracks (calm menu theme, driving race theme) and pit-lane ambience
    /// (crowd, race cars passing on the track, air guns in neighbouring garages).
    /// </summary>
    public class AudioSynth : MonoBehaviour
    {
        const int Rate = 44100;
        AudioSource _oneShot, _loop, _ambient;
        AudioSource _music, _crowd, _passBy, _distant;
        AudioClip _menuTheme, _raceTheme, _crowdClip, _passByClip;
        MusicMode _mode = MusicMode.None, _pendingMode = MusicMode.None;
        float _pendingAt = -1f;
        bool _musicOn = true, _paused, _tense;
        float _nextPassBy, _nextDistant;
        const float MenuVolume = 0.20f, RaceVolume = 0.24f;
        readonly Dictionary<Sfx, AudioClip> _clips = new Dictionary<Sfx, AudioClip>();
        static readonly System.Random Rng = new System.Random(27);

        static float Noise() => (float)(Rng.NextDouble() * 2.0 - 1.0);
        static float Saw(float ph) => 2f * (ph - Mathf.Floor(ph + 0.5f));
        static float Sq(float ph) => Mathf.Sin(ph * 2f * Mathf.PI) >= 0 ? 1f : -1f;
        static float Sin(float ph) => Mathf.Sin(ph * 2f * Mathf.PI);

        void Awake()
        {
            _oneShot = gameObject.AddComponent<AudioSource>();
            _oneShot.playOnAwake = false;
            _loop = gameObject.AddComponent<AudioSource>();
            _loop.playOnAwake = false;
            _loop.loop = true;
            _loop.volume = 0.45f;
            _ambient = gameObject.AddComponent<AudioSource>();
            _ambient.playOnAwake = false;
            _ambient.loop = true;
            _ambient.volume = 0.18f;
            Build();
            _ambient.clip = Make("Ambience", 4f, t =>
                0.25f * Sin(50f * t) + 0.15f * Sin(100.5f * t) + 0.25f * Brown());
            _ambient.Play();

            // ---- music + pit-lane ambience ----
            _music = gameObject.AddComponent<AudioSource>();
            _music.playOnAwake = false;
            _music.loop = true;
            _music.volume = 0f;
            _crowd = gameObject.AddComponent<AudioSource>();
            _crowd.playOnAwake = false;
            _crowd.loop = true;
            _crowd.volume = 0.10f;
            _passBy = gameObject.AddComponent<AudioSource>();
            _passBy.playOnAwake = false;
            _distant = gameObject.AddComponent<AudioSource>();
            _distant.playOnAwake = false;

            _musicOn = PlayerPrefs.GetInt("PSP_music", 1) == 1;
            _menuTheme = BuildTheme("MenuTheme", 96f, 8, false);
            _raceTheme = BuildTheme("RaceTheme", 132f, 16, true);
            _crowdClip = Make("Crowd", 6f, t =>
                (0.45f * Brown() + 0.25f * Noise()) * (0.75f + 0.25f * Sin(t / 3f)) * 0.6f);
            _passByClip = BuildPassBy();
            LoadCustomAudio();
            _crowd.clip = _crowdClip;
            _crowd.Play();
            _nextPassBy = 3f;
            _nextDistant = 6f;
        }

        // ================= YOUR OWN AUDIO FILES (e.g. Epidemic Sound) =================
        // Put audio files (.mp3 / .wav / .ogg) in  Assets/PitStopPanic/Resources/PitStopAudio/
        // and name them exactly as below (without the extension). Anything you don't add
        // keeps its generated sound, so the game always has audio.
        //   MenuMusic, RaceMusic          - looping music tracks
        //   Crowd                         - looping crowd / circuit ambience
        //   PassBy                        - one race car driving past (played every few seconds)
        //   SFX/<name>                    - replaces one effect, e.g. SFX/WheelGun, SFX/Win, SFX/Fail,
        //                                   SFX/Jack, SFX/Fit, SFX/Error, SFX/Radio, SFX/Pickup, SFX/Engine ...
        //                                   (any name from the Sfx list at the top of this file)
        const string AudioFolder = "PitStopAudio/";

        void LoadCustomAudio()
        {
            var menu = Resources.Load<AudioClip>(AudioFolder + "MenuMusic");
            var race = Resources.Load<AudioClip>(AudioFolder + "RaceMusic");
            var crowd = Resources.Load<AudioClip>(AudioFolder + "Crowd");
            var pass = Resources.Load<AudioClip>(AudioFolder + "PassBy");
            if (menu != null) _menuTheme = menu;
            if (race != null) _raceTheme = race;
            if (crowd != null) _crowdClip = crowd;
            if (pass != null) _passByClip = pass;

            int replaced = 0;
            foreach (Sfx sfx in (Sfx[])Enum.GetValues(typeof(Sfx)))
            {
                if (sfx == Sfx.None) continue;
                var clip = Resources.Load<AudioClip>(AudioFolder + "SFX/" + sfx);
                if (clip != null) { _clips[sfx] = clip; replaced++; }
            }
            Debug.Log("[Pit Stop Panic] Custom audio: menu music " + (menu != null ? "YES" : "no") +
                      ", race music " + (race != null ? "YES" : "no") + ", crowd " + (crowd != null ? "YES" : "no") +
                      ", pass-by " + (pass != null ? "YES" : "no") + ", sound effects replaced: " + replaced);
        }

        // ================= MUSIC =================
        public bool MusicOn => _musicOn;

        /// <summary>Switches music track. A delay lets a win/fail jingle play first.</summary>
        public void SetMusic(MusicMode mode, float delay = 0f)
        {
            if (delay > 0f) { _pendingMode = mode; _pendingAt = Time.unscaledTime + delay; return; }
            _pendingAt = -1f;
            if (mode == _mode) return;
            _mode = mode;
            _tense = false;
            AudioClip clip = mode == MusicMode.Menu ? _menuTheme : mode == MusicMode.Race ? _raceTheme : null;
            if (clip == null) { _music.Stop(); return; }
            _music.clip = clip;
            _music.pitch = 1f;
            _music.volume = 0f;   // fades in (see Update)
            _music.Play();
        }

        public void SetPaused(bool paused) { _paused = paused; }

        /// <summary>Last seconds of a stop: the race theme speeds up slightly.</summary>
        public void SetTense(bool tense) { _tense = tense; }

        public void ToggleMusic()
        {
            _musicOn = !_musicOn;
            PlayerPrefs.SetInt("PSP_music", _musicOn ? 1 : 0);
            PlayerPrefs.Save();
        }

        void Update()
        {
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            if (_pendingAt > 0f && now >= _pendingAt) SetMusic(_pendingMode);

            // Music volume fades towards its target; ducked while paused, silent when muted.
            float target = !_musicOn || _mode == MusicMode.None ? 0f
                         : (_mode == MusicMode.Race ? RaceVolume : MenuVolume) * (_paused ? 0.35f : 1f);
            _music.volume = Mathf.MoveTowards(_music.volume, target, dt * 0.5f);
            _music.pitch = Mathf.MoveTowards(_music.pitch, _tense && !_paused ? 1.08f : 1f, dt * 0.2f);

            // Pit-lane ambience: race cars screaming past on the track, air guns in other garages.
            if (_paused) return;
            if (now >= _nextPassBy)
            {
                _passBy.panStereo = UnityEngine.Random.Range(-0.7f, 0.7f);
                _passBy.pitch = UnityEngine.Random.Range(0.88f, 1.15f);
                _passBy.PlayOneShot(_passByClip, UnityEngine.Random.Range(0.18f, 0.32f));
                _nextPassBy = now + UnityEngine.Random.Range(5f, 12f);
            }
            if (now >= _nextDistant)
            {
                _distant.panStereo = UnityEngine.Random.Range(-0.9f, 0.9f);
                _distant.pitch = UnityEngine.Random.Range(0.85f, 1.1f);
                _distant.PlayOneShot(_clips[Sfx.WheelGun], UnityEngine.Random.Range(0.05f, 0.09f));
                _nextDistant = now + UnityEngine.Random.Range(6f, 14f);
            }
        }

        static float Midi(int note) => 440f * Mathf.Pow(2f, (note - 69) / 12f);
        static float SoftClip(float x) => x / (1f + Mathf.Abs(x));

        /// <summary>
        /// A looping track in A minor (Am - F - C - G). The race version adds a kick drum,
        /// snare, driving bass and a 16th-note arpeggio in the second half.
        /// </summary>
        static AudioClip BuildTheme(string name, float bpm, int bars, bool race)
        {
            int[][] chords =
            {
                new[] { 57, 60, 64 },   // Am
                new[] { 53, 57, 60 },   // F
                new[] { 55, 60, 64 },   // C
                new[] { 55, 59, 62 },   // G
            };
            int[] roots = { 45, 41, 48, 43 };
            float beat = 60f / bpm, bar = beat * 4f, step = beat / 4f;  // 16th notes
            float dur = bar * bars;
            int n = (int)(dur * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                int barIdx = (int)(t / bar);
                int chord = barIdx % 4;
                float tb = t - barIdx * bar;                 // time inside the bar
                int stepIdx = (int)(tb / step);              // 0..15
                float ts = tb - stepIdx * step;              // time inside the 16th
                float tbeat = tb % beat;                     // time inside the beat
                float tEighth = tb % (beat / 2f);
                float v = 0f;

                // Pad: soft sustained chord, swells in and out each bar
                float padEnv = Mathf.Clamp01(tb / 0.4f) * Mathf.Clamp01((bar - tb) / 0.3f);
                foreach (int note in chords[chord]) v += 0.05f * Sin(Midi(note) * t) * padEnv;

                // Bass: 8th notes on the chord root (octave jump on off-beats)
                int bassNote = roots[chord] + (((int)(tb / (beat / 2f))) % 2 == 1 ? 12 : 0);
                float bassEnv = Mathf.Exp(-tEighth * (race ? 9f : 4f));
                float bf = Midi(bassNote);
                v += (race ? 0.22f : 0.14f) * (0.6f * Saw(bf * tEighth) + 0.4f * Sin(bf * tEighth)) * bassEnv;

                // Hi-hat on every 8th (16ths in the race theme)
                float hatT = race ? ts : tEighth;
                v += (race ? 0.06f : 0.035f) * Noise() * Mathf.Exp(-hatT * 70f);

                if (race)
                {
                    // Kick on every beat: a falling sine "thump"
                    float kf = 45f + 90f * Mathf.Exp(-tbeat * 30f);
                    v += 0.5f * Mathf.Sin(2f * Mathf.PI * kf * tbeat) * Mathf.Exp(-tbeat * 9f);
                    // Snare on beats 2 and 4
                    int beatIdx = (int)(tb / beat);
                    if (beatIdx == 1 || beatIdx == 3) v += 0.22f * Noise() * Mathf.Exp(-tbeat * 18f);
                    // Arpeggio lead in the second half (build-up)
                    if (barIdx >= bars / 2)
                    {
                        int[] arp = chords[chord];
                        int note = arp[stepIdx % 3] + 12 + (stepIdx % 6 >= 3 ? 12 : 0);
                        v += 0.06f * Sq(Midi(note) * ts) * Mathf.Exp(-ts * 14f);
                    }
                }
                else
                {
                    // Menu: gentle plucked melody on the 8ths
                    int[] arp = chords[chord];
                    int note = arp[((int)(tb / (beat / 2f))) % 3] + 12;
                    v += 0.07f * Sin(Midi(note) * tEighth) * Mathf.Exp(-tEighth * 6f);
                }
                data[i] = SoftClip(v * 1.4f) * 0.9f;
            }
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>A race car flying past: engine note drops in pitch (Doppler) as it goes by.</summary>
        static AudioClip BuildPassBy()
        {
            const float dur = 3.2f, mid = 1.5f;
            float phase = 0f;
            return Make("PassBy", dur, t =>
            {
                float x = (t - mid) * 2.5f;
                float doppler = 1f - 0.22f * (x / (1f + Mathf.Abs(x)));        // high -> low
                float f = 310f * doppler;
                phase += f / Rate;
                float amp = Mathf.Exp(-(t - mid) * (t - mid) * 2.2f);
                return (0.5f * Saw(phase) + 0.3f * Saw(phase * 2.003f) + 0.15f * Noise()) * amp;
            });
        }

        static float _brown;
        static float Brown() { _brown = Mathf.Clamp(_brown + Noise() * 0.04f, -1f, 1f); return _brown; }

        static AudioClip Make(string name, float dur, Func<float, float> f)
        {
            int n = Mathf.Max(1, (int)(dur * Rate));
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)Rate), -1f, 1f);
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Env(float t, float dur, float attack = 0.005f)
            => Mathf.Clamp01(t / attack) * Mathf.Clamp01(1f - t / dur);

        void Build()
        {
            _clips[Sfx.Click] = Make("Click", 0.06f, t => 0.5f * Sin(1200f * t) * Env(t, 0.06f));
            _clips[Sfx.Tick] = Make("Tick", 0.05f, t => 0.5f * Sq(1000f * t) * Env(t, 0.05f));
            _clips[Sfx.Pickup] = Make("Pickup", 0.14f, t => 0.5f * Sin((500f + 2000f * t) * t) * Env(t, 0.14f));
            _clips[Sfx.Inspect] = Make("Inspect", 0.25f, t => 0.35f * Sin((t < 0.12f ? 700f : 1050f) * t) * Env(t, 0.25f));
            _clips[Sfx.Success] = Make("Success", 0.35f, t => 0.45f * Sin((t < 0.12f ? 880f : 1320f) * t) * Env(t, 0.35f));
            _clips[Sfx.Error] = Make("Error", 0.4f, t => 0.35f * Sq(140f * t) * Env(t, 0.4f));
            _clips[Sfx.Radio] = Make("Radio", 0.3f, t =>
                (t < 0.12f ? 0.35f * Noise() : 0.4f * Sin(1500f * t)) * Env(t, 0.3f));
            _clips[Sfx.Jack] = Make("Jack", 0.45f, t =>
                (0.8f * Sin(70f * t) * Mathf.Exp(-t * 9f) + 0.3f * Noise() * Mathf.Exp(-t * 40f)));
            _clips[Sfx.Fit] = Make("Fit", 0.3f, t =>
                (0.7f * Sin(160f * t) * Mathf.Exp(-t * 14f) + 0.25f * Noise() * Mathf.Exp(-t * 60f)));
            // Wheel gun "brrrrt": buzzy saw amplitude-modulated at 45 Hz
            _clips[Sfx.WheelGun] = Make("WheelGun", 0.6f, t =>
                (0.5f * Saw(95f * t) + 0.35f * Noise()) * (0.6f + 0.4f * Sq(45f * t)) * Env(t, 0.6f, 0.01f));
            _clips[Sfx.Fuel] = Make("Fuel", 1.0f, t => 0.35f * Brown() + 0.1f * Noise() + 0.1f * Sin(220f * t));
            _clips[Sfx.Blower] = Make("Blower", 1.0f, t => 0.45f * Noise() * (0.8f + 0.2f * Sin(8f * t)));
            _clips[Sfx.Spray] = Make("Spray", 1.0f, t => 0.35f * Noise() * (0.7f + 0.3f * Sin(3f * t)));
            _clips[Sfx.Wrench] = Make("Wrench", 0.5f, t => 0.4f * Sq(18f * t) * Sin(900f * t) * 0.6f + 0.1f * Noise());

            float phase = 0f;
            _clips[Sfx.Engine] = Make("Engine", 3.5f, t =>
            {
                float f = Mathf.Lerp(90f, 340f, Mathf.Clamp01(t / 3f));
                phase += f / Rate;
                return (0.45f * Saw(phase) + 0.25f * Saw(phase * 2.01f) + 0.12f * Noise()) * Mathf.Clamp01(3.5f - t);
            });
            _clips[Sfx.Win] = Make("Win", 1.0f, t =>
            {
                float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
                int i = Mathf.Min(3, (int)(t / 0.18f));
                return 0.4f * Sin(notes[i] * t) * Mathf.Clamp01(1f - t);
            });
            _clips[Sfx.Fail] = Make("Fail", 1.0f, t =>
            {
                float[] notes = { 392f, 349.2f, 311.1f, 261.6f };
                int i = Mathf.Min(3, (int)(t / 0.22f));
                return 0.35f * Sq(notes[i] * t) * 0.5f * Mathf.Clamp01(1f - t);
            });
        }

        public void Play(Sfx s, float volume = 1f)
        {
            if (s != Sfx.None && _clips.TryGetValue(s, out var c)) _oneShot.PlayOneShot(c, volume);
        }

        public void StartLoop(Sfx s)
        {
            if (s == Sfx.None || !_clips.TryGetValue(s, out var c)) return;
            if (_loop.clip == c && _loop.isPlaying) return;
            _loop.clip = c;
            _loop.Play();
        }

        public void StopLoop() { if (_loop.isPlaying) _loop.Stop(); }
    }
}

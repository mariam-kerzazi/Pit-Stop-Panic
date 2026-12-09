using System;
using System.Collections.Generic;
using UnityEngine;

namespace PitStopPanic
{
    public enum Sfx { None, Click, Pickup, WheelGun, Jack, Success, Error, Radio, Tick, Fuel, Blower, Spray, Wrench, Engine, Win, Fail, Fit, Inspect }
    public enum MusicMode { None, Menu, Race }

    /// <summary>
    /// Plays all of the game's audio from licensed files (Epidemic Sound) stored in
    ///   Assets/PitStopPanic/Resources/PitStopAudio/
    /// Music:     MenuMusic, RaceMusic                   (looping)
    /// Ambience:  Crowd (loop), PassBy (one car driving past), Garage (optional garage hum loop)
    /// Effects:   SFX/<name>, one file per name in the Sfx list above (Click, Pickup, WheelGun, ...)
    /// A missing file simply stays silent; the Console lists anything that wasn't found.
    /// (The class keeps its original name so the rest of the game doesn't need to change.)
    /// </summary>
    public class AudioSynth : MonoBehaviour
    {
        const string AudioFolder = "PitStopAudio/";
        const float MenuVolume = 0.20f, RaceVolume = 0.24f;   // music volume (lower these if tracks are too loud)
        const float CrowdVolume = 0.10f, GarageVolume = 0.18f;

        AudioSource _oneShot, _loop, _garage, _music, _crowd, _passBy, _distant;
        AudioClip _menuTheme, _raceTheme, _passByClip;
        readonly Dictionary<Sfx, AudioClip> _clips = new Dictionary<Sfx, AudioClip>();

        MusicMode _mode = MusicMode.None, _pendingMode = MusicMode.None;
        float _pendingAt = -1f;
        bool _musicOn = true, _paused, _tense;
        float _nextPassBy = 3f, _nextDistant = 6f;

        void Awake()
        {
            _oneShot = NewSource(false, 1f);
            _loop = NewSource(true, 0.45f);        // hold actions: wheel gun, fuel, blower, spray ...
            _garage = NewSource(true, GarageVolume);
            _music = NewSource(true, 0f);          // fades in (see Update)
            _crowd = NewSource(true, CrowdVolume);
            _passBy = NewSource(false, 1f);
            _distant = NewSource(false, 1f);
            _musicOn = PlayerPrefs.GetInt("PSP_music", 1) == 1;

            LoadAudio();

            if (_garage.clip != null) _garage.Play();
            if (_crowd.clip != null) _crowd.Play();
        }

        AudioSource NewSource(bool loop, float volume)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.volume = volume;
            return s;
        }

        // ================= LOADING =================
        readonly List<string> _missing = new List<string>();

        AudioClip Load(string name, bool required = true)
        {
            var c = Resources.Load<AudioClip>(AudioFolder + name);
            if (c == null && required) _missing.Add(name);
            return c;
        }

        void LoadAudio()
        {
            _menuTheme = Load("MenuMusic");
            _raceTheme = Load("RaceMusic");
            _crowd.clip = Load("Crowd");
            _passByClip = Load("PassBy");
            _garage.clip = Load("Garage", false);   // optional

            foreach (Sfx sfx in (Sfx[])Enum.GetValues(typeof(Sfx)))
            {
                if (sfx == Sfx.None) continue;
                var clip = Load("SFX/" + sfx);
                if (clip != null) _clips[sfx] = clip;
            }

            if (_missing.Count == 0)
                Debug.Log("[Pit Stop Panic] All audio files loaded from Resources/PitStopAudio.");
            else
                Debug.LogWarning("[Pit Stop Panic] Audio files not found (these will be silent): " + string.Join(", ", _missing));
        }

        // ================= SOUND EFFECTS =================
        public void Play(Sfx s, float volume = 1f)
        {
            if (s != Sfx.None && _clips.TryGetValue(s, out var c)) _oneShot.PlayOneShot(c, volume);
        }

        /// <summary>Looping sound while the player holds an action (wheel gun, fuel, ...).</summary>
        public void StartLoop(Sfx s)
        {
            if (s == Sfx.None || !_clips.TryGetValue(s, out var c)) return;
            if (_loop.clip == c && _loop.isPlaying) return;
            _loop.clip = c;
            _loop.Play();
        }

        public void StopLoop() { if (_loop.isPlaying) _loop.Stop(); }

        // ================= MUSIC =================
        public bool MusicOn => _musicOn;

        /// <summary>Switches music track. A delay lets the win/fail sting play first.</summary>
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
            _music.volume = 0f;
            _music.Play();
        }

        public void SetPaused(bool paused) { _paused = paused; }

        /// <summary>Last seconds of a stop: the race music speeds up slightly.</summary>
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

            // Music fades towards its target volume; quieter while paused, silent when switched off.
            float target = !_musicOn || _mode == MusicMode.None ? 0f
                         : (_mode == MusicMode.Race ? RaceVolume : MenuVolume) * (_paused ? 0.35f : 1f);
            _music.volume = Mathf.MoveTowards(_music.volume, target, dt * 0.5f);
            _music.pitch = Mathf.MoveTowards(_music.pitch, _tense && !_paused ? 1.08f : 1f, dt * 0.2f);

            // Pit-lane atmosphere: cars passing on the track, air guns in the neighbouring garages.
            if (_paused) return;
            if (now >= _nextPassBy)
            {
                if (_passByClip != null)
                {
                    _passBy.panStereo = UnityEngine.Random.Range(-0.7f, 0.7f);
                    _passBy.pitch = UnityEngine.Random.Range(0.9f, 1.1f);
                    _passBy.PlayOneShot(_passByClip, UnityEngine.Random.Range(0.18f, 0.32f));
                }
                _nextPassBy = now + UnityEngine.Random.Range(5f, 12f);
            }
            if (now >= _nextDistant)
            {
                if (_clips.TryGetValue(Sfx.WheelGun, out var gun))
                {
                    _distant.panStereo = UnityEngine.Random.Range(-0.9f, 0.9f);
                    _distant.pitch = UnityEngine.Random.Range(0.85f, 1.1f);
                    _distant.PlayOneShot(gun, UnityEngine.Random.Range(0.05f, 0.09f));
                }
                _nextDistant = now + UnityEngine.Random.Range(6f, 14f);
            }
        }
    }
}
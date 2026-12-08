using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PitStopPanic
{
    public enum GameState { Menu, Briefing, Playing, Paused, Releasing, Results }

    public struct TaskLine
    {
        public string Text;
        public bool Done;
        public TaskLine(string t, bool d) { Text = t; Done = d; }
    }

    public class ToastMsg
    {
        public string Text;
        public Color Color;
        public float Until;
    }

    /// <summary>
    /// Central game controller: builds the world, runs the state machine
    /// (Menu -> Briefing -> Playing -> Releasing -> Results), the countdown timer,
    /// mid-stop faults, mistakes/penalties, scoring and saved best scores.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }

        public GameState State { get; private set; }
        public AudioSynth Audio { get; private set; }
        public PlayerController Player { get; private set; }
        public RaceCar Car { get; private set; }
        public ReleaseLever Lever { get; private set; }

        public Scenario Scenario { get; private set; }
        public int LevelIndex { get; private set; }
        public float TimeLeft { get; private set; }
        public float Elapsed { get; private set; }
        public int Mistakes { get; private set; }
        public int CorrectActions { get; private set; }

        // results
        public bool Won { get; private set; }
        public string ResultReason { get; private set; }
        public int Score { get; private set; }
        public string Medal { get; private set; }
        public float Accuracy { get; private set; }
        public bool NewBest { get; private set; }

        // feedback for the HUD
        public readonly List<ToastMsg> Toasts = new List<ToastMsg>();
        public string RadioText { get; private set; }
        public float RadioUntil { get; private set; }
        public string InspectTitle { get; private set; }
        public string InspectText { get; private set; }
        public float InspectUntil { get; private set; }
        public float FlashUntil { get; private set; }

        readonly Dictionary<ToolType, ToolPickup> _tools = new Dictionary<ToolType, ToolPickup>();
        int _faultIndex;
        int _lastTickSecond;
        string _lastHint;
        float _lastHintTime;

        /// <summary>Creates the game automatically in any scene, so pressing Play "just works".</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoCreate()
        {
            if (I == null) new GameObject("PitStopGame").AddComponent<GameManager>();
        }

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            Time.timeScale = 1f;

            // Disable any camera already in the scene (e.g. the template's Main Camera) - we bring our own.
            foreach (var cam in Camera.allCameras) cam.gameObject.SetActive(false);

            Audio = gameObject.AddComponent<AudioSynth>();
            Lever = PitEnvironment.Build(transform, _tools);
            Player = PlayerController.Create(transform);
            gameObject.AddComponent<Hud>();
            GoToMenu();
        }

        // ====================================================================
        // State transitions
        // ====================================================================
        public void GoToMenu()
        {
            Time.timeScale = 1f;
            State = GameState.Menu;
            BuildCar(Levels.All[0]);
            ResetCrewArea();
            _menuAngle = 200f;
            UpdateMenuCamera(0f);
            SetCursor(false);
            Audio.SetPaused(false);
            Audio.SetMusic(MusicMode.Menu);
        }

        public void StartLevel(int index)
        {
            Time.timeScale = 1f;
            LevelIndex = Mathf.Clamp(index, 0, Levels.All.Length - 1);
            Scenario = Levels.All[LevelIndex];
            BuildCar(Scenario);
            ResetCrewArea();
            Player.Teleport(PitEnvironment.PlayerStart, 0f);
            TimeLeft = Scenario.TimeLimit;
            Elapsed = 0f;
            Mistakes = 0;
            CorrectActions = 0;
            _faultIndex = 0;
            _lastTickSecond = -1;
            Toasts.Clear();
            RadioUntil = InspectUntil = FlashUntil = 0f;
            State = GameState.Briefing;
            SetCursor(false);
            Audio.Play(Sfx.Radio);
            Audio.SetPaused(false);
            Audio.SetMusic(MusicMode.Menu);
        }

        public void BeginStop()
        {
            if (State != GameState.Briefing) return;
            State = GameState.Playing;
            Player.InputEnabled = true;
            SetCursor(true);
            Radio("Car is in the box - GO GO GO!");
            Audio.SetMusic(MusicMode.Race);
        }

        public void TogglePause()
        {
            if (State == GameState.Playing)
            {
                State = GameState.Paused;
                Time.timeScale = 0f;
                Player.InputEnabled = false;
                Audio.StopLoop();
                Audio.SetPaused(true);
                SetCursor(false);
            }
            else if (State == GameState.Paused)
            {
                State = GameState.Playing;
                Time.timeScale = 1f;
                Audio.SetPaused(false);
                Player.InputEnabled = true;
                SetCursor(true);
            }
        }

        public void Restart() => StartLevel(LevelIndex);

        public void NextLevel()
        {
            if (LevelIndex + 1 < Levels.All.Length) StartLevel(LevelIndex + 1);
            else GoToMenu();
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void BuildCar(Scenario s)
        {
            if (Car != null) Destroy(Car.gameObject);
            Car = RaceCar.Build(transform, PitEnvironment.CarPosition, PitEnvironment.CarYaw, s);
            if (ProbeRefresher.Instance != null) ProbeRefresher.Instance.RefreshSoon();
        }

        float _menuAngle;

        /// <summary>Slow cinematic orbit around the car behind the main menu.</summary>
        void UpdateMenuCamera(float dt)
        {
            _menuAngle += dt * 6f;
            float a = _menuAngle * Mathf.Deg2Rad;
            var center = PitEnvironment.CarPosition + new Vector3(0, 0, -0.6f);
            var pos = center + new Vector3(Mathf.Sin(a) * 5.6f, 0.35f, Mathf.Cos(a) * 4.0f);
            pos.z = Mathf.Clamp(pos.z, -6.5f, 6.0f);
            var look = PitEnvironment.CarPosition + Vector3.up * 0.5f - (pos + Vector3.up * 1.62f);
            float yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(look.y, new Vector2(look.x, look.z).magnitude) * Mathf.Rad2Deg;
            Player.SetPose(pos, yaw, pitch);
        }

        void ResetCrewArea()
        {
            Player.InputEnabled = false;
            Player.ResetHands();
            foreach (var t in _tools.Values) t.SetOnRack(true);
            Lever.SetGo(false);
            Audio.StopLoop();
        }

        static void SetCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        // ====================================================================
        // Main loop
        // ====================================================================
        void Update()
        {
            Toasts.RemoveAll(t => Time.unscaledTime > t.Until);
            if (GameInput.MusicToggleDown)
            {
                Audio.ToggleMusic();
                Toast(Audio.MusicOn ? "Music ON" : "Music OFF", Color.white, 1.5f);
            }

            switch (State)
            {
                case GameState.Menu:
                    UpdateMenuCamera(Time.deltaTime);
                    break;

                case GameState.Briefing:
                    if (GameInput.ConfirmDown) BeginStop();
                    break;

                case GameState.Playing:
                    if (GameInput.PauseDown) { TogglePause(); break; }
                    // If the window lost focus (alt-tab) re-lock the mouse on click.
                    if (Cursor.lockState != CursorLockMode.Locked && GameInput.InteractDown) SetCursor(true);
                    Elapsed += Time.deltaTime;
                    TimeLeft -= Time.deltaTime;
                    UpdateFaults();
                    UpdateCountdownTicks();
                    Audio.SetTense(TimeLeft < 20f);
                    if (TimeLeft <= 0f)
                    {
                        TimeLeft = 0f;
                        EndStop(false, "TIME'S UP! The car sat in the pit box too long and lost the race.");
                    }
                    break;

                case GameState.Paused:
                    if (GameInput.PauseDown) TogglePause();
                    break;

                case GameState.Results:
                    if (GameInput.RestartDown) Restart();
                    break;
            }
        }

        void UpdateFaults()
        {
            var faults = Scenario.Faults;
            while (_faultIndex < faults.Count && Elapsed >= faults[_faultIndex].AtSeconds)
            {
                var f = faults[_faultIndex++];
                switch (f.Type)
                {
                    case FaultType.DebrisLeft: Car.SidepodL.Break(); break;
                    case FaultType.DebrisRight: Car.SidepodR.Break(); break;
                    case FaultType.RearWingLoose: Car.RearWing.Break(); break;
                    case FaultType.BrakeOverheat: Car.Hubs[f.Wheel].SetBrakeHot(true); break;
                }
                Radio(f.Radio);
            }
        }

        void UpdateCountdownTicks()
        {
            int sec = Mathf.CeilToInt(TimeLeft);
            if (sec <= 10 && sec != _lastTickSecond && sec > 0)
            {
                _lastTickSecond = sec;
                Audio.Play(Sfx.Tick, sec <= 5 ? 1f : 0.5f);
            }
        }

        // ====================================================================
        // Feedback API (called by interactables and the player)
        // ====================================================================
        public void Toast(string text, Color c, float seconds = 2.5f)
        {
            Toasts.Add(new ToastMsg { Text = text, Color = c, Until = Time.unscaledTime + seconds });
            if (Toasts.Count > 6) Toasts.RemoveAt(0);
        }

        public void Hint(string text)
        {
            if (text == _lastHint && Time.unscaledTime - _lastHintTime < 1.0f) return;
            _lastHint = text;
            _lastHintTime = Time.unscaledTime;
            Toast(text, new Color(1f, 0.85f, 0.3f));
            Audio.Play(Sfx.Click, 0.6f);
        }

        public void Radio(string text)
        {
            RadioText = text;
            RadioUntil = Time.unscaledTime + 6f;
            Audio.Play(Sfx.Radio);
        }

        public void ShowInspection(string title, string text)
        {
            InspectTitle = title;
            InspectText = text;
            InspectUntil = Time.unscaledTime + 5f;
            Audio.Play(Sfx.Inspect);
        }

        public void Correct(string text)
        {
            if (State != GameState.Playing) return;
            CorrectActions++;
            Toast(text, new Color(0.4f, 1f, 0.5f));
            Audio.Play(Sfx.Success, 0.5f);
        }

        public void Mistake(string reason, Vector3 where)
        {
            if (State != GameState.Playing) return;
            Mistakes++;
            TimeLeft -= Levels.MistakePenaltySeconds;
            FlashUntil = Time.unscaledTime + 0.3f;
            Toast($"MISTAKE {Mistakes}/{Levels.MaxMistakes}: {reason}  (-{Levels.MistakePenaltySeconds:0}s)", new Color(1f, 0.35f, 0.3f), 4f);
            Audio.Play(Sfx.Error);
            Player.Shake(0.5f);
            if (Mistakes >= Levels.MaxMistakes)
                EndStop(false, "TOO MANY MISTAKES! The crew chief pulled you off the car.");
        }

        public void SetToolOnRack(ToolType t, bool onRack)
        {
            if (t != ToolType.None && _tools.TryGetValue(t, out var pick)) pick.SetOnRack(onRack);
        }

        // ====================================================================
        // Release & results
        // ====================================================================
        public void ReleaseCar()
        {
            if (State != GameState.Playing) return;
            var problems = Car.SafetyProblems();
            bool safe = problems.Count == 0;
            State = GameState.Releasing;
            Player.InputEnabled = false;
            Lever.SetGo(true);
            Radio(safe ? "Clean release - go go go!" : "STOP! STOP! STOP! UNSAFE RELEASE!");
            Player.Shake(safe ? 0.35f : 0.9f);
            string reason = safe
                ? "Clean, safe release. Great stop!"
                : "UNSAFE RELEASE: " + problems[0] + (problems.Count > 1 ? $" (+{problems.Count - 1} more issue{(problems.Count > 2 ? "s" : "")})" : "") + ".";
            StartCoroutine(Car.DriveOff(safe, Audio, () => EndStop(safe, reason)));
        }

        void EndStop(bool win, string reason)
        {
            if (State == GameState.Results) return;
            State = GameState.Results;
            Player.InputEnabled = false;
            Player.CancelAll();
            Audio.StopLoop();
            SetCursor(false);

            Won = win;
            ResultReason = reason;
            int total = CorrectActions + Mistakes;
            Accuracy = total == 0 ? 1f : CorrectActions / (float)total;
            float limit = Scenario.TimeLimit;
            if (win)
            {
                Score = Mathf.Max(0, Mathf.RoundToInt(1000f + TimeLeft * 25f - Mistakes * 150f + Accuracy * 200f));
                Medal = (Mistakes == 0 && TimeLeft >= 0.25f * limit) ? "GOLD"
                      : (Mistakes <= 2 && TimeLeft >= 0.10f * limit) ? "SILVER" : "BRONZE";
            }
            else
            {
                Score = 0;
                Medal = "NONE";
            }

            NewBest = false;
            string key = "PSP_best_" + LevelIndex;
            if (win && Score > PlayerPrefs.GetInt(key, 0))
            {
                PlayerPrefs.SetInt(key, Score);
                PlayerPrefs.SetString("PSP_medal_" + LevelIndex, Medal);
                PlayerPrefs.Save();
                NewBest = true;
            }

            Audio.Play(win ? Sfx.Win : Sfx.Fail);
            Audio.SetMusic(MusicMode.None);
            Audio.SetMusic(MusicMode.Menu, 2.5f);   // calm theme returns after the jingle
            if (win) Fx.Confetti(new Vector3(4.2f, 2.5f, 4.5f));
        }

        public static int BestScore(int level) => PlayerPrefs.GetInt("PSP_best_" + level, 0);
        public static string BestMedal(int level) => PlayerPrefs.GetString("PSP_medal_" + level, "");

        // ====================================================================
        // Task list & tutorial hints (read by the HUD)
        // ====================================================================
        public List<TaskLine> Tasks()
        {
            var list = new List<TaskLine>();
            if (Car == null) return list;
            var tyreHubs = Car.Hubs.Where(h => h.KnownToNeedWork || (h.NeedsChange && h.State != HubState.Original)).ToList();
            bool tyresDone = tyreHubs.All(h => h.State == HubState.Secured);

            if (tyreHubs.Count > 0)
                list.Add(new TaskLine("Raise the car (Car Jack)", Car.Raised || tyresDone));
            foreach (var h in tyreHubs)
            {
                string step = h.State == HubState.Original ? "remove" : h.State == HubState.Removed ? "fit new" : h.State == HubState.FittedLoose ? "tighten" : "done";
                list.Add(new TaskLine($"{Names.CornerShort[h.Index]} tyre -> {Names.Tyre(h.Target)}  [{step}]", h.State == HubState.Secured));
            }
            foreach (var p in Car.Parts)
                if (p.Known && p.HadProblem) list.Add(new TaskLine(p.TaskText, !p.HasProblem));
            foreach (var h in Car.Hubs)
                if (h.BrakeHadFault) list.Add(new TaskLine($"Cool {Names.CornerShort[h.Index]} brake (Coolant)", !h.BrakeHot));
            if (tyreHubs.Count > 0)
                list.Add(new TaskLine("Lower the car (Car Jack)", !Car.Raised && tyresDone));
            list.Add(new TaskLine("Pull the RELEASE lever", State == GameState.Releasing || (State == GameState.Results && Won)));
            return list;
        }

        public int UninspectedCount
        {
            get
            {
                if (Car == null) return 0;
                return Car.Hubs.Count(h => h.Inspectable) + Car.Parts.Count(p => p.Inspectable);
            }
        }

        /// <summary>Step-by-step guidance for the tutorial level.</summary>
        public string NextStepHint()
        {
            if (Car == null) return null;
            var p = Player;
            var loose = Car.Hubs.FirstOrDefault(h => h.State == HubState.FittedLoose);
            var empty = Car.Hubs.FirstOrDefault(h => h.State == HubState.Removed);
            var worn = Car.Hubs.FirstOrDefault(h => h.State == HubState.Original && h.KnownToNeedWork);

            if (loose != null)
                return p.Tool == ToolType.WheelGun
                    ? $"Tighten the {Names.Corner[loose.Index]} nut with the WHEEL GUN (hold E)"
                    : "Grab the WHEEL GUN from the workbench";
            if (empty != null)
                return p.Tyre == empty.Target
                    ? $"Fit the tyre onto the empty {Names.Corner[empty.Index]} hub (hold E)"
                    : $"Fetch a {Names.Tyre(empty.Target)} tyre from the tyre stacks (right side of the garage)";
            if (worn != null)
            {
                if (!Car.Raised)
                    return p.Tool == ToolType.CarJack
                        ? "Use the jack on the yellow JACK POINT at the car's nose (hold E)"
                        : "Pick up the CAR JACK from the workbench (back wall)";
                return p.Tool == ToolType.WheelGun
                    ? $"Remove the {Names.Corner[worn.Index]} wheel with the WHEEL GUN (hold E)"
                    : "Pick up the WHEEL GUN from the workbench";
            }
            if (Car.Raised)
                return p.Tool == ToolType.CarJack ? "Lower the car at the JACK POINT (hold E)" : "Pick up the CAR JACK to lower the car";
            return "Pull the RELEASE lever on the pit wall (in front of the car)";
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace PitStopPanic
{
    /// <summary>
    /// All 2D UI drawn with Unity's immediate-mode GUI (no Canvas/prefabs needed):
    /// main menu, briefing, in-game HUD (timer, tasks, prompts, radio, inspection), pause and results.
    /// Everything is laid out on a virtual 1080-pixel-high canvas and scaled to the window.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        const float H = 1080f;
        float W;
        bool _init;
        Texture2D _white;
        GUIStyle _title, _h1, _h2, _body, _small, _timer, _btn, _center, _round;
        readonly Dictionary<Color, Texture2D> _texCache = new Dictionary<Color, Texture2D>();

        static readonly Color Panel = new Color(0.04f, 0.06f, 0.08f, 0.82f);
        static readonly Color PanelLight = new Color(0.08f, 0.12f, 0.15f, 0.9f);

        GameManager GM => GameManager.I;

        Texture2D Tex(Color c)
        {
            if (_texCache.TryGetValue(c, out var t) && t != null) return t;
            t = new Texture2D(1, 1);
            t.SetPixel(0, 0, c);
            t.Apply();
            _texCache[c] = t;
            return t;
        }

        /// <summary>White rounded-rectangle texture, 9-sliced by a GUIStyle and tinted with GUI.color.</summary>
        static Texture2D RoundedTex(Color c, int size = 32, float radius = 12f)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius)));
                    float dy = Mathf.Max(0f, Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius)));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(radius - d + 0.5f);
                    t.SetPixel(x, y, new Color(c.r, c.g, c.b, c.a * a));
                }
            t.Apply();
            return t;
        }

        /// <summary>Rounded translucent panel.</summary>
        void Round(Rect r, Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            GUI.color = c;
            _round.Draw(r, GUIContent.none, false, false, false, false);
            GUI.color = old;
        }

        GUIStyle Style(int size, FontStyle fs = FontStyle.Normal, TextAnchor a = TextAnchor.UpperLeft)
        {
            var s = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = fs, alignment = a, wordWrap = true, richText = true };
            s.normal.textColor = Color.white;
            return s;
        }

        void Init()
        {
            _init = true;
            _white = Tex(Color.white);
            _title = Style(92, FontStyle.Bold, TextAnchor.MiddleCenter);
            _h1 = Style(44, FontStyle.Bold);
            _h2 = Style(30, FontStyle.Bold);
            _body = Style(24);
            _small = Style(19);
            _timer = Style(64, FontStyle.Bold, TextAnchor.MiddleCenter);
            _center = Style(26, FontStyle.Bold, TextAnchor.MiddleCenter);
            _round = new GUIStyle { border = new RectOffset(12, 12, 12, 12) };
            _round.normal.background = RoundedTex(Color.white);
            _btn = new GUIStyle(GUI.skin.button) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, border = new RectOffset(12, 12, 12, 12) };
            _btn.normal.background = RoundedTex(Palette.Teal);
            _btn.hover.background = RoundedTex(Palette.Orange);
            _btn.active.background = RoundedTex(new Color(0.8f, 0.35f, 0f));
            _btn.normal.textColor = _btn.hover.textColor = _btn.active.textColor = Color.white;
        }

        // ---------- drawing helpers ----------
        void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _white);
            GUI.color = old;
        }

        void Text(Rect r, string t, GUIStyle s, Color c, bool shadow = true)
        {
            var old = s.normal.textColor;
            if (shadow)
            {
                s.normal.textColor = new Color(0, 0, 0, c.a * 0.8f);
                GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), t, s);
            }
            s.normal.textColor = c;
            GUI.Label(r, t, s);
            s.normal.textColor = old;
        }

        bool Button(Rect r, string label)
        {
            bool clicked = GUI.Button(r, label, _btn);
            if (clicked) GM.Audio.Play(Sfx.Click);
            return clicked;
        }

        static string FormatTime(float t)
        {
            t = Mathf.Max(0f, t);
            return string.Format("{0}:{1:00.0}", (int)(t / 60f), t % 60f);
        }

        static Color MedalColor(string m)
        {
            switch (m)
            {
                case "GOLD": return new Color(1f, 0.8f, 0.2f);
                case "SILVER": return new Color(0.8f, 0.85f, 0.9f);
                case "BRONZE": return new Color(0.85f, 0.55f, 0.3f);
                default: return Color.grey;
            }
        }

        // ---------- main entry ----------
        void OnGUI()
        {
            if (GM == null) return;
            if (!_init) Init();
            float s = Screen.height / H;
            W = Screen.width / s;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));

            switch (GM.State)
            {
                case GameState.Menu: DrawMenu(); break;
                case GameState.Briefing: DrawBriefing(); break;
                case GameState.Playing:
                case GameState.Releasing: DrawHud(); break;
                case GameState.Paused: DrawHud(); DrawPause(); break;
                case GameState.Results: DrawResults(); break;
            }
        }

        // ================= MENU =================
        static readonly Color Card = new Color(0.05f, 0.07f, 0.09f, 0.9f);
        static readonly Color Muted = new Color(0.68f, 0.76f, 0.82f);

        void Chip(Rect r, string key)
        {
            Round(r, new Color(1f, 1f, 1f, 0.14f));
            Text(r, key, Style(17, FontStyle.Bold, TextAnchor.MiddleCenter), Color.white, false);
        }

        void DrawMenu()
        {
            Fill(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, 0.5f));
            float cw = Mathf.Min(1500f, W - 80f);           // content width
            float x0 = (W - cw) / 2f, y0 = 120f;
            float leftW = cw * 0.55f, gap = 36f, rightX = x0 + leftW + gap, rightW = cw - leftW - gap;

            // ---- header ----
            Text(new Rect(x0, y0, cw, 100), "PIT STOP PANIC!", Style(84, FontStyle.Bold, TextAnchor.MiddleLeft), Palette.Orange);
            Text(new Rect(x0 + 4, y0 + 96, cw, 34), "A 3D pit-crew time-management game  \u00b7  Volta Racing #27", Style(24, FontStyle.Normal, TextAnchor.MiddleLeft), Muted);
            Fill(new Rect(x0 + 4, y0 + 140, 140, 4), Palette.Orange);

            // ---- level cards ----
            float top = y0 + 180f;
            Text(new Rect(x0, top - 2, leftW, 30), "SELECT A PIT STOP", Style(18, FontStyle.Bold, TextAnchor.MiddleLeft), Palette.Orange, false);
            float cardH = 160f, cardGap = 18f, cy = top + 40f;
            for (int i = 0; i < Levels.All.Length; i++)
            {
                var sc = Levels.All[i];
                var r = new Rect(x0, cy, leftW, cardH);
                Round(r, Card);
                // number badge
                var badge = new Rect(r.x + 22, r.y + (cardH - 92) / 2f, 92, 92);
                Round(badge, new Color(Palette.Orange.r, Palette.Orange.g, Palette.Orange.b, 0.9f));
                Text(badge, (i + 1).ToString(), Style(54, FontStyle.Bold, TextAnchor.MiddleCenter), Color.white, false);
                // titles
                string title = sc.Title.Contains(" - ") ? sc.Title.Substring(sc.Title.IndexOf(" - ") + 3) : sc.Title;
                float tx = r.x + 138, tw = r.width - 138 - 200;
                Text(new Rect(tx, r.y + 24, tw, 40), title, Style(30, FontStyle.Bold, TextAnchor.MiddleLeft), Color.white);
                Text(new Rect(tx, r.y + 64, tw, 30), sc.Tagline, Style(21, FontStyle.Normal, TextAnchor.MiddleLeft), Muted, false);
                int best = GameManager.BestScore(i);
                string medal = GameManager.BestMedal(i);
                Text(new Rect(tx, r.y + 106, 160, 28), $"{sc.TimeLimit:0} s limit", Style(18, FontStyle.Normal, TextAnchor.MiddleLeft), new Color(0.85f, 0.85f, 0.85f), false);
                Text(new Rect(tx + 150, r.y + 106, tw - 150, 28), best > 0 ? $"Best {best}  \u00b7  {medal}" : "Not completed yet",
                    Style(18, best > 0 ? FontStyle.Bold : FontStyle.Normal, TextAnchor.MiddleLeft), best > 0 ? MedalColor(medal) : new Color(0.55f, 0.6f, 0.65f), false);
                if (Button(new Rect(r.xMax - 180, r.y + (cardH - 60) / 2f, 156, 60), "PLAY")) GM.StartLevel(i);
                cy += cardH + cardGap;
            }
            float cardsBottom = cy - cardGap;

            // ---- right panel: how to play + controls ----
            var pnl = new Rect(rightX, top + 40f, rightW, cardsBottom - (top + 40f));
            Round(pnl, Card);
            float px = pnl.x + 28, pw = pnl.width - 56, py = pnl.y + 22;
            Text(new Rect(px, py, pw, 32), "HOW TO PLAY", Style(22, FontStyle.Bold, TextAnchor.MiddleLeft), Palette.Orange, false);
            py += 42;
            string[] steps =
            {
                "Read the briefing",
                "Inspect parts with yellow markers (hold F)",
                "Grab the right tool from the workbench",
                "Raise the car, do the jobs, lower it",
                "Pull the release lever on the pit wall"
            };
            for (int i = 0; i < steps.Length; i++)
            {
                var n = new Rect(px, py + 2, 28, 28);
                Round(n, new Color(Palette.Teal.r, Palette.Teal.g, Palette.Teal.b, 0.95f));
                Text(n, (i + 1).ToString(), Style(16, FontStyle.Bold, TextAnchor.MiddleCenter), Color.white, false);
                Text(new Rect(px + 42, py, pw - 42, 32), steps[i], Style(20, FontStyle.Normal, TextAnchor.MiddleLeft), Color.white, false);
                py += 34;
            }
            py += 8;
            Fill(new Rect(px, py, pw, 1), new Color(1, 1, 1, 0.15f));
            py += 16;
            Text(new Rect(px, py, pw, 30), "CONTROLS", Style(22, FontStyle.Bold, TextAnchor.MiddleLeft), Palette.Orange, false);
            py += 40;
            string[,] keys =
            {
                { "WASD", "Move" }, { "SHIFT", "Sprint" },
                { "MOUSE", "Look around" }, { "ESC", "Pause" },
                { "E / LMB", "Use (hold)" }, { "Q", "Put down" },
                { "F / RMB", "Inspect (hold)" }, { "SPACE", "Start stop" },
            };
            float colW = pw / 2f;
            for (int k = 0; k < keys.GetLength(0); k++)
            {
                float kx = px + (k % 2) * colW, ky = py + (k / 2) * 34;
                Chip(new Rect(kx, ky + 2, 96, 28), keys[k, 0]);
                Text(new Rect(kx + 108, ky, colW - 110, 32), keys[k, 1], Style(19, FontStyle.Normal, TextAnchor.MiddleLeft), Color.white, false);
            }
            py += 4 * 34 + 10;
            Fill(new Rect(px, py, pw, 1), new Color(1, 1, 1, 0.15f));
            py += 12;
            Text(new Rect(px, py, pw, 28), "Each mistake costs 3 seconds.", Style(18, FontStyle.Normal, TextAnchor.MiddleLeft), Muted, false);
            Text(new Rect(px, py + 26, pw, 28), "Fail: time runs out  \u00b7  5 mistakes  \u00b7  unsafe release", Style(18, FontStyle.Bold, TextAnchor.MiddleLeft), new Color(1f, 0.55f, 0.5f), false);

            // ---- footer ----
            float fy = cardsBottom + 30f;
            if (Button(new Rect(x0, fy, 150, 52), "QUIT")) GM.Quit();
            Text(new Rect(x0, fy, cw, 52), "CMIS 3150 Term Project  \u00b7  Mariam Kerzazi  \u00b7  Unity & C#",
                Style(17, FontStyle.Normal, TextAnchor.MiddleRight), new Color(0.6f, 0.66f, 0.7f), false);
        }

        // ================= BRIEFING =================
        void DrawBriefing()
        {
            Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.35f));
            var sc = GM.Scenario;
            var r = new Rect(W / 2f - 600f, 140f, 1200f, 760f);
            Round(r, Panel);
            Fill(new Rect(r.x + 16, r.y + 10, r.width - 32, 5), Palette.Orange);
            Text(new Rect(r.x + 40, r.y + 30, r.width - 80, 40), "PIT STOP BRIEFING", _small, Palette.Orange);
            Text(new Rect(r.x + 40, r.y + 60, r.width - 80, 60), sc.Title, _h1, Color.white);
            Text(new Rect(r.x + 40, r.y + 125, r.width - 80, 40),
                $"Time limit: {sc.TimeLimit:0} s    |    Max mistakes: {Levels.MaxMistakes}    |    Penalty: -{Levels.MistakePenaltySeconds:0} s per mistake",
                _body, new Color(0.8f, 0.9f, 0.95f));

            float y = r.y + 190f;
            foreach (var line in sc.Briefing)
            {
                Text(new Rect(r.x + 40, y, 24, 36), ">", _body, Palette.Orange);
                Text(new Rect(r.x + 70, y, r.width - 110, 70), line, _body, Color.white);
                y += 58f;
            }

            if (Button(new Rect(r.x + r.width / 2f - 230f, r.yMax - 110f, 300f, 70f), "START  (Space)")) GM.BeginStop();
            if (Button(new Rect(r.x + r.width / 2f + 90f, r.yMax - 110f, 160f, 70f), "MENU")) GM.GoToMenu();
        }

        // ================= TEAM RADIO =================
        // A large banner at the bottom centre, beside the equipment panel and below the
        // inspection report, so it never hides behind the task list or the toasts.
        // It pops in, has a blinking "live" light, and fades out at the end.
        GUIStyle _radioTitle, _radioBody;

        void DrawRadio()
        {
            if (string.IsNullOrEmpty(GM.RadioText) || Time.unscaledTime >= GM.RadioUntil) return;
            float shown = 6f - (GM.RadioUntil - Time.unscaledTime);        // seconds since it appeared (radio lasts 6 s)
            float pop = Mathf.Clamp01(shown / 0.2f);                       // 0.2 s pop-in
            float fade = Mathf.Clamp01((GM.RadioUntil - Time.unscaledTime) / 0.5f);
            float a = Mathf.Min(1f, fade);

            float left = 480f;                                             // just right of the equipment panel
            float width = Mathf.Min(980f, W - left - 20f);
            float x = Mathf.Max(left, W / 2f - width / 2f);
            if (x + width > W - 20f) x = W - 20f - width;
            float h = 112f;
            var rr = new Rect(x, H - 172f + (1f - pop) * 40f, width, h);

            bool blink = Mathf.Repeat(Time.unscaledTime, 0.6f) < 0.3f;
            Round(rr, new Color(0.04f, 0.12f, 0.3f, 0.95f * a));
            Fill(new Rect(rr.x, rr.y, rr.width, 4), new Color(Palette.Yellow.r, Palette.Yellow.g, Palette.Yellow.b, a));
            Fill(new Rect(rr.x + 16, rr.y + 18, 14, 14), blink ? new Color(1f, 0.2f, 0.15f, a) : new Color(0.4f, 0.1f, 0.1f, a));
            if (_radioTitle == null) { _radioTitle = Style(22, FontStyle.Bold); _radioBody = Style(28, FontStyle.Bold); }
            Text(new Rect(rr.x + 40, rr.y + 10, 400, 30), "TEAM RADIO", _radioTitle, new Color(Palette.Yellow.r, Palette.Yellow.g, Palette.Yellow.b, a));
            Text(new Rect(rr.x + 20, rr.y + 42, rr.width - 40, 64), GM.RadioText, _radioBody, new Color(1f, 1f, 1f, a));
        }

        // ================= IN-GAME HUD =================
        void DrawHud()
        {
            var p = GM.Player;

            // mistake flash
            if (Time.unscaledTime < GM.FlashUntil) Fill(new Rect(0, 0, W, H), new Color(1f, 0f, 0f, 0.22f));

            // ---- timer ----
            float t = GM.TimeLeft;
            Color tc = t < 10f ? (Mathf.Repeat(Time.unscaledTime, 0.5f) < 0.25f ? Palette.Red : Color.white)
                     : t < 20f ? Palette.Orange : Color.white;
            var tr = new Rect(W / 2f - 170f, 16f, 340f, 100f);
            Round(tr, Panel);
            Text(new Rect(tr.x, tr.y + 2, tr.width, 70), FormatTime(t), _timer, tc);
            Text(new Rect(tr.x, tr.y + 66, tr.width, 30), GM.Scenario.Title.ToUpper(), Style(16, FontStyle.Bold, TextAnchor.MiddleCenter), new Color(0.75f, 0.85f, 0.9f), false);

            // ---- task list (top-left) ----
            var tasks = GM.Tasks();
            float listH = 70f + tasks.Count * 34f + 40f;
            string next = GM.Scenario.Tutorial && GM.State == GameState.Playing ? GM.NextStepHint() : null;
            if (next != null) listH += 90f;
            var lr = new Rect(20f, 16f, 500f, listH);
            Round(lr, Panel);
            Text(new Rect(lr.x + 18, lr.y + 12, 400, 36), "PIT STOP TASKS", _h2, Palette.Orange);
            float y = lr.y + 60f;
            foreach (var task in tasks)
            {
                var box = new Rect(lr.x + 18, y + 6, 20, 20);
                Fill(box, task.Done ? Palette.Green : new Color(1, 1, 1, 0.25f));
                if (!task.Done) Fill(new Rect(box.x + 3, box.y + 3, 14, 14), PanelLight);
                Text(new Rect(lr.x + 50, y, lr.width - 60, 34), task.Text, _body,
                    task.Done ? new Color(0.55f, 0.65f, 0.6f) : Color.white);
                y += 34f;
            }
            int un = GM.UninspectedCount;
            Text(new Rect(lr.x + 18, y + 4, lr.width - 30, 32),
                un > 0 ? $"? {un} component(s) not yet inspected" : "All components inspected",
                _small, un > 0 ? Palette.Yellow : new Color(0.6f, 0.8f, 0.6f));
            if (next != null)
            {
                y += 42f;
                Round(new Rect(lr.x + 10, y, lr.width - 20, 80), new Color(0.6f, 0.25f, 0f, 0.6f));
                Text(new Rect(lr.x + 22, y + 4, lr.width - 40, 26), "NEXT STEP", _small, Palette.Yellow);
                Text(new Rect(lr.x + 22, y + 28, lr.width - 40, 52), next, _small, Color.white);
            }

            // ---- status (top-right) ----
            var sr = new Rect(W - 360f, 16f, 340f, 130f);
            Round(sr, Panel);
            Text(new Rect(sr.x + 18, sr.y + 10, 300, 30), "MISTAKES", _small, new Color(0.8f, 0.8f, 0.8f));
            for (int i = 0; i < Levels.MaxMistakes; i++)
                Fill(new Rect(sr.x + 18 + i * 40, sr.y + 42, 32, 20), i < GM.Mistakes ? Palette.Red : new Color(1, 1, 1, 0.18f));
            Text(new Rect(sr.x + 18, sr.y + 72, 320, 30),
                GM.Car != null && GM.Car.Raised ? "CAR: RAISED ON JACK" : "CAR: ON THE GROUND", _small,
                GM.Car != null && GM.Car.Raised ? Palette.Yellow : new Color(0.7f, 0.9f, 1f));
            Text(new Rect(sr.x + 18, sr.y + 98, 320, 30), $"Correct actions: {GM.CorrectActions}", _small, new Color(0.6f, 1f, 0.7f));

            // ---- toasts (right side) ----
            float ty = 170f;
            for (int i = GM.Toasts.Count - 1; i >= 0; i--)
            {
                var m = GM.Toasts[i];
                float a = Mathf.Clamp01((m.Until - Time.unscaledTime) / 0.5f);
                var r = new Rect(W - 620f, ty, 600f, 56f);
                Round(r, new Color(0, 0, 0, 0.55f * a));
                Text(new Rect(r.x + 14, r.y + 4, r.width - 20, r.height), m.Text, _small, new Color(m.Color.r, m.Color.g, m.Color.b, a));
                ty += 62f;
            }

            if (GM.State == GameState.Playing)
            {
                // ---- crosshair ----
                Color ch = p.Hover != null ? Palette.Yellow : new Color(1, 1, 1, 0.8f);
                Fill(new Rect(W / 2f - 4, H / 2f - 4, 8, 8), ch);

                // ---- hovered object + prompts ----
                if (p.Hover != null)
                {
                    float py = H / 2f + 40f;
                    Text(new Rect(W / 2f - 400, py, 800, 40), p.Hover.DisplayName, Style(30, FontStyle.Bold, TextAnchor.MiddleCenter), Color.white);
                    if (!string.IsNullOrEmpty(p.Hover.Status))
                        Text(new Rect(W / 2f - 450, py + 38, 900, 34), p.Hover.Status, Style(22, FontStyle.Normal, TextAnchor.MiddleCenter), new Color(0.8f, 0.9f, 1f));
                    py += 82f;
                    if (p.Busy)
                    {
                        Text(new Rect(W / 2f - 300, py, 600, 30), p.ProgressLabel, _center, Palette.Orange);
                        var bar = new Rect(W / 2f - 220, py + 36, 440, 22);
                        Fill(bar, new Color(0, 0, 0, 0.6f));
                        Fill(new Rect(bar.x + 3, bar.y + 3, (bar.width - 6) * Mathf.Clamp01(p.Progress), bar.height - 6), Palette.Orange);
                    }
                    else
                    {
                        var a = p.HoverAction;
                        if (a != null)
                        {
                            string label = a.Blocked ? a.Label : $"[E]  {(a.Duration > 0.01f ? "Hold: " : "")}{a.Label}";
                            Text(new Rect(W / 2f - 450, py, 900, 34), label, _center, a.Blocked ? new Color(1f, 0.85f, 0.4f) : Color.white);
                            py += 36f;
                        }
                        if (p.Hover.Inspectable)
                            Text(new Rect(W / 2f - 400, py, 800, 34), "[F]  Hold: Inspect", _center, new Color(0.4f, 0.9f, 1f));
                    }
                }

                // ---- inspection report ----
                if (Time.unscaledTime < GM.InspectUntil)
                {
                    var ir = new Rect(W / 2f - 460f, H - 300f, 920f, 110f);
                    Round(ir, new Color(0.02f, 0.2f, 0.25f, 0.9f));
                    Fill(new Rect(ir.x + 10, ir.y + 12, 5, ir.height - 24), new Color(0.4f, 0.9f, 1f));
                    Text(new Rect(ir.x + 26, ir.y + 8, ir.width - 40, 30), "INSPECTION: " + GM.InspectTitle, _small, new Color(0.4f, 0.9f, 1f));
                    Text(new Rect(ir.x + 26, ir.y + 38, ir.width - 40, 70), GM.InspectText, _body, Color.white);
                }
            }

            // ---- equipment (bottom-left) ----
            var er = new Rect(20f, H - 150f, 440f, 130f);
            Round(er, Panel);
            Text(new Rect(er.x + 18, er.y + 10, 400, 26), "EQUIPMENT", _small, Palette.Orange);
            Fill(new Rect(er.x + 18, er.y + 46, 22, 22), p.Tool == ToolType.None ? new Color(1, 1, 1, 0.15f) : Models.ToolColor(p.Tool));
            Text(new Rect(er.x + 52, er.y + 40, 380, 32), "Tool: " + (p.Tool == ToolType.None ? "-" : Names.Tool(p.Tool)), _body, Color.white);
            Fill(new Rect(er.x + 18, er.y + 82, 22, 22), p.Tyre == Compound.None ? new Color(1, 1, 1, 0.15f) : Palette.CompoundColor(p.Tyre));
            Text(new Rect(er.x + 52, er.y + 76, 380, 32), "Tyre: " + (p.Tyre == Compound.None ? "-" : Names.Tyre(p.Tyre)), _body, Color.white);

            // ---- team radio (bottom centre, drawn LAST so nothing covers it) ----
            DrawRadio();

            // ---- controls (bottom-right) ----
            Text(new Rect(W - 860f, H - 44f, 840f, 30f),
                "WASD move  |  Shift sprint  |  E use  |  F inspect  |  Q put down  |  M music  |  Esc pause",
                Style(18, FontStyle.Normal, TextAnchor.MiddleRight), new Color(1, 1, 1, 0.75f));
        }

        // ================= PAUSE =================
        void DrawPause()
        {
            Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.6f));
            Text(new Rect(0, 300, W, 100), "PAUSED", _title, Color.white);
            float x = W / 2f - 160f;
            if (Button(new Rect(x, 450, 320, 70), "RESUME")) GM.TogglePause();
            if (Button(new Rect(x, 540, 320, 70), "RESTART STOP")) GM.Restart();
            if (Button(new Rect(x, 630, 320, 70), "MAIN MENU")) GM.GoToMenu();
            if (Button(new Rect(x, 720, 320, 70), GM.Audio.MusicOn ? "MUSIC: ON" : "MUSIC: OFF")) GM.Audio.ToggleMusic();
        }

        void Row(ref float y, float lx, float vx, string k, string v, Color c)
        {
            Text(new Rect(lx, y, 420, 40), k, _h2, new Color(0.75f, 0.85f, 0.9f));
            Text(new Rect(vx, y, 320, 40), v, _h2, c);
            y += 50f;
        }

        // ================= RESULTS =================
        void DrawResults()
        {
            Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.55f));
            var r = new Rect(W / 2f - 560f, 110f, 1120f, 820f);
            Round(r, Panel);
            Color head = GM.Won ? Palette.Green : Palette.Red;
            Fill(new Rect(r.x + 16, r.y + 12, r.width - 32, 6), head);
            Text(new Rect(r.x, r.y + 30, r.width, 100), GM.Won ? "PIT STOP COMPLETE!" : "PIT STOP FAILED", Style(72, FontStyle.Bold, TextAnchor.MiddleCenter), head);
            Text(new Rect(r.x + 60, r.y + 135, r.width - 120, 80), GM.ResultReason, Style(26, FontStyle.Normal, TextAnchor.MiddleCenter), Color.white);

            float y = r.y + 240f;
            float lx = r.x + 200f, vx = r.x + 640f;
            Row(ref y, lx, vx, "Stop time", FormatTime(GM.Elapsed), Color.white);
            Row(ref y, lx, vx, "Time remaining", FormatTime(GM.TimeLeft), Color.white);
            Row(ref y, lx, vx, "Mistakes", $"{GM.Mistakes} / {Levels.MaxMistakes}  (-{GM.Mistakes * Levels.MistakePenaltySeconds:0} s)", GM.Mistakes == 0 ? Palette.Green : Palette.Orange);
            Row(ref y, lx, vx, "Correct actions", GM.CorrectActions.ToString(), Color.white);
            Row(ref y, lx, vx, "Accuracy", $"{GM.Accuracy * 100f:0}%", Color.white);
            Row(ref y, lx, vx, "Score", GM.Score + (GM.NewBest ? "   NEW BEST!" : ""), Palette.Yellow);
            Row(ref y, lx, vx, "Rating", GM.Medal, MedalColor(GM.Medal));

            float by = r.yMax - 120f;
            float bx = r.x + r.width / 2f;
            bool hasNext = GM.Won && GM.LevelIndex + 1 < Levels.All.Length;
            if (hasNext)
            {
                if (Button(new Rect(bx - 400, by, 240, 70), "RETRY (R)")) GM.Restart();
                if (Button(new Rect(bx - 120, by, 240, 70), "NEXT STOP")) GM.NextLevel();
                if (Button(new Rect(bx + 160, by, 240, 70), "MENU")) GM.GoToMenu();
            }
            else
            {
                if (Button(new Rect(bx - 260, by, 240, 70), "RETRY (R)")) GM.Restart();
                if (Button(new Rect(bx + 20, by, 240, 70), "MENU")) GM.GoToMenu();
            }
        }
    }
}

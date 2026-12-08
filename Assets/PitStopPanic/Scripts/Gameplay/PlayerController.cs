using UnityEngine;

namespace PitStopPanic
{
    /// <summary>
    /// First-person pit-crew member: WASD movement, mouse look, ray-cast interaction,
    /// hold-to-perform actions, hold-to-inspect, one tool in the right hand and one tyre in the left.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public const float Reach = 3.3f;
        public const float InspectSeconds = 0.6f;

        public Camera Cam { get; private set; }
        public ToolType Tool { get; private set; }
        public Compound Tyre { get; private set; }
        public bool InputEnabled;
        public float LookSensitivity = 2.0f;
        public float WalkSpeed = 4.2f, SprintSpeed = 6.8f;

        public Interactable Hover { get; private set; }
        public PitAction HoverAction { get; private set; }
        public float Progress { get; private set; }
        public string ProgressLabel { get; private set; }
        public bool Busy => _active != null || _inspecting;

        CharacterController _cc;
        float _yaw, _pitch, _vy;
        Transform _toolHand, _tyreHand;
        GameObject _toolModel, _tyreModel;
        PitAction _active;
        Interactable _activeTarget, _inspectTarget;
        bool _inspecting;
        float _bob, _shake, _fov = 70f;
        static readonly Vector3 CamBase = new Vector3(0, 1.62f, 0);

        GameManager GM => GameManager.I;

        public static PlayerController Create(Transform parent)
        {
            var go = new GameObject("Player");
            go.transform.SetParent(parent, false);
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0, 0.9f, 0);
            cc.stepOffset = 0.3f;
            var p = go.AddComponent<PlayerController>();

            var camGo = new GameObject("PlayerCamera");
            camGo.transform.SetParent(go.transform, false);
            camGo.transform.localPosition = new Vector3(0, 1.62f, 0);
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 70f;
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 300f;
            cam.clearFlags = CameraClearFlags.Skybox;
            camGo.AddComponent<AudioListener>();
            p.Cam = cam;
            RenderPolish.Apply(cam, go.transform);

            p._toolHand = Shapes.Empty("ToolHand", camGo.transform, new Vector3(0.32f, -0.28f, 0.55f), new Vector3(0, -8, 0)).transform;
            p._tyreHand = Shapes.Empty("TyreHand", camGo.transform, new Vector3(-0.42f, -0.4f, 0.75f), new Vector3(10, 20, 0)).transform;
            // gloved hands + team sleeves (shown while holding something)
            p._rightArm = BuildArm(p._toolHand, new Vector3(0.0f, -0.1f, -0.02f), 1f);
            p._leftArm = BuildArm(p._tyreHand, new Vector3(0.22f, 0.0f, -0.05f), -1f);
            p._rightArm.SetActive(false);
            p._leftArm.SetActive(false);
            return p;
        }

        GameObject _rightArm, _leftArm;

        static GameObject BuildArm(Transform hand, Vector3 gripPos, float side)
        {
            var arm = Shapes.Empty("Arm", hand, gripPos);
            Shapes.Ball("Glove", arm.transform, Vector3.zero, 0.1f, new Color(0.07f, 0.07f, 0.08f), false, 0.3f).transform.localScale = new Vector3(0.09f, 0.11f, 0.12f);
            var sleeve = Shapes.Capsule("Sleeve", arm.transform, new Vector3(side * 0.06f, -0.08f, -0.22f), new Vector3(0.1f, 0.2f, 0.1f), Palette.Teal, false);
            sleeve.transform.localRotation = Quaternion.Euler(70f, 0, -side * 18f);
            Shapes.Box("Cuff", arm.transform, new Vector3(side * 0.02f, -0.02f, -0.07f), new Vector3(0.1f, 0.1f, 0.03f), Palette.Orange, false).transform.localRotation = Quaternion.Euler(70f, 0, -side * 18f);
            return arm;
        }

        /// <summary>Camera shake (mistakes, the jack dropping, the car launching).</summary>
        public void Shake(float amount) { _shake = Mathf.Max(_shake, amount); }

        void Awake() { _cc = GetComponent<CharacterController>(); }

        /// <summary>Places the camera rig directly (menu fly-around); pitch in degrees.</summary>
        public void SetPose(Vector3 pos, float yaw, float pitch)
        {
            Teleport(pos, yaw);
            _pitch = pitch;
            Cam.transform.localRotation = Quaternion.Euler(_pitch, 0, 0);
        }

        public void Teleport(Vector3 pos, float yaw)
        {
            _cc.enabled = false;
            transform.position = pos;
            _cc.enabled = true;
            _yaw = yaw;
            _pitch = 8f;
            _vy = 0f;
            transform.rotation = Quaternion.Euler(0, _yaw, 0);
            Cam.transform.localRotation = Quaternion.Euler(_pitch, 0, 0);
        }

        public void ResetHands()
        {
            SetTool(ToolType.None);
            ClearTyre(false);
            CancelAll();
        }

        void Update()
        {
            CameraEffects();
            if (!InputEnabled)
            {
                CancelAll();
                SetHover(null);
                return;
            }
            Look();
            Move();
            UpdateHover();
            UpdateInteraction();
            if (GameInput.DropDown && !Busy)
            {
                if (Tyre != Compound.None) ClearTyre();
                else if (Tool != ToolType.None) ReturnTool();
            }
            AnimateHands();
        }

        void Look()
        {
            var l = GameInput.Look * LookSensitivity;
            _yaw += l.x;
            _pitch = Mathf.Clamp(_pitch - l.y, -80f, 80f);
            transform.rotation = Quaternion.Euler(0, _yaw, 0);
            Cam.transform.localRotation = Quaternion.Euler(_pitch, 0, 0);
        }

        void Move()
        {
            var m = GameInput.Move;
            float speed = GameInput.Sprint ? SprintSpeed : WalkSpeed;
            if (Busy) speed *= 0.35f; // you can shuffle, but not run, while working
            Vector3 dir = transform.right * m.x + transform.forward * m.y;
            if (_cc.isGrounded && _vy < 0f) _vy = -2f;
            _vy += Physics.gravity.y * Time.deltaTime;
            _cc.Move((dir * speed + Vector3.up * _vy) * Time.deltaTime);
            _bob += m.magnitude * speed * Time.deltaTime * 2.2f;
        }

        void UpdateHover()
        {
            Interactable hit = null;
            var ray = new Ray(Cam.transform.position, Cam.transform.forward);
            if (Physics.Raycast(ray, out var info, Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
                hit = info.collider.GetComponentInParent<Interactable>();
            SetHover(hit);
            HoverAction = Hover != null ? Hover.GetAction(this) : null;
        }

        void SetHover(Interactable i)
        {
            if (i == Hover) return;
            if (Hover != null) Hover.SetHighlight(false);
            Hover = i;
            if (Hover != null) Hover.SetHighlight(true);
        }

        void UpdateInteraction()
        {
            float dt = Time.deltaTime;

            if (_active != null)
            {
                if (!GameInput.Interact || Hover != _activeTarget) { CancelAll(); return; }
                Progress += dt / _active.Duration;
                if (Progress >= 1f)
                {
                    var a = _active;
                    var target = _activeTarget;
                    CancelAll();
                    a.OnComplete?.Invoke();
                    if (target) target.RefreshHighlight();
                }
                return;
            }

            if (_inspecting)
            {
                if (!GameInput.Inspect || Hover != _inspectTarget) { CancelAll(); return; }
                Progress += dt / InspectSeconds;
                if (Progress >= 1f)
                {
                    var target = _inspectTarget;
                    CancelAll();
                    target.OnInspected();
                    GM.ShowInspection(target.DisplayName, target.InspectReport());
                }
                return;
            }

            if (Hover == null) return;

            if (GameInput.InteractDown && HoverAction != null)
            {
                var a = HoverAction;
                if (a.Blocked) { GM.Hint(a.Label); return; }
                if (a.Duration <= 0.01f)
                {
                    a.OnComplete?.Invoke();
                    Hover.RefreshHighlight();
                    return;
                }
                _active = a;
                _activeTarget = Hover;
                Progress = 0f;
                ProgressLabel = a.Label;
                GM.Audio.StartLoop(a.LoopSound);
            }
            else if (GameInput.InspectDown && Hover.Inspectable)
            {
                _inspecting = true;
                _inspectTarget = Hover;
                Progress = 0f;
                ProgressLabel = "Inspecting " + Hover.DisplayName + "...";
                GM.Audio.StartLoop(Sfx.Spray);
            }
        }

        public void CancelAll()
        {
            if (_active != null || _inspecting) GM?.Audio.StopLoop();
            _active = null;
            _activeTarget = null;
            _inspecting = false;
            _inspectTarget = null;
            Progress = 0f;
            ProgressLabel = null;
        }

        void CameraEffects()
        {
            if (Cam == null) return;
            bool moving = InputEnabled && GameInput.Move.sqrMagnitude > 0.01f;
            float bobAmt = moving ? (GameInput.Sprint ? 0.045f : 0.028f) : 0f;
            Vector3 bob = new Vector3(Mathf.Cos(_bob * 0.5f) * bobAmt * 0.5f, Mathf.Abs(Mathf.Sin(_bob * 0.5f)) * bobAmt, 0);
            _shake = Mathf.MoveTowards(_shake, 0f, Time.unscaledDeltaTime * 0.6f);
            Vector3 shake = _shake > 0f ? Random.insideUnitSphere * _shake * 0.12f : Vector3.zero;
            Cam.transform.localPosition = CamBase + bob + shake;
            float targetFov = (moving && GameInput.Sprint) ? 77f : 70f;
            _fov = Mathf.Lerp(_fov, targetFov, Time.unscaledDeltaTime * 6f);
            Cam.fieldOfView = _fov;
        }

        void AnimateHands()
        {
            if (_toolModel != null)
            {
                bool busy = _active != null;
                float spin = busy && Tool == ToolType.WheelGun ? Mathf.Sin(Time.time * 70f) * 4f : 0f;
                float nod = busy && Tool != ToolType.WheelGun ? Mathf.Sin(Time.time * 22f) * 6f : 0f;
                _toolModel.transform.localRotation = Quaternion.Euler(nod, 0, spin);
            }
            float working = _active != null ? Mathf.Sin(Time.time * 40f) * 0.008f : 0f;
            float bobY = Mathf.Sin(_bob) * 0.012f;
            if (_toolHand) _toolHand.localPosition = new Vector3(0.32f + working, -0.28f + bobY, 0.55f);
            if (_tyreHand) _tyreHand.localPosition = new Vector3(-0.42f, -0.4f - bobY, 0.75f);
        }

        // ---------------- tools & tyres ----------------
        void SetTool(ToolType t)
        {
            Tool = t;
            if (_toolModel) Destroy(_toolModel);
            _toolModel = null;
            if (t != ToolType.None)
            {
                _toolModel = Models.Tool(t, _toolHand);
                if (t == ToolType.CarJack) _toolModel.transform.localScale = Vector3.one * 0.6f;
                _toolModel.transform.localPosition = Vector3.zero;
            }
            if (_rightArm) _rightArm.SetActive(t != ToolType.None);
        }

        public void EquipTool(ToolType t)
        {
            if (Tool != ToolType.None) GM.SetToolOnRack(Tool, true);
            SetTool(t);
            GM.SetToolOnRack(t, false);
            GM.Audio.Play(Sfx.Pickup);
            GM.Toast("Holding: " + Names.Tool(t), Color.white);
        }

        public void ReturnTool()
        {
            if (Tool == ToolType.None) return;
            GM.SetToolOnRack(Tool, true);
            GM.Toast(Names.Tool(Tool) + " returned to the bench", Color.white);
            SetTool(ToolType.None);
            GM.Audio.Play(Sfx.Click);
        }

        public void TakeTyre(Compound c)
        {
            ClearTyre(false);
            Tyre = c;
            _tyreModel = Models.Tyre(_tyreHand, c, false, 0.55f);
            if (_leftArm) _leftArm.SetActive(true);
            GM.Audio.Play(Sfx.Pickup);
            GM.Toast($"Carrying a {Names.Tyre(c)} tyre", Palette.CompoundColor(c));
        }

        public void ClearTyre() => ClearTyre(true);
        /// <summary>The carried tyre was fitted to the car.</summary>
        public void ConsumeTyre() => ClearTyre(false);

        void ClearTyre(bool feedback)
        {
            if (Tyre != Compound.None && feedback)
            {
                GM.Audio.Play(Sfx.Click);
                GM.Toast("Tyre put back on the stack", Color.white);
            }
            Tyre = Compound.None;
            if (_leftArm) _leftArm.SetActive(false);
            if (_tyreModel) Destroy(_tyreModel);
            _tyreModel = null;
        }
    }
}

using UnityEngine;

namespace PitStopPanic
{
    /// <summary>Background pit-crew figure built from primitives, with a simple idle animation.</summary>
    public class CrewMember : MonoBehaviour
    {
        Transform _head, _armL, _armR, _torso;
        float _phase;

        public static CrewMember Build(Transform parent, Vector3 pos, float yaw, Color suit, bool holdsBoard = false)
        {
            var root = Shapes.Empty("CrewMember", parent, pos, new Vector3(0, yaw, 0));
            var t = root.transform;
            var cm = root.AddComponent<CrewMember>();
            cm._phase = Random.Range(0f, 10f);
            Color dark = new Color(0.08f, 0.08f, 0.09f);

            for (int i = -1; i <= 1; i += 2)
            {
                Shapes.Capsule("Leg", t, new Vector3(i * 0.11f, 0.48f, 0), new Vector3(0.17f, 0.42f, 0.17f), suit, false);
                Shapes.Box("Boot", t, new Vector3(i * 0.11f, 0.05f, 0.04f), new Vector3(0.14f, 0.1f, 0.26f), dark, false, null, 0.6f);
                Shapes.Box("LegStripe", t, new Vector3(i * 0.195f, 0.5f, 0), new Vector3(0.01f, 0.6f, 0.05f), Palette.Orange, false);
            }
            cm._torso = Shapes.Empty("Torso", t, new Vector3(0, 1.0f, 0)).transform;
            Shapes.Capsule("Chest", cm._torso, new Vector3(0, 0.18f, 0), new Vector3(0.44f, 0.34f, 0.28f), suit, false);
            Shapes.Box("Belt", cm._torso, new Vector3(0, -0.06f, 0), new Vector3(0.42f, 0.07f, 0.28f), dark, false);
            Shapes.Box("ChestStripe", cm._torso, new Vector3(0, 0.3f, 0.135f), new Vector3(0.3f, 0.05f, 0.02f), Palette.Orange, false);

            cm._armL = Shapes.Empty("ArmL", cm._torso, new Vector3(-0.26f, 0.42f, 0)).transform;
            cm._armR = Shapes.Empty("ArmR", cm._torso, new Vector3(0.26f, 0.42f, 0)).transform;
            foreach (var arm in new[] { cm._armL, cm._armR })
            {
                Shapes.Capsule("Sleeve", arm, new Vector3(0, -0.28f, 0), new Vector3(0.12f, 0.3f, 0.12f), suit, false);
                Shapes.Ball("Glove", arm, new Vector3(0, -0.58f, 0), 0.11f, dark, false);
            }
            cm._armL.localRotation = Quaternion.Euler(0, 0, -8);
            cm._armR.localRotation = Quaternion.Euler(0, 0, 8);
            if (holdsBoard)
            {
                // the "lollipop" release board
                cm._armR.localRotation = Quaternion.Euler(-70, 0, 4);
                Shapes.Cyl("Pole", cm._armR, new Vector3(0, -0.6f, 0.1f), new Vector3(0.03f, 0.45f, 0.03f), Palette.Steel, false, new Vector3(-20, 0, 0));
                Shapes.Cyl("Board", cm._armR, new Vector3(0, -1.0f, 0.28f), new Vector3(0.36f, 0.01f, 0.36f), Palette.Red, false, new Vector3(-110, 0, 0));
            }

            cm._head = Shapes.Empty("Head", cm._torso, new Vector3(0, 0.62f, 0)).transform;
            Shapes.Ball("Helmet", cm._head, Vector3.zero, 0.3f, Palette.Orange, false, 0.9f);
            Shapes.Ball("Visor", cm._head, new Vector3(0, 0.0f, 0.1f), 1f, new Color(0.05f, 0.05f, 0.08f), false, 0.98f).transform.localScale = new Vector3(0.24f, 0.11f, 0.12f);
            Shapes.Box("HelmetStripe", cm._head, new Vector3(0, 0.13f, 0), new Vector3(0.05f, 0.04f, 0.3f), Palette.Teal, false);

            var col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 0.9f, 0);
            col.height = 1.8f;
            col.radius = 0.3f;
            return cm;
        }

        void Update()
        {
            float t = Time.time + _phase;
            _torso.localPosition = new Vector3(0, 1.0f + Mathf.Sin(t * 1.6f) * 0.008f, 0);
            _torso.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.7f) * 1.5f, 0, Mathf.Sin(t * 0.5f) * 1.2f);

            // glance at the player when they are close
            var gm = GameManager.I;
            float headYaw = Mathf.Sin(t * 0.35f) * 25f;
            if (gm != null && gm.Player != null)
            {
                Vector3 d = gm.Player.transform.position - transform.position;
                d.y = 0;
                if (d.magnitude < 6f)
                {
                    float want = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - transform.eulerAngles.y;
                    want = Mathf.DeltaAngle(0, want);
                    headYaw = Mathf.Clamp(want, -70f, 70f);
                }
            }
            _head.localRotation = Quaternion.Slerp(_head.localRotation, Quaternion.Euler(0, headYaw, 0), Time.deltaTime * 3f);
        }
    }
}

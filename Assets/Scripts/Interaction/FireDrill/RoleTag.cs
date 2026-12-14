using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Small sign above a person's head with their role ("Estudiante", "Decano"...). Created at runtime by
    /// NpcPerson, always faces the camera and only shows within a short distance so the screen stays clean.
    /// Colours: authorities gold, staff light blue, students white.
    /// </summary>
    public sealed class RoleTag : MonoBehaviour
    {
        private const float ShowDistance = 12f;

        private NpcPerson _person;
        private Renderer[] _renderers;
        private Transform _cam;

        public static RoleTag Create(NpcPerson person)
        {
            var go = new GameObject("RoleTag");
            go.transform.SetParent(person.transform, false);
            var tag = go.AddComponent<RoleTag>();
            tag._person = person;

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Color color = RoleColor(person.Person);
            // Dark copy slightly behind = readable outline on any background
            tag._renderers = new[]
            {
                MakeText(go.transform, "Sombra", person.RoleLabel, font, new Color(0f, 0f, 0f, 0.9f), new Vector3(0.012f, -0.012f, 0.01f)),
                MakeText(go.transform, "Texto", person.RoleLabel, font, color, Vector3.zero)
            };
            return tag;
        }

        private static Color RoleColor(NpcPerson.PersonRole r)
        {
            switch (r)
            {
                case NpcPerson.PersonRole.Decano:
                case NpcPerson.PersonRole.Vicedecano: return new Color(1f, 0.82f, 0.25f);
                case NpcPerson.PersonRole.Secretaria:
                case NpcPerson.PersonRole.Auxiliar:
                case NpcPerson.PersonRole.Docente: return new Color(0.55f, 0.85f, 1f);
                default: return Color.white;
            }
        }

        private static Renderer MakeText(Transform parent, string name, string text, Font font, Color color, Vector3 offset)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = offset;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.font = font;
            tm.fontSize = 64;
            tm.characterSize = 0.018f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = color;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = font.material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        private void LateUpdate()
        {
            if (_person == null) return;
            if (_cam == null)
            {
                var dm = DrillManager.Instance;
                var cam = dm != null && dm.Player != null ? dm.Player.PlayerCamera : Camera.main;
                if (cam == null) return;
                _cam = cam.transform;
            }

            bool lying = _person.State == NpcPerson.NpcState.Trapped;
            transform.position = _person.transform.position + Vector3.up * (lying ? 0.75f : 2.08f);
            bool visible = (transform.position - _cam.position).sqrMagnitude < ShowDistance * ShowDistance;
            foreach (var r in _renderers) r.enabled = visible;
            if (visible) transform.rotation = Quaternion.LookRotation(transform.position - _cam.position);
        }
    }
}

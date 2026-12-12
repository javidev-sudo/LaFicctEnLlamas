using System.Collections.Generic;
using System.Linq;
using FicctModulo236.Interaction;
using UnityEditor;
using UnityEngine;

namespace FicctModulo236.Editor
{
    /// <summary>
    /// Rear metal fire escape (outside the rear facade, at the end of the corridor between the bathrooms):
    /// an emergency door on floors 1–4 replacing the corridor-end window, landings, two flights per floor
    /// (switchback with a half landing), handrails and a concrete pad on the ground. Invisible ramps under the
    /// steps make it walkable for the player and the NavMesh. Built in world space under the FireDrill root,
    /// before the NavMesh bake. The replaced windows/sills are deactivated with Undo (Ctrl+Z restores them).
    /// </summary>
    internal static class FireEscapeBuilder
    {
        private const float FloorHeight = 3.7f;

        // Layout (world space). Lane A runs against the facade, lane B outside it.
        private const float FacadeZ = -9.0f;
        private const float LaneA0 = -9.15f, LaneA1 = -10.35f, LaneB1 = -11.55f;
        private const float LandingX0 = -1.8f;   // landing in front of the door: x LandingX0..FlightX0
        private const float FlightX0 = 1.7f;
        private const float Run = 3.3f;          // horizontal run of each flight (~29°)
        private const float HalfLandingDepth = 1.2f;
        private static float FlightX1 => FlightX0 + Run;
        private static float StructX1 => FlightX1 + HalfLandingDepth;

        private static Material _metal, _grating, _rail, _concrete, _door, _wall;

        public static string Build(Transform root, Transform content)
        {
            var go = new GameObject("EscaleraEmergencia_Metal");
            go.transform.SetParent(root, false);
            var t = go.transform;

            _metal = Mat("FireEscapeMetal", new Color(0.2f, 0.21f, 0.23f), 0.75f, 0.45f);
            _grating = Mat("FireEscapeGrating", new Color(0.3f, 0.31f, 0.33f), 0.7f, 0.3f);
            _rail = Mat("FireEscapeRail", new Color(0.95f, 0.72f, 0.08f), 0.3f, 0.5f);
            _concrete = Mat("FireEscapeConcrete", new Color(0.62f, 0.62f, 0.6f), 0f, 0.15f);
            _door = Mat("FireEscapeDoor", new Color(0.32f, 0.42f, 0.36f), 0.6f, 0.4f);
            _wall = Mat("FireEscapeWall", new Color(0.86f, 0.86f, 0.84f), 0f, 0.2f);

            // Real floor heights at the corridor end, and the ground behind the building
            var floorY = new float[5];
            floorY[0] = GroundY(root);
            for (int f = 1; f <= 4; f++) floorY[f] = FloorY(root, f);

            int hidden = HideCorridorEndWindows(content, floorY);

            // Ground pad and walkway to the existing paving
            Solid(t, "Losa_Base", new Vector3(3f, floorY[0] - 0.15f, -12.35f), new Vector3(18f, 0.3f, 6.5f), _concrete);

            for (int f = 1; f <= 4; f++)
            {
                BuildDoor(t, f, floorY[f]);
                BuildLanding(t, f, floorY[f], f == 4);
                BuildFlights(t, f, floorY[f], floorY[f - 1]);
            }
            BuildColumnsAndFences(t, floorY);

            var exit = new GameObject("Salida_EscaleraMetal");
            exit.transform.SetParent(root.Find("Exits") != null ? root.Find("Exits") : root, false);
            exit.transform.position = new Vector3(4f, floorY[0], -13.6f);

            return $"Escalera de metal: pisos 1-4 → suelo ({hidden} ventanas reemplazadas por puertas). ";
        }

        /// <summary>After phase 2 created the DrillManager: register the fire-escape exit.</summary>
        public static void RegisterExit(Transform root)
        {
            var dm = root.GetComponentInChildren<DrillManager>(true);
            var exit = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "Salida_EscaleraMetal");
            if (dm == null || exit == null) return;
            var exits = root.Find("Exits");
            if (exits != null) exit.SetParent(exits, true);
            exit.position = FireDrillPhase2.OnNav(exit.position + Vector3.up * 0.3f);
            dm.ConfigureFireEscape(exit);
            EditorUtility.SetDirty(dm);
        }

        // ── Pieces ──

        private static void BuildDoor(Transform t, int f, float y)
        {
            var d = new GameObject($"PuertaEmergencia_P{f}").transform;
            d.SetParent(t, false);
            const float h = 3.6f, half = 0.6f;
            Solid(d, "Muro_Izq", new Vector3(-1.1f, y + h / 2f, FacadeZ), new Vector3(1.0f, h, 0.22f), _wall);
            Solid(d, "Muro_Der", new Vector3(1.1f, y + h / 2f, FacadeZ), new Vector3(1.0f, h, 0.22f), _wall);
            Solid(d, "Dintel", new Vector3(0f, y + 2.25f + (h - 2.25f) / 2f, FacadeZ), new Vector3(2 * half, h - 2.25f, 0.22f), _wall);
            // Metal frame
            Visual(d, "Marco_Izq", new Vector3(-half, y + 1.12f, FacadeZ), new Vector3(0.08f, 2.25f, 0.26f), _metal);
            Visual(d, "Marco_Der", new Vector3(half, y + 1.12f, FacadeZ), new Vector3(0.08f, 2.25f, 0.26f), _metal);
            Visual(d, "Marco_Sup", new Vector3(0f, y + 2.25f, FacadeZ), new Vector3(2 * half + 0.08f, 0.08f, 0.26f), _metal);
            // Leaf, open outwards against the left side of the landing
            Visual(d, "Hoja_Abierta", new Vector3(-half + 0.03f, y + 1.1f, FacadeZ - 0.12f - 0.58f), new Vector3(0.05f, 2.15f, 1.16f), _door);
            Visual(d, "BarraAntipanico", new Vector3(-half + 0.08f, y + 1.05f, FacadeZ - 0.7f), new Vector3(0.04f, 0.05f, 0.85f), _metal);
            // Sign above the door, readable from the corridor
            var sign = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sign.name = "Letrero_SalidaEmergencia";
            Object.DestroyImmediate(sign.GetComponent<Collider>());
            sign.transform.SetParent(d, false);
            sign.transform.position = new Vector3(0f, y + 2.62f, FacadeZ + 0.125f);
            sign.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            sign.transform.localScale = new Vector3(1.5f, 0.32f, 1f);
            sign.GetComponent<MeshRenderer>().sharedMaterial = FireDrillPhase2.SaveSignMat("EmergencyExitSign",
                "SALIDA DE EMERGENCIA", new Color(0.05f, 0.55f, 0.2f), Color.white);
        }

        private static void BuildLanding(Transform t, int f, float y, bool top)
        {
            var l = new GameObject($"Descanso_P{f}").transform;
            l.SetParent(t, false);
            float zIn = FacadeZ + 0.12f; // overlaps the door opening
            Solid(l, "Plataforma", new Vector3((LandingX0 + FlightX0) / 2f, y - 0.04f, (zIn + LaneB1) / 2f),
                new Vector3(FlightX0 - LandingX0, 0.08f, zIn - LaneB1), _grating);
            Visual(l, "Viga", new Vector3((LandingX0 + FlightX0) / 2f, y - 0.16f, LaneB1 + 0.05f), new Vector3(FlightX0 - LandingX0, 0.18f, 0.1f), _metal);
            // Rails: outer edge and the free side
            RailLine(l, new Vector3(LandingX0, y, LaneB1 + 0.04f), new Vector3(FlightX0, y, LaneB1 + 0.04f));
            RailLine(l, new Vector3(LandingX0 + 0.04f, y, LaneA0 - 0.25f), new Vector3(LandingX0 + 0.04f, y, LaneB1));
            if (top)
            {
                // Top floor: nothing arrives in lane A, close it
                RailLine(l, new Vector3(FlightX0, y, LaneA0), new Vector3(FlightX0, y, LaneA1));
                Fence(l, "Cierre_Superior", new Vector3(FlightX0 + 0.05f, y + 0.6f, (LaneA0 + LaneA1) / 2f), new Vector3(0.06f, 1.2f, LaneA0 - LaneA1));
            }
        }

        private static void BuildFlights(Transform t, int f, float yTop, float yBot)
        {
            var s = new GameObject($"Tramos_P{f}_a_P{f - 1}").transform;
            s.SetParent(t, false);
            float mid = (yTop + yBot) / 2f;
            float zB = (LaneA1 + LaneB1) / 2f, zA = (LaneA0 + LaneA1) / 2f;

            // Flight 1 (outer lane): from the landing down to the half landing
            Flight(s, "Tramo1", new Vector3(FlightX0, yTop, zB), new Vector3(FlightX1, mid, zB));
            // Half landing
            Solid(s, "DescansoIntermedio", new Vector3((FlightX1 + StructX1) / 2f, mid - 0.04f, (LaneA0 + LaneB1) / 2f),
                new Vector3(HalfLandingDepth, 0.08f, LaneA0 - LaneB1), _grating);
            RailLine(s, new Vector3(StructX1 - 0.04f, mid, LaneA0 - 0.05f), new Vector3(StructX1 - 0.04f, mid, LaneB1));
            RailLine(s, new Vector3(FlightX1, mid, LaneB1 + 0.04f), new Vector3(StructX1, mid, LaneB1 + 0.04f));
            // Flight 2 (lane against the wall): back to the floor below
            Flight(s, "Tramo2", new Vector3(FlightX1, mid, zA), new Vector3(FlightX0, yBot, zA));

            // Handrails: outer side of flight 1, and both sides of the gap between the lanes
            RailLine(s, new Vector3(FlightX0, yTop, LaneB1 + 0.04f), new Vector3(FlightX1, mid, LaneB1 + 0.04f));
            RailLine(s, new Vector3(FlightX0, yTop, LaneA1 - 0.05f), new Vector3(FlightX1, mid, LaneA1 - 0.05f));
            RailLine(s, new Vector3(FlightX1, mid, LaneA1 + 0.05f), new Vector3(FlightX0, yBot, LaneA1 + 0.05f));
        }

        private static void Flight(Transform parent, string name, Vector3 from, Vector3 to)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            float dx = to.x - from.x, dy = to.y - from.y;
            float len = Mathf.Sqrt(dx * dx + dy * dy);
            float rise = Mathf.Abs(dy);
            int n = Mathf.Max(2, Mathf.RoundToInt(rise / 0.18f));
            const float width = 1.14f;

            // Walkable ramp (invisible): its top surface passes through both ends
            var ramp = new GameObject("Rampa");
            ramp.transform.SetParent(g, false);
            // Angle in -90..90 so the box's up axis always points upwards
            var rot = Quaternion.Euler(0f, 0f, Mathf.Atan(dy / dx) * Mathf.Rad2Deg);
            ramp.transform.SetPositionAndRotation((from + to) / 2f - rot * Vector3.up * 0.05f, rot);
            var col = ramp.AddComponent<BoxCollider>();
            col.size = new Vector3(len + 0.1f, 0.1f, width);

            // Visible treads and stringers
            for (int i = 0; i < n; i++)
            {
                float k = (i + 0.5f) / n;
                Vector3 p = Vector3.Lerp(from, to, k);
                Visual(g, $"Peldaño_{i + 1}", new Vector3(p.x, p.y - 0.02f, p.z), new Vector3(Mathf.Abs(dx) / n + 0.03f, 0.04f, width), _grating);
            }
            foreach (float side in new[] { -1f, 1f })
            {
                var st = Visual(g, "Zanca", Vector3.zero, new Vector3(len, 0.22f, 0.05f), _metal);
                st.transform.SetPositionAndRotation((from + to) / 2f + new Vector3(0f, -0.1f, side * (width / 2f + 0.03f)), rot);
            }
        }

        private static void BuildColumnsAndFences(Transform t, float[] floorY)
        {
            float top = floorY[4] + 1.1f, ground = floorY[0];
            var c = new GameObject("Estructura").transform;
            c.SetParent(t, false);
            foreach (var p in new[] { new Vector2(LandingX0, LaneB1), new Vector2(FlightX0, LaneB1), new Vector2(FlightX1, LaneB1),
                                      new Vector2(StructX1, LaneB1), new Vector2(StructX1, LaneA0 - 0.1f), new Vector2(LandingX0, LaneA0 - 0.1f) })
                Visual(c, "Columna", new Vector3(p.x, (ground + top) / 2f, p.y), new Vector3(0.12f, top - ground, 0.12f), _metal);

            // Invisible safety fences (people can't fall or slip between lanes).
            // Around the landings they start above head height so the ground exit stays free.
            Fence(c, "Valla_Exterior_Tramos", new Vector3((FlightX0 + StructX1) / 2f, (ground + 0.9f + top) / 2f, LaneB1 - 0.03f),
                new Vector3(StructX1 - FlightX0, top - (ground + 0.9f), 0.06f));
            Fence(c, "Valla_Exterior_Descansos", new Vector3((LandingX0 + FlightX0) / 2f, (floorY[1] - 1.2f + top) / 2f, LaneB1 - 0.03f),
                new Vector3(FlightX0 - LandingX0, top - (floorY[1] - 1.2f), 0.06f));
            Fence(c, "Valla_Lateral_Descansos", new Vector3(LandingX0 - 0.03f, (floorY[1] - 1.2f + top) / 2f, (LaneA0 + LaneB1) / 2f),
                new Vector3(0.06f, top - (floorY[1] - 1.2f), LaneA0 - LaneB1));
            Fence(c, "Valla_Fondo", new Vector3(StructX1 + 0.03f, (ground + 0.9f + top) / 2f, (LaneA0 + LaneB1) / 2f),
                new Vector3(0.06f, top - (ground + 0.9f), LaneA0 - LaneB1));
            Fence(c, "Separador_Carriles", new Vector3((FlightX0 + FlightX1) / 2f, (ground + top) / 2f, LaneA1),
                new Vector3(FlightX1 - FlightX0, top - ground, 0.06f));
        }

        private static void RailLine(Transform parent, Vector3 a, Vector3 b)
        {
            Vector3 up = Vector3.up * 1.0f;
            Vector3 d = b - a;
            var rail = Visual(parent, "Pasamanos", (a + b) / 2f + up, new Vector3(d.magnitude, 0.05f, 0.05f), _rail);
            rail.transform.rotation = Quaternion.LookRotation(d.normalized) * Quaternion.Euler(0f, 90f, 0f);
            var mid = Visual(parent, "Travesaño", (a + b) / 2f + up * 0.5f, new Vector3(d.magnitude, 0.03f, 0.03f), _metal);
            mid.transform.rotation = rail.transform.rotation;
            int posts = Mathf.Max(2, Mathf.CeilToInt(d.magnitude / 1.2f) + 1);
            for (int i = 0; i < posts; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, i / (float)(posts - 1));
                Visual(parent, "Barrote", p + up * 0.5f, new Vector3(0.04f, 1.0f, 0.04f), _metal);
            }
        }

        // ── Scene changes: windows at the corridor end ──

        private static int HideCorridorEndWindows(Transform content, float[] floorY)
        {
            int n = 0;
            for (int f = 1; f <= 4; f++)
            {
                foreach (var r in content.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name != "Glass" || r.transform.parent == null || r.transform.parent.name != "Window") continue;
                    var b = r.bounds;
                    if (Mathf.Abs(b.center.x) > 0.6f || Mathf.Abs(b.center.z - FacadeZ) > 0.35f) continue;
                    if (b.center.y < floorY[f] || b.center.y > floorY[f] + FloorHeight) continue;
                    var w = r.transform.parent.gameObject;
                    if (w.activeSelf) { Undo.RecordObject(w, "Ocultar ventana"); w.SetActive(false); n++; }
                }
                var sill = content.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == $"RearSill_F{f}");
                if (sill != null && sill.gameObject.activeSelf) { Undo.RecordObject(sill.gameObject, "Ocultar antepecho"); sill.gameObject.SetActive(false); }
            }
            return n;
        }

        private static float FloorY(Transform root, int f)
        {
            var hits = Physics.RaycastAll(new Vector3(0f, f * FloorHeight + 1.5f, -8.5f), Vector3.down, 2.5f, ~0, QueryTriggerInteraction.Ignore);
            var h = hits.Where(x => !x.collider.transform.IsChildOf(root)).OrderBy(x => x.distance).FirstOrDefault();
            return h.collider != null ? h.point.y : f * FloorHeight;
        }

        private static float GroundY(Transform root)
        {
            foreach (var p in new[] { new Vector3(10f, 4f, -10f), new Vector3(-10f, 4f, -10f) })
                if (Physics.Raycast(p, Vector3.down, out var h, 8f, ~0, QueryTriggerInteraction.Ignore) && !h.collider.transform.IsChildOf(root))
                    return h.point.y;
            return -0.25f;
        }

        // ── Primitives ──

        private static GameObject Visual(Transform parent, string name, Vector3 worldPos, Vector3 size, Material mat)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = name;
            Object.DestroyImmediate(b.GetComponent<Collider>());
            b.transform.SetParent(parent, false);
            b.transform.position = worldPos;
            b.transform.localScale = size;
            b.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return b;
        }

        private static GameObject Solid(Transform parent, string name, Vector3 worldPos, Vector3 size, Material mat)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = name;
            b.transform.SetParent(parent, false);
            b.transform.position = worldPos;
            b.transform.localScale = size;
            b.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return b;
        }

        private static void Fence(Transform parent, string name, Vector3 worldPos, Vector3 size)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.position = worldPos;
            g.AddComponent<BoxCollider>().size = size;
        }

        private static Material Mat(string name, Color c, float metallic, float smooth)
        {
            var m = FireDrillPhase2.SaveMat(name, c, Color.black);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smooth);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}

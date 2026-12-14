using System.Linq;
using System.Text;
using FicctModulo236.Interaction;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

namespace FicctModulo236.Editor
{
    /// <summary>
    /// Dean's office (Decanatura) on the 3rd floor, in the LEFT half of the front lounge (looking at the front
    /// facade from the corridor: x -9.3..-2.0, z 36.2..42.8). The right half of the lounge is not touched.
    /// Build() runs before the NavMesh bake (walls, door, furniture); CreateStaff() runs after phase 3 and adds
    /// one person per staff role: dean, vice-dean and secretary in the office, a teacher in a 3rd-floor classroom
    /// and a subject assistant in a 4th-floor lab. Staff do not hear the alarm: the player must warn them (E).
    /// </summary>
    internal static class FireDrillDeanOffice
    {
        private const float FloorHeight = 3.7f;
        private const float X0 = -9.3f, X1 = -2.0f, Z0 = 36.15f, Z1 = 42.75f;
        private const float DoorZ0 = 37.2f, DoorZ1 = 38.3f;
        private const float WallH = 3.62f;

        private static float _y = 3 * FloorHeight;

        // ── Geometry (before the bake) ──

        public static string Build(Transform root, Transform content)
        {
            _y = MeasureFloor(root);
            var office = new GameObject("Oficina_Decanato_P3").transform;
            office.SetParent(root, false);

            var wall = FireDrillPhase2.SaveMat("OfficeWall", new Color(0.88f, 0.84f, 0.76f), Color.black);
            var wood = FireDrillPhase2.SaveMat("OfficeWood", new Color(0.42f, 0.26f, 0.14f), Color.black);
            var darkWood = FireDrillPhase2.SaveMat("OfficeDarkWood", new Color(0.25f, 0.15f, 0.08f), Color.black);
            var leather = FireDrillPhase2.SaveMat("OfficeLeather", new Color(0.1f, 0.09f, 0.09f), Color.black);
            var carpet = FireDrillPhase2.SaveMat("OfficeCarpet", new Color(0.32f, 0.08f, 0.1f), Color.black);
            var screen = FireDrillPhase2.SaveMat("OfficeScreen", new Color(0.05f, 0.06f, 0.08f), new Color(0.05f, 0.1f, 0.18f));
            var plant = FireDrillPhase2.SaveMat("OfficePlant", new Color(0.15f, 0.45f, 0.18f), Color.black);
            var paper = FireDrillPhase2.SaveMat("OfficePaper", new Color(0.92f, 0.9f, 0.84f), Color.black);

            // Walls: east wall with the door opening, and the short piece that closes the lobby side
            float zc(float a, float b) => (a + b) / 2f;
            Solid(office, "Muro_Este_A", new Vector3(X1, _y + WallH / 2f, zc(Z0, DoorZ0)), new Vector3(0.15f, WallH, DoorZ0 - Z0), wall);
            Solid(office, "Muro_Este_B", new Vector3(X1, _y + WallH / 2f, zc(DoorZ1, Z1)), new Vector3(0.15f, WallH, Z1 - DoorZ1), wall);
            Solid(office, "Dintel", new Vector3(X1, _y + 2.2f + (WallH - 2.2f) / 2f, zc(DoorZ0, DoorZ1)), new Vector3(0.15f, WallH - 2.2f, DoorZ1 - DoorZ0), wall);
            Solid(office, "Muro_Sur_Cierre", new Vector3(-2.85f, _y + WallH / 2f, Z0), new Vector3(1.8f, WallH, 0.15f), wall);

            // Door (E to open/close, open at start like the other doors), not baked into the NavMesh
            var pivot = new GameObject("PuertaDecanato_Pivot");
            pivot.transform.SetParent(office, false);
            pivot.transform.position = new Vector3(X1, _y, DoorZ0 + 0.03f);
            var leaf = Solid(pivot.transform, "Hoja", Vector3.zero, new Vector3(0.05f, 2.15f, DoorZ1 - DoorZ0 - 0.06f), darkWood);
            leaf.transform.localPosition = new Vector3(0f, 1.08f, (DoorZ1 - DoorZ0 - 0.06f) / 2f);
            Visual(pivot.transform, "Manija", new Vector3(X1 + 0.06f, _y + 1.0f, DoorZ1 - 0.15f), new Vector3(0.04f, 0.04f, 0.12f), paper);
            pivot.AddComponent<DoorController>().Configure(-88f);
            pivot.AddComponent<NavMeshModifier>().ignoreFromBuild = true;

            // Sign over the door, facing the lounge
            var sign = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sign.name = "Letrero_Decanatura";
            Object.DestroyImmediate(sign.GetComponent<Collider>());
            sign.transform.SetParent(office, false);
            sign.transform.position = new Vector3(X1 + 0.09f, _y + 2.6f, zc(DoorZ0, DoorZ1));
            sign.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            sign.transform.localScale = new Vector3(1.5f, 0.34f, 1f);
            sign.GetComponent<MeshRenderer>().sharedMaterial =
                FireDrillPhase2.SaveSignMat("DeanSign", "DECANATURA - FICCT", new Color(0.1f, 0.16f, 0.4f), new Color(1f, 0.85f, 0.35f));

            // Carpet
            Visual(office, "Alfombra", new Vector3(-6.0f, _y + 0.01f, 40.2f), new Vector3(5.6f, 0.02f, 4.6f), carpet);

            // Dean: desk near the window, facing the room
            Desk(office, "Escritorio_Decano", new Vector3(-6.6f, 0f, 41.2f), new Vector3(2.0f, 0.78f, 0.95f), wood, screen, paper);
            Chair(office, "Sillon_Decano", new Vector3(-6.6f, 0f, 42.15f), leather, true);
            Chair(office, "Silla_Visita_1", new Vector3(-7.1f, 0f, 40.25f), leather, false);
            Chair(office, "Silla_Visita_2", new Vector3(-6.1f, 0f, 40.25f), leather, false);
            // Vice-dean: desk on the south side
            Desk(office, "Escritorio_Vicedecano", new Vector3(-6.8f, 0f, 37.6f), new Vector3(1.7f, 0.78f, 0.85f), wood, screen, paper);
            Chair(office, "Sillon_Vicedecano", new Vector3(-6.8f, 0f, 36.75f), leather, true);
            // Secretary: reception next to the door
            Desk(office, "Recepcion_Secretaria", new Vector3(-3.4f, 0f, 39.9f), new Vector3(0.75f, 0.95f, 1.7f), darkWood, screen, paper);
            Chair(office, "Silla_Secretaria", new Vector3(-4.25f, 0f, 39.9f), leather, false);
            // Archive shelves on the west wall, sofa and plants
            Solid(office, "Estante_1", new Vector3(-9.05f, _y + 1.0f, 38.3f), new Vector3(0.42f, 2.0f, 1.8f), darkWood);
            Solid(office, "Estante_2", new Vector3(-9.05f, _y + 1.0f, 40.6f), new Vector3(0.42f, 2.0f, 1.8f), darkWood);
            for (int i = 0; i < 6; i++)
                Visual(office, "Archivadores", new Vector3(-8.82f, _y + 0.45f + i % 3 * 0.55f, i < 3 ? 38.3f : 40.6f), new Vector3(0.05f, 0.35f, 1.6f), i % 2 == 0 ? paper : carpet);
            Solid(office, "Sofa", new Vector3(-4.0f, _y + 0.22f, 42.3f), new Vector3(1.9f, 0.44f, 0.75f), leather);
            Visual(office, "Sofa_Respaldo", new Vector3(-4.0f, _y + 0.65f, 42.62f), new Vector3(1.9f, 0.5f, 0.15f), leather);
            Plant(office, new Vector3(-2.55f, 0f, 42.35f), plant, darkWood);
            Plant(office, new Vector3(-8.85f, 0f, 42.35f), plant, darkWood);
            Plant(office, new Vector3(-2.55f, 0f, 36.65f), plant, darkWood);

            int hidden = HideLeftBench(content);
            return $"Oficina del decanato (3er piso, lado izquierdo; banca oculta: {hidden}). ";
        }

        // ── Staff (after phase 3) ──

        public static string CreateStaff(Transform root, Transform content)
        {
            var armature = AssetDatabase.LoadAssetAtPath<GameObject>(FireDrillInstaller.ArmaturePrefabPath);
            var peopleRoot = root.Find("People");
            if (armature == null || peopleRoot == null) return "ERROR: no pude crear al personal. ";
            var waypoints = root.GetComponentsInChildren<FloorWaypoints>(true);
            FloorWaypoints Wp(int f) => waypoints.FirstOrDefault(w => w.Floor == f);
            var warnMat = FireDrillPhase2.SaveSignMat("WarnSign", "AVISAR", new Color(0.95f, 0.5f, 0.05f), Color.black);
            var sb = new StringBuilder();

            Staff(peopleRoot, armature, Wp(3), warnMat, "Ricardo", NpcPerson.PersonRole.Decano, 3, new Vector3(-5.25f, _y, 41.55f), 200f,
                new Color(0.12f, 0.12f, 0.16f), "decanato 3er piso", sb);
            Staff(peopleRoot, armature, Wp(3), warnMat, "Ernesto", NpcPerson.PersonRole.Vicedecano, 3, new Vector3(-5.55f, _y, 37.0f), 300f,
                new Color(0.25f, 0.2f, 0.16f), "decanato 3er piso", sb);
            Staff(peopleRoot, armature, Wp(3), warnMat, "Rosa", NpcPerson.PersonRole.Secretaria, 3, new Vector3(-4.55f, _y, 38.7f), 60f,
                new Color(0.6f, 0.2f, 0.35f), "decanato 3er piso", sb);

            // Teacher: in a 3rd-floor classroom not used by other missions
            var rooms3 = FireDrillPhase3.Rooms(content, 3, "Room_");
            if (rooms3.Count > 2)
            {
                var r = rooms3[2];
                var spot = FireDrillPhase3.SpotInRoom(root, 3, r.bounds, r.bounds.center, 1.5f, 3.5f);
                Staff(peopleRoot, armature, Wp(3), warnMat, "Patricia", NpcPerson.PersonRole.Docente, 3, spot, 0f,
                    new Color(0.2f, 0.4f, 0.4f), $"aula {FireDrillPhase3.Short(r.name)}, 3er piso", sb);
            }
            // Subject assistant: in a 4th-floor lab other than the trapped student's one
            var labs4 = FireDrillPhase3.Rooms(content, 4, "Room_LAB");
            if (labs4.Count > 0)
            {
                var lab = labs4.Count > 2 ? labs4[2] : labs4[0];
                var spot = FireDrillPhase3.SpotInRoom(root, 4, lab.bounds, lab.bounds.center, 0.5f, 3f);
                Staff(peopleRoot, armature, Wp(4), warnMat, "Kevin", NpcPerson.PersonRole.Auxiliar, 4, spot, 90f,
                    new Color(0.3f, 0.3f, 0.55f), $"laboratorio {FireDrillPhase3.Short(lab.name)}", sb);
            }
            return sb.ToString();
        }

        private static void Staff(Transform parent, GameObject armature, FloorWaypoints wp, Material warnMat, string name,
            NpcPerson.PersonRole role, int floor, Vector3 pos, float yaw, Color clothes, string zone, StringBuilder sb)
        {
            pos = FireDrillPhase2.OnNav(pos + Vector3.up * 0.3f);
            var p = FireDrillInstaller.CreatePerson(parent, armature, $"Personal_{NpcPerson.RoleName(role)}_{name}", pos, yaw);
            p.Configure(name, floor, wp, 1.2f, new Vector2(3f, 8f), clothes, NpcPerson.NpcState.Wander);
            p.ConfigureEvacuation(2.4f, 0.5f, false);
            p.ConfigureRole(role);
            p.ConfigureRescue(NpcPerson.RescueRole.Staff, zone, p.transform.Find("Body"), FireDrillPhase3.CreateMarker(p.transform, warnMat));
            sb.Append($"{NpcPerson.RoleName(role)}: {name} ({zone}). ");
        }

        // ── Helpers ──

        private static void Desk(Transform parent, string name, Vector3 at, Vector3 size, Material top, Material screen, Material paper)
        {
            Solid(parent, name, new Vector3(at.x, _y + size.y / 2f, at.z), size, top);
            Visual(parent, name + "_Monitor", new Vector3(at.x, _y + size.y + 0.22f, at.z), new Vector3(0.08f, 0.36f, 0.55f), screen);
            Visual(parent, name + "_Papeles", new Vector3(at.x + 0.25f, _y + size.y + 0.01f, at.z - size.z * 0.25f), new Vector3(0.3f, 0.02f, 0.22f), paper);
        }

        private static void Chair(Transform parent, string name, Vector3 at, Material mat, bool armchair)
        {
            float h = armchair ? 1.1f : 0.9f;
            Visual(parent, name, new Vector3(at.x, _y + 0.45f, at.z), new Vector3(0.55f, 0.1f, 0.55f), mat);
            Visual(parent, name + "_Respaldo", new Vector3(at.x, _y + 0.45f + h / 2f, at.z), new Vector3(0.5f, h - 0.3f, 0.08f), mat);
        }

        private static void Plant(Transform parent, Vector3 at, Material leaves, Material pot)
        {
            Solid(parent, "Maceta", new Vector3(at.x, _y + 0.22f, at.z), new Vector3(0.4f, 0.44f, 0.4f), pot);
            Visual(parent, "Planta", new Vector3(at.x, _y + 0.85f, at.z), new Vector3(0.6f, 0.9f, 0.6f), leaves);
        }

        private static int HideLeftBench(Transform content)
        {
            int n = 0;
            foreach (var t in content.GetComponentsInChildren<Transform>(true).Where(t => t.name == "StudentBench"))
            {
                var rs = t.GetComponentsInChildren<Renderer>(true);
                if (rs.Length == 0) continue;
                var c = rs[0].bounds.center;
                if (c.x > X0 && c.x < X1 && c.z > Z0 && c.z < Z1 && Mathf.Abs(c.y - _y) < 1.5f && t.gameObject.activeSelf)
                {
                    Undo.RecordObject(t.gameObject, "Ocultar banca");
                    t.gameObject.SetActive(false);
                    n++;
                }
            }
            return n;
        }

        private static float MeasureFloor(Transform root)
        {
            var hits = Physics.RaycastAll(new Vector3(-6f, 3 * FloorHeight + 1.5f, 39.5f), Vector3.down, 2.5f, ~0, QueryTriggerInteraction.Ignore);
            var h = hits.Where(x => !x.collider.transform.IsChildOf(root)).OrderBy(x => x.distance).FirstOrDefault();
            return h.collider != null ? h.point.y : 3 * FloorHeight;
        }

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
    }
}

using System.Collections.Generic;
using System.Linq;
using System.Text;
using FicctModulo236.Interaction;
using UnityEngine;

namespace FicctModulo236.Editor
{
    /// <summary>
    /// Phase 3 of the fire drill install: 3 injured/trapped people (4th-floor auditorium, 3rd-floor classroom
    /// on fire, 4th-floor lab), 1 disoriented person (3rd floor), the "close the auditorium doors" mission
    /// and the "check that a classroom is empty" mission. Uses people created in phase 1.
    /// </summary>
    internal static class FireDrillPhase3
    {
        private const float FloorHeight = 3.7f;

        public static string Install(Transform root, Transform content)
        {
            var sb = new StringBuilder();
            var people = root.GetComponentsInChildren<NpcPerson>(true).ToList();
            var used = new HashSet<NpcPerson>();
            var helpMat = FireDrillPhase2.SaveSignMat("HelpSign", "AYUDA", new Color(0.8f, 0.05f, 0.05f), Color.white);
            var lostMat = FireDrillPhase2.SaveSignMat("LostSign", "AYUDA", new Color(0.95f, 0.75f, 0.05f), Color.black);

            // ── Trapped people ──
            var audSpot = root.Find("RescateSpot_Auditorio");
            if (audSpot != null) MakeTrapped(people, used, 4, audSpot.position, "auditorio 4to piso", helpMat, sb);

            var rooms3 = Rooms(content, 3, "Room_");
            // The classroom on fire (phase 2) goes first
            var fire3 = root.GetComponentsInChildren<DrillFirePoint>(true).FirstOrDefault(f => f.Zone == "Aula 3er piso");
            if (fire3 != null)
                rooms3 = rooms3.OrderByDescending(r => r.bounds.Contains(new Vector3(fire3.transform.position.x, r.bounds.center.y, fire3.transform.position.z))).ToList();
            if (rooms3.Count > 0)
            {
                var fireRoom = rooms3[0].bounds;
                var spot = SpotInRoom(root, 3, fireRoom, fireRoom.center, 2.2f, 4.5f);
                MakeTrapped(people, used, 3, spot, $"aula {Short(rooms3[0].name)}, 3er piso", helpMat, sb);
            }

            var labs4 = Rooms(content, 4, "Room_LAB");
            if (labs4.Count > 0)
            {
                var lab = labs4[Mathf.Min(1, labs4.Count - 1)];
                var spot = SpotInRoom(root, 4, lab.bounds, lab.bounds.center, 0f, 3f);
                MakeTrapped(people, used, 4, spot, $"laboratorio {Short(lab.name)}", helpMat, sb);
            }

            // ── Disoriented person on the 3rd floor ──
            var corridor3 = new Vector3(0.1f, 3 * FloorHeight, 15f);
            var lost = people.Where(p => p.Floor == 3 && !used.Contains(p))
                .OrderBy(p => Vector3.Distance(p.transform.position, corridor3)).FirstOrDefault();
            if (lost != null)
            {
                used.Add(lost);
                lost.ConfigureRescue(NpcPerson.RescueRole.Disoriented, "3er piso", lost.transform.Find("Body"),
                    CreateMarker(lost.transform, lostMat));
                sb.Append($"Desorientado: {lost.DisplayName}. ");
            }

            // ── Mission: close the auditorium doors ──
            var doors = content.GetComponentsInChildren<DoorController>(true)
                .Where(d => d.name.StartsWith("AuditoriumDoorPivot")).ToList();
            if (doors.Count > 0)
            {
                var go = new GameObject("Mision_PuertasAuditorio");
                go.transform.SetParent(root, false);
                go.AddComponent<DoorsClosedMission>().Configure("puertas_auditorio",
                    "Cerrar las puertas del auditorio (contener el humo)", doors);
            }
            sb.Append($"Puertas auditorio: {doors.Count}. ");

            // ── Mission: check that a 3rd-floor classroom is empty ──
            if (rooms3.Count > 1)
            {
                var room = rooms3[1];
                var b = room.bounds;
                var go = new GameObject("Mision_AulaVacia");
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3(b.center.x, 3 * FloorHeight + 1.6f, b.center.z);
                go.AddComponent<RoomClearCheck>().Configure("aula_vacia", Short(room.name),
                    new Vector3(b.size.x - 0.4f, 3.2f, b.size.z - 0.4f));
                sb.Append($"Aula a revisar: {Short(room.name)}.");
            }
            return sb.ToString();
        }

        private static void MakeTrapped(List<NpcPerson> people, HashSet<NpcPerson> used, int floor, Vector3 spot,
            string zone, Material marker, StringBuilder sb)
        {
            var p = people.Where(x => x.Floor == floor && !used.Contains(x))
                .OrderBy(x => Vector3.Distance(x.transform.position, spot)).FirstOrDefault();
            if (p == null) return;
            used.Add(p);
            p.transform.position = FireDrillPhase2.OnNav(spot);
            p.ConfigureRescue(NpcPerson.RescueRole.Trapped, zone, p.transform.Find("Body"), CreateMarker(p.transform, marker));
            sb.Append($"Atrapado/a: {p.DisplayName} ({zone}). ");
        }

        internal static GameObject CreateMarker(Transform person, Material mat)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "Marcador_AYUDA";
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.transform.SetParent(person, false);
            q.transform.localPosition = new Vector3(0f, 2.15f, 0f);
            q.transform.localScale = new Vector3(0.7f, 0.18f, 1f);
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            q.SetActive(false);
            return q;
        }

        /// <summary>Walkable point inside a room, preferring a given distance band from a reference point.</summary>
        internal static Vector3 SpotInRoom(Transform root, int floor, Bounds room, Vector3 reference, float minD, float maxD)
        {
            var wp = root.GetComponentsInChildren<FloorWaypoints>(true).FirstOrDefault(w => w.Floor == floor);
            var inside = wp != null
                ? wp.Points.Where(p => p.x > room.min.x + 0.4f && p.x < room.max.x - 0.4f &&
                                       p.z > room.min.z + 0.4f && p.z < room.max.z - 0.4f).ToList()
                : new List<Vector3>();
            Vector2 refXZ = new Vector2(reference.x, reference.z);
            float D(Vector3 p) => Vector2.Distance(new Vector2(p.x, p.z), refXZ);
            var band = inside.Where(p => D(p) >= minD && D(p) <= maxD).OrderBy(D).ToList();
            if (band.Count > 0) return band[band.Count / 2];
            if (inside.Count > 0) return inside.OrderBy(p => Mathf.Abs(D(p) - (minD + maxD) * 0.5f)).First();
            return FireDrillPhase2.OnNav(new Vector3(room.center.x, floor * FloorHeight + 0.3f, room.center.z - 2.5f));
        }

        internal struct RoomInfo { public string name; public Bounds bounds; }

        /// <summary>Rooms of a floor, the ones closest to the front (auditorium side) first.</summary>
        internal static List<RoomInfo> Rooms(Transform content, int floor, string prefix)
        {
            var floorRoot = content.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Floor_" + floor);
            var list = new List<RoomInfo>();
            if (floorRoot == null) return list;
            foreach (Transform room in floorRoot)
            {
                if (!room.name.StartsWith(prefix)) continue;
                var rs = room.GetComponentsInChildren<Renderer>(true);
                if (rs.Length == 0) continue;
                var b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                list.Add(new RoomInfo { name = room.name, bounds = b });
            }
            return list.OrderByDescending(r => r.bounds.center.z).ThenBy(r => r.bounds.center.x).ToList();
        }

        internal static string Short(string roomName) => roomName.Replace("Room_", "");
    }
}

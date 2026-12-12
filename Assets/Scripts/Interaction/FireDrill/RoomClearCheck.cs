using System.Linq;
using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Extra mission: during the emergency the player enters a room to check that nobody is left inside.
    /// Completed when the player is in the room and no person (other than those already safe) remains in it.
    /// </summary>
    public sealed class RoomClearCheck : MonoBehaviour
    {
        [SerializeField] private string missionId = "aula_vacia";
        [SerializeField] private string roomName = "aula";
        [SerializeField] private Vector3 size = new Vector3(6f, 3f, 6f);

        private bool _done;
        private bool _playerWasInside;

        public string MissionId => missionId;
        public string MissionTitle => $"Revisar que el aula {roomName} quede vacía";

        public void Configure(string id, string room, Vector3 worldSize)
        {
            missionId = id;
            roomName = room;
            size = worldSize;
        }

        public bool Contains(Vector3 p)
        {
            Vector3 d = p - transform.position;
            return Mathf.Abs(d.x) <= size.x * 0.5f && Mathf.Abs(d.y) <= size.y * 0.5f && Mathf.Abs(d.z) <= size.z * 0.5f;
        }

        private void Update()
        {
            if (_done) return;
            var dm = DrillManager.Instance;
            if (dm == null || dm.Player == null) return;
            if (dm.Phase != DrillManager.DrillPhase.Fire && dm.Phase != DrillManager.DrillPhase.Alarm) return;

            bool inside = Contains(dm.Player.transform.position);
            if (!inside) { _playerWasInside = false; return; }

            int left = dm.People.Count(p => p != null && p.State != NpcPerson.NpcState.Safe && Contains(p.transform.position));
            if (left == 0)
            {
                _done = true;
                dm.SetMission(missionId, DrillManager.MissionState.Done);
                DrillManager.Notify($"Aula {roomName} revisada: está vacía.");
            }
            else if (!_playerWasInside)
            {
                DrillManager.Notify($"Todavía hay {left} persona(s) en el aula {roomName}.", true);
            }
            _playerWasInside = true;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.5f);
            Gizmos.DrawWireCube(transform.position, size);
        }
    }
}

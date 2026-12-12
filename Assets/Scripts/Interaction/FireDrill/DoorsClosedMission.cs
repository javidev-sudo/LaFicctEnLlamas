using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Extra mission: close a set of doors during the emergency (the auditorium doors) to contain the smoke.
    /// <see cref="AllClosed"/> is also read by the smoke in phase 4.
    /// </summary>
    public sealed class DoorsClosedMission : MonoBehaviour
    {
        [SerializeField] private string missionId = "puertas_auditorio";
        [SerializeField] private string missionTitle = "Cerrar las puertas del auditorio (contener el humo)";
        [SerializeField] private List<DoorController> doors = new List<DoorController>();

        private bool _done;

        public string MissionId => missionId;
        public string MissionTitle => missionTitle;
        public bool AllClosed => doors.Count > 0 && doors.All(d => d != null && !d.IsOpen);

        public void Configure(string id, string title, List<DoorController> doorList)
        {
            missionId = id;
            missionTitle = title;
            doors = doorList;
        }

        private void Update()
        {
            if (_done) return;
            var dm = DrillManager.Instance;
            if (dm == null) return;
            if (dm.Phase != DrillManager.DrillPhase.Fire && dm.Phase != DrillManager.DrillPhase.Alarm) return;
            if (!AllClosed) return;

            _done = true;
            dm.SetMission(missionId, DrillManager.MissionState.Done);
            DrillManager.Notify("Puertas del auditorio cerradas: el humo avanzará más lento.");
        }
    }
}

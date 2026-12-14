using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Brain of the fire drill:
    /// Normal class time → the player enters the 4th-floor restroom → fire breaks out in the auditorium
    /// (and spreads to other spots of floors 4 and 3) → the player presses a red alarm button
    /// (or the alarm sounds by itself after <see cref="autoAlarmDelay"/> s and the mission fails)
    /// → people evacuate to the assembly point → results when the player reaches it.
    /// </summary>
    public sealed class DrillManager : MonoBehaviour
    {
        public enum DrillPhase { Normal, Fire, Alarm, Finishing, Ended }
        public enum MissionState { Pending, Done, Failed }

        [Serializable]
        public sealed class Mission
        {
            public string id;
            public string title;
            public MissionState state;
        }

        public const string MissionAlarm = "alarma";

        public static DrillManager Instance { get; private set; }
        public static event Action FireStarted;
        public static event Action AlarmRaised;
        public static event Action DrillEnded;
        /// <summary>A route was blocked (stair collapse): evacuees must re-plan.</summary>
        public static event Action RouteBlocked;

        public bool IsRouteBlocked { get; private set; }

        public void NotifyRouteBlocked()
        {
            if (IsRouteBlocked) return;
            IsRouteBlocked = true;
            RouteBlocked?.Invoke();
        }

        [Header("Scene references (set by the installer)")]
        [SerializeField] private Transform playerSpawn;
        [SerializeField] private Transform mainExit;
        [SerializeField] private Transform emergencyExit;
        [SerializeField] private Transform fireEscapeExit;
        [SerializeField] private AssemblyPoint assemblyPoint;
        [SerializeField] private AlarmSiren siren;
        [SerializeField] private List<DrillFirePoint> firePoints = new List<DrillFirePoint>();

        [Header("Timing")]
        [SerializeField] private float autoAlarmDelay = 90f;
        [SerializeField] private float waitForPeopleMax = 30f;
        [SerializeField, Range(0f, 1f)] private float successRatio = 0.8f;

        private readonly List<Mission> _missions = new List<Mission>();
        private readonly List<NpcPerson> _people = new List<NpcPerson>();
        private FirstPersonController _player;
        private PlayerHealth _health;
        private DrillPhase _phase = DrillPhase.Normal;
        private float _startTime, _fireTime = -1f, _alarmTime = -1f, _endTime = -1f, _finishingSince;
        private bool _alarmByPlayer;
        private bool _playerDied;

        public DrillPhase Phase => _phase;
        public Transform MainExit => mainExit;
        public Transform EmergencyExit => emergencyExit;
        /// <summary>Foot of the rear metal fire escape (floors 1–4).</summary>
        public Transform FireEscapeExit => fireEscapeExit;

        public void ConfigureFireEscape(Transform exit) => fireEscapeExit = exit;
        public AssemblyPoint Assembly => assemblyPoint;
        public IReadOnlyList<Mission> Missions => _missions;
        public IReadOnlyList<NpcPerson> People => _people;
        public int TotalPeople => _people.Count;
        public int SafeCount => _people.Count(p => p != null && p.State == NpcPerson.NpcState.Safe);
        public bool AlarmByPlayer => _alarmByPlayer;
        public bool PlayerDied => _playerDied;
        public FirstPersonController Player => _player;
        public PlayerHealth Health => _health;
        /// <summary>Smoothed horizontal velocity of the player (used by people to step aside).</summary>
        public Vector3 PlayerVelocity => _playerVelocity;
        private Vector3 _playerVelocity, _lastPlayerPos;
        /// <summary>Seconds since the fire started (0 before it).</summary>
        public float EmergencyTime => _fireTime < 0f ? 0f : ((_endTime >= 0f ? _endTime : Time.time) - _fireTime);
        public float ElapsedTime => (_endTime >= 0f ? _endTime : Time.time) - _startTime;
        public float AlarmResponseTime => _alarmTime < 0f || _fireTime < 0f ? -1f : _alarmTime - _fireTime;
        public float AutoAlarmRemaining => _phase == DrillPhase.Fire ? Mathf.Max(0f, autoAlarmDelay - (Time.time - _fireTime)) : 0f;
        // ── Points and rescue goals ──
        public const string MissionStaff = "personal";
        public const string MissionStudents = "estudiantes";
        /// <summary>Students the player must rescue (injured / disoriented) for a success.</summary>
        public const int StudentsToRescue = 2;

        public int Score => _people.Where(p => p != null && p.State == NpcPerson.NpcState.Safe).Sum(p => p.Points);
        public int MaxScore => _people.Where(p => p != null).Sum(p => p.Points);
        public int StaffTotal => _people.Count(p => p != null && !p.IsStudent);
        public int StaffSafe => _people.Count(p => p != null && !p.IsStudent && p.State == NpcPerson.NpcState.Safe);
        public int StudentsRescued => _people.Count(p => p != null && p.IsStudent && p.RescuedByPlayer);

        /// <summary>Success: the player got out alive, every staff member (dean, vice-dean, secretary,
        /// assistant, teacher) is safe, and the player rescued at least 2 students.</summary>
        public bool IsSuccess => !_playerDied && TotalPeople > 0 && StaffSafe >= StaffTotal && StudentsRescued >= StudentsToRescue;

        public void Configure(Transform spawn, Transform main, Transform emergency, AssemblyPoint assembly,
            AlarmSiren alarmSiren, List<DrillFirePoint> fires)
        {
            playerSpawn = spawn;
            mainExit = main;
            emergencyExit = emergency;
            assemblyPoint = assembly;
            siren = alarmSiren;
            firePoints = fires;
        }

        private void Awake()
        {
            Instance = this;
            AddMission(MissionAlarm, "Activar la alarma (pulsador rojo)");
        }

        private void OnEnable() => BathroomFireTrigger.PlayerEntered += OnBathroomEntered;
        private void OnDisable() => BathroomFireTrigger.PlayerEntered -= OnBathroomEntered;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            _startTime = Time.time;
            _people.AddRange(FindObjectsByType<NpcPerson>(FindObjectsInactive.Exclude).OrderBy(p => p.name));
            RegisterExtraMissions();
            CollectEmergencyDoors();
            _player = FindAnyObjectByType<FirstPersonController>();
            if (_player != null)
            {
                if (!_player.TryGetComponent(out _health)) _health = _player.gameObject.AddComponent<PlayerHealth>();
                if (_player.GetComponent<FireExtinguisherTool>() == null) _player.gameObject.AddComponent<FireExtinguisherTool>();
            }
            if (_player != null && playerSpawn != null)
            {
                _player.TeleportTo(playerSpawn.position);
                _player.transform.rotation = Quaternion.Euler(0f, playerSpawn.eulerAngles.y, 0f);
                if (_player.ViewController != null)
                {
                    _player.ViewController.Yaw = playerSpawn.eulerAngles.y;
                    _player.ViewController.Pitch = 0f;
                }
            }
        }

        private void Update()
        {
            TrackPlayerVelocity();
            if (_phase != DrillPhase.Ended) UpdateGoalMissions();
            switch (_phase)
            {
                case DrillPhase.Fire:
                    if (Time.time - _fireTime >= autoAlarmDelay) RaiseAlarm(false);
                    CheckPlayerAtAssembly();
                    break;
                case DrillPhase.Alarm:
                    CheckPlayerAtAssembly();
                    break;
                case DrillPhase.Finishing:
                    bool stillComing = _people.Any(p => p != null &&
                        (p.State == NpcPerson.NpcState.Evacuate || p.State == NpcPerson.NpcState.Following));
                    if (!stillComing || Time.time - _finishingSince >= waitForPeopleMax) EndDrill();
                    break;
            }
        }

        private void TrackPlayerVelocity()
        {
            if (_player == null || Time.deltaTime <= 0f) return;
            Vector3 pos = _player.transform.position;
            Vector3 v = (pos - _lastPlayerPos) / Time.deltaTime;
            v.y = 0f;
            if (v.sqrMagnitude > 100f) v = Vector3.zero; // teleports
            _playerVelocity = Vector3.Lerp(_playerVelocity, v, 10f * Time.deltaTime);
            _lastPlayerPos = pos;
        }

        // ── Flow ──

        private void OnBathroomEntered(BathroomFireTrigger trigger) => StartFire();

        [ContextMenu("Iniciar incendio (prueba)")]
        public void StartFire()
        {
            if (_phase != DrillPhase.Normal) return;
            _phase = DrillPhase.Fire;
            _fireTime = Time.time;
            // FireSpreadManager ignites the seeds and spreads the fire; fallback if it is missing
            if (FireSpreadManager.Instance == null)
                foreach (var fp in firePoints)
                    if (fp != null) StartCoroutine(IgniteLater(fp));
            FireStarted?.Invoke();
        }

        private static IEnumerator IgniteLater(DrillFirePoint fp)
        {
            if (fp.Delay > 0f) yield return new WaitForSeconds(fp.Delay);
            fp.Ignite();
        }

        /// <summary>Sounds the alarm. byPlayer = pressed on a red push button.</summary>
        public bool RaiseAlarm(bool byPlayer)
        {
            if (_phase != DrillPhase.Fire) return false;
            _phase = DrillPhase.Alarm;
            _alarmTime = Time.time;
            _alarmByPlayer = byPlayer;
            SetMission(MissionAlarm, byPlayer ? MissionState.Done : MissionState.Failed);
            if (siren != null) siren.Play();
            AlarmRaised?.Invoke();
            return true;
        }

        private void CheckPlayerAtAssembly()
        {
            if (_player == null || assemblyPoint == null) return;
            if (!assemblyPoint.Contains(_player.transform.position)) return;
            _phase = DrillPhase.Finishing;
            _finishingSince = Time.time;
            _endTime = Time.time; // evacuation time = when the player reached the assembly point
        }

        /// <summary>Ends the drill with the player dead (smoke/fire, phase 4).</summary>
        public void PlayerDiedInFire()
        {
            if (_phase == DrillPhase.Ended) return;
            _playerDied = true;
            _endTime = Time.time;
            EndDrill();
        }

        private void EndDrill()
        {
            if (_phase == DrillPhase.Ended) return;
            if (_endTime < 0f) _endTime = Time.time;
            UpdateGoalMissions();
            _phase = DrillPhase.Ended;
            foreach (var m in _missions)
                if (m.state == MissionState.Pending) m.state = MissionState.Failed;
            if (siren != null) siren.Stop();
            DrillEnded?.Invoke();
        }

        // ── Emergency exits (followers leave the player there) ──

        private readonly List<(Vector3 pos, Transform exit)> _emergencyDoors = new List<(Vector3, Transform)>();

        /// <summary>Metal fire-escape doors (floors 1-4) lead to the escape exit; the rear ground-floor door and
        /// the foot of the metal stair are exits themselves.</summary>
        private void CollectEmergencyDoors()
        {
            _emergencyDoors.Clear();
            foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
            {
                if (!t.name.StartsWith("PuertaEmergencia_P")) continue;
                var rs = t.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) continue;
                var b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                _emergencyDoors.Add((new Vector3(b.center.x, b.min.y, b.center.z), fireEscapeExit != null ? fireEscapeExit : emergencyExit));
            }
            if (emergencyExit != null) _emergencyDoors.Add((emergencyExit.position, emergencyExit));
            if (fireEscapeExit != null) _emergencyDoors.Add((fireEscapeExit.position, fireEscapeExit));
        }

        /// <summary>True when a point is next to an emergency exit; returns where people should go from there.</summary>
        public bool NearEmergencyExit(Vector3 p, float radius, out Transform exit)
        {
            exit = null;
            foreach (var d in _emergencyDoors)
            {
                if (Mathf.Abs(p.y - d.pos.y) > 1.6f) continue; // same floor only
                Vector2 a = new Vector2(p.x, p.z), c = new Vector2(d.pos.x, d.pos.z);
                if (Vector2.Distance(a, c) <= radius) { exit = d.exit; return exit != null; }
            }
            return false;
        }

        // ── Missions ──

        public void AddMission(string id, string title)
        {
            if (_missions.Any(m => m.id == id)) return;
            _missions.Add(new Mission { id = id, title = title, state = MissionState.Pending });
        }

        public void SetMission(string id, MissionState state)
        {
            var m = _missions.FirstOrDefault(x => x.id == id);
            if (m != null && m.state == MissionState.Pending) m.state = state;
        }

        /// <summary>Missions in a fixed order: alarm, rescues, disoriented person, doors, empty room.</summary>
        private void RegisterExtraMissions()
        {
            if (StaffTotal > 0) AddMission(MissionStaff, StaffMissionTitle());
            AddMission(MissionStudents, StudentsMissionTitle());
            foreach (var d in FindObjectsByType<DoorsClosedMission>(FindObjectsInactive.Exclude))
                AddMission(d.MissionId, d.MissionTitle);
            foreach (var r in FindObjectsByType<RoomClearCheck>(FindObjectsInactive.Exclude))
                AddMission(r.MissionId, r.MissionTitle);
        }

        private string StaffMissionTitle() =>
            $"Avisar y evacuar al personal: decano, vicedecano, secretaria, docente y auxiliar ({StaffSafe}/{StaffTotal})";
        private string StudentsMissionTitle() =>
            $"Rescatar al menos {StudentsToRescue} estudiantes heridos o desorientados ({Mathf.Min(StudentsRescued, StudentsToRescue)}/{StudentsToRescue})";

        /// <summary>Keeps the combined missions' progress and state up to date.</summary>
        private void UpdateGoalMissions()
        {
            foreach (var m in _missions)
            {
                if (m.id == MissionStaff)
                {
                    if (m.state == MissionState.Pending) m.title = StaffMissionTitle();
                    if (StaffTotal > 0 && StaffSafe >= StaffTotal) SetMission(MissionStaff, MissionState.Done);
                }
                else if (m.id == MissionStudents)
                {
                    if (m.state == MissionState.Pending) m.title = StudentsMissionTitle();
                    if (StudentsRescued >= StudentsToRescue) SetMission(MissionStudents, MissionState.Done);
                }
            }
        }

        public int RescueTotal => _people.Count(p => p != null && p.Role == NpcPerson.RescueRole.Trapped);
        public int RescuedCount => _people.Count(p => p != null && p.Role == NpcPerson.RescueRole.Trapped
                                                       && p.State == NpcPerson.NpcState.Safe);

        public int MissionsDone => _missions.Count(m => m.state == MissionState.Done);

        // ── Helpers ──

        public static void Notify(string message, bool warning = false)
        {
            var inv = Instance != null && Instance._player != null ? Instance._player.Inventory : null;
            if (inv != null) inv.Notify(message, warning);
        }
    }
}

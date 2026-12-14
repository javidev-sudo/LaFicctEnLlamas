using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// A person in the FICCT building, driven by a NavMeshAgent.
    /// Wander: before the alarm they walk the corridor and go in and out of rooms of their floor.
    /// Evacuate: when the alarm sounds they react after their own delay, speed up, go to their assigned
    /// exit (main or emergency) and then to the assembly point in the plaza, where they become Safe.
    /// Trapped: injured on the floor when the fire starts; the player presses E and they follow him.
    /// Disoriented: when the alarm sounds they wander confused until the player guides them (E).
    /// Following: follows the player; trapped people to the assembly point, disoriented ones to the ground floor.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class NpcPerson : MonoBehaviour, IInteractable
    {
        public enum NpcState { Wander, Evacuate, Disoriented, Trapped, Following, Safe, Unaware }
        /// <summary>Staff: does not hear the alarm (office, class); the player has to warn them with E.</summary>
        public enum RescueRole { None, Trapped, Disoriented, Staff }
        /// <summary>Who the person is: shown on a small sign above the head and worth points when saved.</summary>
        public enum PersonRole { Estudiante, Decano, Vicedecano, Secretaria, Auxiliar, Docente }

        [SerializeField] private string displayName = "Estudiante";
        [SerializeField] private int floor;
        [SerializeField] private NpcState initialState = NpcState.Wander;
        [SerializeField] private FloorWaypoints waypoints;

        [Header("Personality")]
        [SerializeField] private float walkSpeed = 1.4f;
        [SerializeField] private Vector2 pauseSeconds = new Vector2(2f, 7f);
        [SerializeField] private Color clothesColor = Color.white;

        [Header("Evacuation")]
        [SerializeField] private float evacuationSpeed = 2.6f;
        [SerializeField] private float reactionDelay = 2f;
        [SerializeField] private bool useEmergencyExit;

        [Header("Rescue (phase 3)")]
        [SerializeField] private RescueRole role = RescueRole.None;
        [SerializeField] private string rescueZone = "";
        [SerializeField] private Transform body;
        [SerializeField] private GameObject helpMarker;

        [Header("Role and points")]
        [SerializeField] private PersonRole personRole = PersonRole.Estudiante;

        private const float FollowGiveUpDistance = 14f;

        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int MotionSpeedId = Animator.StringToHash("MotionSpeed");
        private static readonly int GroundedId = Animator.StringToHash("Grounded");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private NavMeshAgent _agent;
        private Animator _animator;
        private CapsuleCollider _capsule;
        private NpcState _state;
        private float _waitTimer;
        private bool _waiting;
        private int _evacLeg;             // 0 = to the exit door, 1 = to the assembly point
        private Vector3 _evacTarget;
        private float _repathTimer;
        private Vector3 _confusedCenter;
        private float _followTimer;
        private float _yieldUntil;
        private bool _helpedByPlayer;

        public string DisplayName => displayName;
        public int Floor => floor;
        public NpcState State => _state;
        public NavMeshAgent Agent => _agent;
        public bool UsesEmergencyExit => useEmergencyExit;
        public RescueRole Role => role;
        public string RescueZone => rescueZone;
        public string MissionId => "rescate_" + name;
        public PersonRole Person => personRole;
        public bool IsStudent => personRole == PersonRole.Estudiante;
        /// <summary>Points when this person reaches the assembly point.</summary>
        public int Points => PointsFor(personRole);
        public string RoleLabel => RoleName(personRole);
        /// <summary>The player helped them (lifted, guided or warned) and they are safe.</summary>
        public bool RescuedByPlayer => _helpedByPlayer && _state == NpcState.Safe;
        public bool HelpedByPlayer => _helpedByPlayer;

        public static int PointsFor(PersonRole r)
        {
            switch (r)
            {
                case PersonRole.Decano:
                case PersonRole.Vicedecano: return 20;
                case PersonRole.Auxiliar:
                case PersonRole.Docente: return 10;
                default: return 5; // Estudiante, Secretaria
            }
        }

        public static string RoleName(PersonRole r)
        {
            switch (r)
            {
                case PersonRole.Decano: return "Decano";
                case PersonRole.Vicedecano: return "Vicedecano";
                case PersonRole.Secretaria: return "Secretaria";
                case PersonRole.Auxiliar: return "Auxiliar de materia";
                case PersonRole.Docente: return "Docente";
                default: return "Estudiante";
            }
        }

        public void ConfigureRole(PersonRole r) => personRole = r;

        /// <summary>Dean, vice-dean and secretary follow the player; everybody else, once helped, goes alone
        /// to the rear emergency exit (metal fire escape).</summary>
        public bool FollowsPlayer => personRole == PersonRole.Decano || personRole == PersonRole.Vicedecano
                                     || personRole == PersonRole.Secretaria;
        public string MissionTitle => role == RescueRole.Trapped
            ? $"Rescatar a {displayName} ({rescueZone})"
            : $"Guiar a {displayName}, desorientado/a ({rescueZone})";

        public void Configure(string personName, int floorIndex, FloorWaypoints floorWaypoints,
            float speed, Vector2 pauses, Color clothes, NpcState startState)
        {
            displayName = personName;
            floor = floorIndex;
            waypoints = floorWaypoints;
            walkSpeed = speed;
            pauseSeconds = pauses;
            clothesColor = clothes;
            initialState = startState;
        }

        public void ConfigureEvacuation(float runSpeed, float reaction, bool emergencyExit)
        {
            evacuationSpeed = runSpeed;
            reactionDelay = reaction;
            useEmergencyExit = emergencyExit;
        }

        public void ConfigureRescue(RescueRole rescueRole, string zone, Transform bodyRoot, GameObject marker)
        {
            role = rescueRole;
            rescueZone = zone;
            body = bodyRoot;
            helpMarker = marker;
            if (helpMarker != null) helpMarker.SetActive(false);
        }

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _animator = GetComponentInChildren<Animator>();
            _capsule = GetComponent<CapsuleCollider>();
            if (_animator != null) _animator.applyRootMotion = false;
            if (body == null && _animator != null) body = _animator.transform;
            if (helpMarker != null) helpMarker.SetActive(false);
            ApplyClothesColor();
            RoleTag.Create(this);
        }

        private void OnEnable()
        {
            DrillManager.AlarmRaised += OnAlarm;
            DrillManager.RouteBlocked += OnRouteBlocked;
            DrillManager.FireStarted += OnFire;
        }

        private void OnDisable()
        {
            DrillManager.AlarmRaised -= OnAlarm;
            DrillManager.RouteBlocked -= OnRouteBlocked;
            DrillManager.FireStarted -= OnFire;
        }

        private void Start()
        {
            _agent.speed = walkSpeed;
            _state = initialState;

            if (!_agent.isOnNavMesh && NavMesh.SamplePosition(transform.position, out var hit, 2f, NavMesh.AllAreas))
                _agent.Warp(hit.position);

            // Stagger the first move so everybody does not start walking on the same frame
            _waiting = true;
            _waitTimer = Random.Range(0f, pauseSeconds.y);
        }

        private void Update()
        {
            if (!_agent.isOnNavMesh) return;

            // Step aside when the player walks into them (doors, narrow corridors)
            bool canYield = _state == NpcState.Wander || _state == NpcState.Following || _state == NpcState.Safe;
            if (canYield && Time.time < _yieldUntil) { UpdateAnimator(); return; }
            if (canYield && TryStepAside()) { UpdateAnimator(); return; }

            switch (_state)
            {
                case NpcState.Wander:
                    // Trapped people stay at their spot (studying / attending) until the fire catches them
                    // Staff stay at their desk / class
                    if (role != RescueRole.Trapped && role != RescueRole.Staff) UpdateWander();
                    break;
                case NpcState.Evacuate:
                    UpdateEvacuate();
                    break;
                case NpcState.Disoriented:
                    UpdateDisoriented();
                    break;
                case NpcState.Following:
                    UpdateFollowing();
                    break;
            }

            UpdateAnimator();
        }

        private void LateUpdate()
        {
            if (helpMarker == null || !helpMarker.activeSelf) return;
            var dm = DrillManager.Instance;
            Camera cam = dm != null && dm.Player != null ? dm.Player.PlayerCamera : Camera.main;
            if (cam == null) return;
            var t = helpMarker.transform;
            t.position = transform.position + Vector3.up * (_state == NpcState.Trapped ? 1.15f : 2.45f)
                         + Vector3.up * (Mathf.Sin(Time.time * 3f) * 0.05f);
            t.rotation = Quaternion.LookRotation(t.position - cam.transform.position);
        }

        // ── Wander (class time) ──

        private void UpdateWander()
        {
            if (_waiting)
            {
                _waitTimer -= Time.deltaTime;
                if (_waitTimer <= 0f)
                {
                    _waiting = false;
                    GoToNextSpot();
                }
                return;
            }

            if (_agent.pathPending) return;

            bool arrived = _agent.remainingDistance <= _agent.stoppingDistance + 0.15f;
            if (arrived || _agent.isPathStale || _agent.pathStatus == NavMeshPathStatus.PathInvalid)
            {
                _waiting = true;
                _waitTimer = Random.Range(pauseSeconds.x, pauseSeconds.y);
            }
        }

        private void GoToNextSpot()
        {
            if (waypoints == null) return;
            _agent.speed = walkSpeed;
            _agent.stoppingDistance = 0.3f;
            _agent.SetDestination(waypoints.GetRandom(transform.position));
        }

        // ── Fire / alarm reactions ──

        private void OnFire()
        {
            if (role == RescueRole.Trapped && _state == NpcState.Wander) FallInjured();
            else if (role == RescueRole.Staff && _state == NpcState.Wander) BecomeUnaware();
        }

        /// <summary>Staff keep working: they did not hear the alarm. Shows the marker until the player warns them.</summary>
        private void BecomeUnaware()
        {
            _state = NpcState.Unaware;
            _waiting = false;
            if (_agent.isOnNavMesh) _agent.ResetPath();
            if (helpMarker != null) helpMarker.SetActive(true);
        }

        private void OnAlarm()
        {
            if (!isActiveAndEnabled || _state != NpcState.Wander) return;
            if (role == RescueRole.Trapped) { FallInjured(); return; }
            if (role == RescueRole.Staff) { BecomeUnaware(); return; }
            StartCoroutine(ReactThenEvacuate());
        }

        private IEnumerator ReactThenEvacuate()
        {
            yield return new WaitForSeconds(reactionDelay);
            if (_state != NpcState.Wander) yield break;
            if (role == RescueRole.Disoriented) BecomeDisoriented();
            else BeginEvacuation();
        }

        // ── Evacuation ──

        public void BeginEvacuation() => BeginEvacuation(null);

        private void BeginEvacuation(Transform forcedExit)
        {
            var dm = DrillManager.Instance;
            if (dm == null) return;
            _state = NpcState.Evacuate;
            _waiting = false;
            _agent.isStopped = false;
            _agent.speed = evacuationSpeed;
            _agent.acceleration = 12f;
            _agent.stoppingDistance = 0.4f;
            _evacLeg = 0;
            Transform exit = dm.MainExit;
            if (useEmergencyExit)
            {
                // Upper floors take the rear metal fire escape; the ground floor uses the rear emergency door
                if (floor >= 1 && dm.FireEscapeExit != null) exit = dm.FireEscapeExit;
                else if (dm.EmergencyExit != null) exit = dm.EmergencyExit;
            }
            if (AboveCollapse(dm)) exit = dm.FireEscapeExit;
            if (forcedExit != null) exit = forcedExit;
            if (exit == null) { _evacLeg = 1; _evacTarget = dm.Assembly.RandomGatherSpot(); }
            else _evacTarget = exit.position + new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));
            _agent.SetDestination(_evacTarget);
        }

        /// <summary>Main stair collapsed between the 3rd and 2nd floor: anyone above it must use the metal stair.</summary>
        private bool AboveCollapse(DrillManager dm) =>
            dm.IsRouteBlocked && dm.FireEscapeExit != null && transform.position.y > 9.5f;

        private void OnRouteBlocked()
        {
            var dm = DrillManager.Instance;
            if (dm == null || _state != NpcState.Evacuate || _evacLeg != 0 || !AboveCollapse(dm)) return;
            _evacTarget = dm.FireEscapeExit.position + new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-0.8f, 0.8f));
            _agent.SetDestination(_evacTarget);
        }

        private void UpdateEvacuate()
        {
            var dm = DrillManager.Instance;
            if (dm == null || _agent.pathPending) return;

            // Recalculate when the path is no longer valid (blocked route, carved obstacle...)
            _repathTimer -= Time.deltaTime;
            if ((_agent.isPathStale || _agent.pathStatus == NavMeshPathStatus.PathInvalid) && _repathTimer <= 0f)
            {
                _repathTimer = 1f;
                _agent.SetDestination(_evacTarget);
                return;
            }

            if (_evacLeg == 0)
            {
                if (_agent.remainingDistance <= 2.0f)
                {
                    _evacLeg = 1;
                    _evacTarget = dm.Assembly.RandomGatherSpot();
                    _agent.SetDestination(_evacTarget);
                }
                return;
            }

            // Safe as soon as they are inside the assembly area; they keep walking calmly to their spot
            if (dm.Assembly.Contains(transform.position)) MarkSafe();
        }

        private void MarkSafe()
        {
            _state = NpcState.Safe;
            _agent.isStopped = false;
            _agent.speed = walkSpeed;
            if (DrillManager.Instance != null && (_helpedByPlayer || !IsStudent))
                DrillManager.Notify($"+{Points} pts · {RoleLabel} {displayName} a salvo en el punto de encuentro");
        }

        // ── Trapped / injured ──

        private void FallInjured()
        {
            _state = NpcState.Trapped;
            _waiting = false;
            if (_agent.isOnNavMesh) _agent.ResetPath();
            _agent.isStopped = true;
            SetLyingDown(true);
            if (helpMarker != null) helpMarker.SetActive(true);
        }

        private void SetLyingDown(bool lying)
        {
            if (body != null)
            {
                body.localRotation = lying ? Quaternion.Euler(-90f, 0f, 0f) : Quaternion.identity;
                body.localPosition = lying ? new Vector3(0f, 0.15f, 0f) : Vector3.zero;
            }
            if (_capsule != null)
            {
                _capsule.direction = lying ? 2 : 1;
                _capsule.center = lying ? new Vector3(0f, 0.25f, -0.85f) : new Vector3(0f, 0.9f, 0f);
            }
        }

        // ── Disoriented ──

        private void BecomeDisoriented()
        {
            _state = NpcState.Disoriented;
            _confusedCenter = transform.position;
            _agent.speed = 0.8f;
            _agent.stoppingDistance = 0.2f;
            if (helpMarker != null) helpMarker.SetActive(true);
        }

        private void UpdateDisoriented()
        {
            if (_agent.pathPending || _agent.remainingDistance > 0.4f) return;
            // Pace confused around the same spot
            Vector2 r = Random.insideUnitCircle * 2.5f;
            Vector3 p = _confusedCenter + new Vector3(r.x, 0f, r.y);
            if (NavMesh.SamplePosition(p, out var hit, 1f, NavMesh.AllAreas)) _agent.SetDestination(hit.position);
        }

        /// <summary>Helped by the player: stands up (if injured) and walks alone to the rear emergency exit.</summary>
        private void GoToRearExitAlone(bool injured)
        {
            SetLyingDown(false);
            if (helpMarker != null) helpMarker.SetActive(false);
            useEmergencyExit = true;
            if (injured) evacuationSpeed = Mathf.Min(evacuationSpeed, 1.9f); // limping
            BeginEvacuation();
        }

        // ── Following the player ──

        private void StartFollowing()
        {
            _state = NpcState.Following;
            SetLyingDown(false);
            if (helpMarker != null) helpMarker.SetActive(false);
            _agent.isStopped = false;
            _agent.stoppingDistance = 1.8f;
            _agent.acceleration = 12f;
            _followTimer = 0f;
        }

        private void UpdateFollowing()
        {
            var dm = DrillManager.Instance;
            var player = dm != null ? dm.Player : null;
            if (player == null) return;

            // Disoriented people only need to be guided down to the ground floor; then they find the exit
            if (role == RescueRole.Disoriented && transform.position.y < 1.2f)
            {
                DrillManager.Notify($"{displayName} ya sabe salir: va al punto de encuentro.");
                BeginEvacuation();
                return;
            }

            if (dm.Assembly.Contains(transform.position))
            {
                MarkSafe();
                return;
            }

            float dist = Vector3.Distance(transform.position, player.transform.position);

            // The player reached an emergency exit with them: they leave through it on their own
            if (dist < 7f && Mathf.Abs(transform.position.y - player.transform.position.y) < 1.6f
                && dm.NearEmergencyExit(player.transform.position, 3.5f, out var exitHere))
            {
                if (helpMarker != null) helpMarker.SetActive(false);
                useEmergencyExit = true;
                BeginEvacuation(exitHere);
                DrillManager.Notify($"{RoleLabel} {displayName} sale por la salida de emergencia y va al punto de encuentro.");
                return;
            }
            bool lost = dist > FollowGiveUpDistance;
            _agent.isStopped = lost;
            if (helpMarker != null) helpMarker.SetActive(lost); // waits, asking for help again
            if (lost) return;

            _followTimer -= Time.deltaTime;
            if (_followTimer <= 0f)
            {
                _followTimer = 0.25f;
                _agent.speed = Mathf.Clamp(dist * 1.1f, 1.6f, 4.8f);
                _agent.stoppingDistance = 1.8f;
                // Aim at a spot behind the player (relative to where he walks), never at the player himself
                Vector3 goal = player.transform.position;
                Vector3 pv = dm.PlayerVelocity;
                if (pv.sqrMagnitude > 0.3f) goal -= pv.normalized * 1.6f;
                if (NavMesh.SamplePosition(goal, out var hit, 2f, NavMesh.AllAreas) ||
                    NavMesh.SamplePosition(player.transform.position, out hit, 2f, NavMesh.AllAreas))
                    _agent.SetDestination(hit.position);
            }
        }

        // ── Step aside ──

        /// <summary>
        /// If the player is walking toward this person and is very close, move ~1.3 m to one side
        /// (or ahead along the player's direction when there is no room at the sides, e.g. in a doorway).
        /// </summary>
        private bool TryStepAside()
        {
            var dm = DrillManager.Instance;
            if (dm == null || dm.Player == null) return false;

            Vector3 toMe = transform.position - dm.Player.transform.position;
            if (Mathf.Abs(toMe.y) > 1.5f) return false;
            toMe.y = 0f;
            float dist = toMe.magnitude;
            if (dist > 1.8f || dist < 0.01f) return false;

            Vector3 pv = dm.PlayerVelocity;
            bool walkingIntoMe = pv.sqrMagnitude > 0.3f && Vector3.Dot(pv.normalized, toMe / dist) > 0.3f;
            if (!walkingIntoMe) return false;

            Vector3 dir = pv.normalized;
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            float sign = Vector3.Dot(toMe, side) >= 0f ? 1f : -1f;
            Vector3 here = transform.position;
            Vector3[] options =
            {
                here + side * sign * 1.3f + dir * 0.3f,   // the side I am already on
                here - side * sign * 1.3f + dir * 0.3f,   // the other side
                here + dir * 1.8f                          // no room at the sides: move ahead, out of the doorway
            };
            foreach (var o in options)
            {
                if (NavMesh.Raycast(here, o, out var hit, NavMesh.AllAreas) && Vector3.Distance(here, hit.position) < 0.8f)
                    continue; // a wall is right there
                Vector3 target = NavMesh.Raycast(here, o, out hit, NavMesh.AllAreas) ? hit.position : o;
                _agent.isStopped = false;
                _agent.speed = Mathf.Max(_agent.speed, 2.2f);
                _agent.stoppingDistance = 0.1f; // the side step is short: do not count it as "arrived"
                _agent.SetDestination(target);
                _yieldUntil = Time.time + 1.2f;
                _followTimer = 0f;
                return true;
            }
            return false;
        }

        // ── IInteractable (E) ──

        public string PromptLabel
        {
            get
            {
                switch (_state)
                {
                    case NpcState.Trapped: return $"<b>[E] Ayudar a {displayName} a levantarse</b>";
                    case NpcState.Disoriented: return $"<b>[E] Indicar a {displayName} la salida de emergencia</b>";
                    case NpcState.Unaware: return $"<b>[E] Avisar a {displayName} ({RoleLabel}): ¡evacúe!</b>";
                    default: return string.Empty;
                }
            }
        }

        public void Interact(GameObject interactor)
        {
            if (_state != NpcState.Unaware && _state != NpcState.Trapped && _state != NpcState.Disoriented) return;
            bool injured = _state == NpcState.Trapped;
            _helpedByPlayer = true;
            if (FollowsPlayer)
            {
                StartFollowing();
                DrillManager.Notify($"{RoleLabel} {displayName} te sigue. Llévalo/a al punto de encuentro en la plaza.");
                return;
            }
            GoToRearExitAlone(injured);
            DrillManager.Notify(injured
                ? $"{displayName} se levanta y va sola/o a la salida de emergencia trasera."
                : $"{RoleLabel} {displayName}: «¡Gracias! Voy por la salida de emergencia de atrás.»");
        }

        // ── Visuals ──

        private void UpdateAnimator()
        {
            if (_animator == null) return;
            float speed = _state == NpcState.Trapped ? 0f : _agent.velocity.magnitude;
            _animator.SetFloat(SpeedId, speed);
            _animator.SetFloat(MotionSpeedId, 1f);
            _animator.SetBool(GroundedId, true);
        }

        private void ApplyClothesColor()
        {
            var block = new MaterialPropertyBlock();
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                for (int i = 0; i < r.sharedMaterials.Length; i++)
                {
                    r.GetPropertyBlock(block, i);
                    block.SetColor(BaseColorId, clothesColor);
                    r.SetPropertyBlock(block, i);
                }
            }
        }
    }
}

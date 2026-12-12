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
    /// Speed, pauses, reaction time and exit differ per person.
    /// (Disoriented / Trapped / Following are completed in phase 3.)
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class NpcPerson : MonoBehaviour
    {
        public enum NpcState { Wander, Evacuate, Disoriented, Trapped, Following, Safe }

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

        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int MotionSpeedId = Animator.StringToHash("MotionSpeed");
        private static readonly int GroundedId = Animator.StringToHash("Grounded");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private NavMeshAgent _agent;
        private Animator _animator;
        private NpcState _state;
        private float _waitTimer;
        private bool _waiting;
        private int _evacLeg;             // 0 = to the exit door, 1 = to the assembly point
        private Vector3 _evacTarget;
        private float _repathTimer;

        public string DisplayName => displayName;
        public int Floor => floor;
        public NpcState State => _state;
        public NavMeshAgent Agent => _agent;
        public bool UsesEmergencyExit => useEmergencyExit;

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

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _animator = GetComponentInChildren<Animator>();
            if (_animator != null) _animator.applyRootMotion = false;
            ApplyClothesColor();
        }

        private void OnEnable() => DrillManager.AlarmRaised += OnAlarm;
        private void OnDisable() => DrillManager.AlarmRaised -= OnAlarm;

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

            switch (_state)
            {
                case NpcState.Wander:
                    UpdateWander();
                    break;
                case NpcState.Evacuate:
                    UpdateEvacuate();
                    break;
            }

            UpdateAnimator();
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
            _agent.SetDestination(waypoints.GetRandom(transform.position));
        }

        // ── Evacuation ──

        private void OnAlarm()
        {
            if (_state == NpcState.Wander && isActiveAndEnabled)
                StartCoroutine(ReactThenEvacuate());
        }

        private IEnumerator ReactThenEvacuate()
        {
            yield return new WaitForSeconds(reactionDelay);
            if (_state != NpcState.Wander) yield break;
            BeginEvacuation();
        }

        public void BeginEvacuation()
        {
            var dm = DrillManager.Instance;
            if (dm == null) return;
            _state = NpcState.Evacuate;
            _waiting = false;
            _agent.speed = evacuationSpeed;
            _agent.acceleration = 12f;
            _agent.stoppingDistance = 0.4f;
            _evacLeg = 0;
            Transform exit = useEmergencyExit && dm.EmergencyExit != null ? dm.EmergencyExit : dm.MainExit;
            if (exit == null) { _evacLeg = 1; _evacTarget = dm.Assembly.RandomGatherSpot(); }
            else _evacTarget = exit.position + new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));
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
            if (dm.Assembly.Contains(transform.position))
            {
                _state = NpcState.Safe;
                _agent.speed = walkSpeed;
            }
        }

        // ── Visuals ──

        private void UpdateAnimator()
        {
            if (_animator == null) return;
            _animator.SetFloat(SpeedId, _agent.velocity.magnitude);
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

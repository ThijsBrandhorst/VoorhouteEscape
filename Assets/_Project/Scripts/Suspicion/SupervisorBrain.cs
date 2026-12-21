using System;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using SchoolEscape.Stealth;

namespace SchoolEscape.NPC {
    /// <summary>
    /// The school supervisor. Owns the NavMeshAgent and the state machine and reacts to the suspicion level:
    /// Alert = looks, Suspicious = investigates, Searching = searches. Seeing the player starts a chase;
    /// reaching the player triggers the (child-friendly) caught sequence. Works with a plain cube body.
    /// Put on the supervisor root object (needs a NavMeshAgent on a baked NavMesh).
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [AddComponentMenu("School Escape/NPC/School Supervisor")]
    public sealed class SupervisorBrain : MonoBehaviour {
        [Header("References")]
        [SerializeField] private SupervisorSettings settings;
        [SerializeField] private PatrolRoute patrolRoute;
        [SerializeField] private SupervisorVision vision;
        [Tooltip("Optional. Where the supervisor goes back to after catching the player. Empty = where it started.")]
        [SerializeField] private Transform homePoint;

        [Header("Animation (optional, for your future model)")]
        [SerializeField] private Animator animator;
        [Tooltip("Float parameter, 0..1 movement speed.")]
        [SerializeField] private string speedParameter = "Speed";
        [Tooltip("Bool parameter, true while chasing.")]
        [SerializeField] private string chasingParameter = "Chasing";

        [Header("Events")]
        [SerializeField] private UnityEvent onSpotted;
        [SerializeField] private UnityEvent onLostPlayer;
        [SerializeField] private UnityEvent onCaughtPlayer;

        private readonly SupervisorStateMachine _machine = new SupervisorStateMachine();
        private Vector3 _homePosition;
        private Quaternion _homeRotation;
        private bool _hasSpeedParam, _hasChasingParam, _externalAnimator;

        public SupervisorSettings Settings => settings;
        public PatrolRoute Route => patrolRoute;
        public SupervisorVision Vision => vision;
        public NavMeshAgent Agent { get; private set; }
        public SuspicionManager Suspicion { get; private set; }
        public PlayerStealthTarget Player { get; private set; }
        public ZoneManager Zones { get; private set; }

        public IdleState Idle { get; private set; }
        public PatrolState Patrol { get; private set; }
        public SuspiciousState Suspicious { get; private set; }
        public InvestigateState Investigate { get; private set; }
        public SearchState Search { get; private set; }
        public ChaseState Chase { get; private set; }
        public CatchState Catch { get; private set; }

        public Vector3 InvestigationPoint { get; set; }
        public Vector3 SearchCenter { get; set; }
        public SupervisorStateKind CurrentKind => _machine.Current != null ? _machine.Current.Kind : SupervisorStateKind.Idle;
        public bool IsLookingAround => _machine.Current != null && _machine.Current.IsLookingAround;

        public event Action<SupervisorStateKind, SupervisorStateKind> StateChanged;

        // Multipliers coming from the suspicion level and the difficulty.
        private SuspicionLevel Level => Suspicion != null ? Suspicion.Level : SuspicionLevel.Calm;
        private StealthDifficulty Difficulty => Suspicion != null ? Suspicion.Difficulty : StealthDifficulty.Normal;
        public float SpeedMultiplier => settings.GetReaction(Level).speedMultiplier * settings.GetDifficulty(Difficulty).speedMultiplier;
        public float VisionMultiplier => settings.GetReaction(Level).visionRangeMultiplier * settings.GetDifficulty(Difficulty).visionMultiplier;
        public float AwarenessMultiplier => settings.GetReaction(Level).awarenessMultiplier * settings.GetDifficulty(Difficulty).awarenessMultiplier;
        public float LoseSightMultiplier => settings.GetDifficulty(Difficulty).loseSightMultiplier;

        private void Awake() {
            Agent = GetComponent<NavMeshAgent>();
            if (vision == null) vision = GetComponent<SupervisorVision>();
            if (settings == null || vision == null) {
                Debug.LogError("SupervisorBrain: Settings and a SupervisorVision component are required.", this);
                enabled = false;
                return;
            }

            Suspicion = FindFirstObjectByType<SuspicionManager>();
            Player = FindFirstObjectByType<PlayerStealthTarget>();
            Zones = FindFirstObjectByType<ZoneManager>();
            if (Player == null) Debug.LogWarning("SupervisorBrain: no PlayerStealthTarget in the scene.", this);
            if (Suspicion == null) Debug.LogWarning("SupervisorBrain: no SuspicionManager; the supervisor only reacts to sight.", this);

            Agent.acceleration = settings.Acceleration;
            Agent.angularSpeed = settings.TurnSpeed;
            Agent.stoppingDistance = 0.3f;
            Agent.autoBraking = true;

            _homePosition = homePoint != null ? homePoint.position : transform.position;
            _homeRotation = homePoint != null ? homePoint.rotation : transform.rotation;

            Idle = new IdleState(this);
            Patrol = new PatrolState(this);
            Suspicious = new SuspiciousState(this);
            Investigate = new InvestigateState(this);
            Search = new SearchState(this);
            Chase = new ChaseState(this);
            Catch = new CatchState(this);

            // When a SupervisorAnimator is present it drives the Animator, so this basic hook stays out of the way.
            _externalAnimator = GetComponent<SupervisorAnimator>() != null;
            if (animator != null && !_externalAnimator) {
                foreach (AnimatorControllerParameter p in animator.parameters) {
                    if (p.name == speedParameter && p.type == AnimatorControllerParameterType.Float) _hasSpeedParam = true;
                    if (p.name == chasingParameter && p.type == AnimatorControllerParameterType.Bool) _hasChasingParam = true;
                }
            }
        }

        private void OnEnable() {
            _machine.Changed += OnMachineChanged;
            if (Suspicion == null) return;
            Suspicion.Reported += OnReported;
            Suspicion.LevelChanged += OnLevelChanged;
            Suspicion.PlayerRespawned += ResetAfterCatch;
        }

        private void OnDisable() {
            _machine.Changed -= OnMachineChanged;
            if (Suspicion == null) return;
            Suspicion.Reported -= OnReported;
            Suspicion.LevelChanged -= OnLevelChanged;
            Suspicion.PlayerRespawned -= ResetAfterCatch;
            Suspicion.SetDecayBlocked(this, false);
        }

        private void Start() {
            if (!Agent.isOnNavMesh)
                Debug.LogError("SupervisorBrain: the agent is not on a NavMesh. Bake the NavMesh and place the supervisor on it.", this);
            ReturnToDefault();
        }

        private void Update() {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            vision.Tick(dt);
            ReactToSight(dt);
            _machine.Tick(dt);
            UpdateAnimator();
        }

        // ---------------------------------------------------------------- Reactions

        private void ReactToSight(float dt) {
            SupervisorStateKind kind = CurrentKind;
            if (kind == SupervisorStateKind.Chase || kind == SupervisorStateKind.Catch) return;

            if (vision.CanSeePlayer && Suspicion != null)
                Suspicion.AddContinuousSuspicion(settings.SeenSuspicionPerSecond * dt, Player.Position);

            if (vision.Awareness >= 1f) {
                GoTo(Chase);
            } else if (vision.Awareness >= settings.NoticeAwareness && (kind == SupervisorStateKind.Patrol || kind == SupervisorStateKind.Idle)) {
                InvestigationPoint = vision.LastKnownPosition;
                GoTo(Suspicious);
            }
        }

        private void OnReported(SuspicionReport report) => ReactToSuspicion(report.Position);

        private void OnLevelChanged(SuspicionLevel from, SuspicionLevel to) {
            if (to > from && to != SuspicionLevel.Caught) ReactToSuspicion(Suspicion.LastSuspiciousPosition);
        }

        /// <summary>Decides what to do with a suspicious position based on the current suspicion level.</summary>
        public void ReactToSuspicion(Vector3 position) {
            SupervisorStateKind kind = CurrentKind;
            if (kind == SupervisorStateKind.Chase || kind == SupervisorStateKind.Catch) return;

            InvestigationPoint = position;
            switch (Level) {
                case SuspicionLevel.Alert:
                    if (kind == SupervisorStateKind.Patrol || kind == SupervisorStateKind.Idle) GoTo(Suspicious);
                    break;
                case SuspicionLevel.Suspicious:
                    if (kind == SupervisorStateKind.Investigate) Investigate.Retarget();
                    else if (kind != SupervisorStateKind.Search) GoTo(Investigate);
                    break;
                case SuspicionLevel.Searching:
                    SearchCenter = position;
                    GoTo(Search);
                    break;
            }
        }

        // ---------------------------------------------------------------- Used by the states

        public void GoTo(SupervisorState state) => _machine.ChangeState(state);

        public void ReturnToDefault() {
            if (patrolRoute != null && patrolRoute.Count > 0) GoTo(Patrol);
            else GoTo(Idle);
        }

        public void SetPatrolRoute(PatrolRoute route) {
            patrolRoute = route;
            if (CurrentKind == SupervisorStateKind.Patrol) Patrol.Restart();
            else if (CurrentKind == SupervisorStateKind.Idle) ReturnToDefault();
        }

        public void SetSpeed(float baseSpeed) => Agent.speed = baseSpeed * SpeedMultiplier;

        public bool MoveTo(Vector3 destination, float sampleRadius = 3f) {
            if (!Agent.isOnNavMesh) return false;
            if (!NavMesh.SamplePosition(destination, out NavMeshHit hit, sampleRadius, NavMesh.AllAreas)) return false;
            if (!IsAllowed(hit.position)) return false;
            Agent.isStopped = false;
            return Agent.SetDestination(hit.position);
        }

        /// <summary>False inside zones where "NPCs Can Enter" is turned off.</summary>
        public bool IsAllowed(Vector3 position) {
            if (Zones == null) return true;
            SchoolZone zone = Zones.GetZoneAt(position);
            return zone == null || zone.NpcsCanEnter;
        }

        public bool HasArrived() {
            if (!Agent.isOnNavMesh || Agent.pathPending) return false;
            if (Agent.pathStatus == NavMeshPathStatus.PathInvalid) return true;
            return Agent.remainingDistance <= Agent.stoppingDistance + 0.2f;
        }

        public void Stop() {
            if (!Agent.isOnNavMesh) return;
            Agent.isStopped = true;
            Agent.ResetPath();
        }

        public void FaceTowards(Vector3 point, float degreesPerSecond) {
            Vector3 dir = point - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), degreesPerSecond * Time.deltaTime);
        }

        public void NotifySpotted() => onSpotted?.Invoke();
        public void NotifyLostPlayer() => onLostPlayer?.Invoke();

        public void NotifyCaught() {
            onCaughtPlayer?.Invoke();
            if (Suspicion != null) Suspicion.TriggerCaught(transform);
        }

        /// <summary>After the caught sequence: back to the start and back to patrolling.</summary>
        public void ResetAfterCatch() {
            Vector3 target = homePoint != null ? homePoint.position : _homePosition;
            if (NavMesh.SamplePosition(target, out NavMeshHit hit, 3f, NavMesh.AllAreas)) Agent.Warp(hit.position);
            else Agent.Warp(target);
            transform.rotation = _homeRotation;
            vision.ResetAwareness();
            ReturnToDefault();
            if (CurrentKind == SupervisorStateKind.Catch || CurrentKind == SupervisorStateKind.Chase) GoTo(Idle);
        }

        private void OnMachineChanged(SupervisorState from, SupervisorState to) {
            if (Suspicion != null) Suspicion.SetDecayBlocked(this, to.BlocksSuspicionDecay);
            StateChanged?.Invoke(from != null ? from.Kind : SupervisorStateKind.Idle, to.Kind);
        }

        private void UpdateAnimator() {
            if (animator == null || _externalAnimator) return;
            if (_hasSpeedParam) animator.SetFloat(speedParameter, Mathf.Clamp01(Agent.velocity.magnitude / Mathf.Max(0.1f, settings.ChaseSpeed)));
            if (_hasChasingParam) animator.SetBool(chasingParameter, CurrentKind == SupervisorStateKind.Chase);
        }
    }
}
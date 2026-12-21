using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace SchoolEscape.NPC
{
    /// <summary>
    /// Drives the supervisor's Animator from what the AI is doing. The NavMeshAgent moves the character
    /// (root motion is switched off), this script only feeds the Animator parameters:
    ///   Speed (float, metres/second), Turn (float, -1..1, optional), LookingAround (bool), Chasing (bool),
    ///   Caught (bool) and the triggers Notice, Spotted, GaveUp.
    /// Parameters that do not exist in your controller are skipped silently, so you can add animations step by step.
    /// Put on the supervisor root (next to SupervisorBrain). The model with the Animator can be a child.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("School Escape/NPC/Supervisor Animator")]
    public sealed class SupervisorAnimator : MonoBehaviour
    {
        [SerializeField] private SupervisorBrain brain;
        [Tooltip("The Animator on your Mixamo model. Empty = found automatically in the children.")]
        [SerializeField] private Animator animator;

        [Header("Parameter names (must match the Animator Controller)")]
        [SerializeField] private string speedParameter = "Speed";
        [SerializeField] private string turnParameter = "Turn";
        [SerializeField] private string lookingAroundParameter = "LookingAround";
        [SerializeField] private string chasingParameter = "Chasing";
        [SerializeField] private string caughtParameter = "Caught";
        [SerializeField] private string noticeTrigger = "Notice";
        [SerializeField] private string spottedTrigger = "Spotted";
        [SerializeField] private string gaveUpTrigger = "GaveUp";

        [Header("Movement")]
        [Tooltip("Smoothing of the Speed parameter (seconds).")]
        [SerializeField, Min(0f)] private float speedDamp = 0.1f;
        [Tooltip("Speed up/slow down the walk and run clips so the feet match the real movement speed.")]
        [SerializeField] private bool matchFootSpeed = true;
        [Tooltip("Speed (m/s) at which your Walk clip looks right. Mixamo 'Walking' is about 1.5.")]
        [SerializeField, Min(0.1f)] private float walkClipSpeed = 1.5f;
        [Tooltip("Speed (m/s) at which your Run clip looks right. Mixamo 'Running' is about 4.")]
        [SerializeField, Min(0.1f)] private float runClipSpeed = 4.2f;
        [SerializeField, Range(0.3f, 1f)] private float minPlaybackSpeed = 0.75f;
        [SerializeField, Range(1f, 2f)] private float maxPlaybackSpeed = 1.35f;

        [Header("Variety")]
        [Tooltip("Chance that he looks around during a pause (waypoint, search spot). 1 = always.")]
        [SerializeField, Range(0f, 1f)] private float lookAroundChance = 0.8f;

        private NavMeshAgent _agent;
        private readonly HashSet<int> _parameters = new HashSet<int>();
        private int _speedHash, _turnHash, _lookHash, _chasingHash, _caughtHash, _noticeHash, _spottedHash, _gaveUpHash;
        private bool _wasLooking, _wantsLook;
        private float _lastYaw;

        private void Awake()
        {
            if (brain == null) brain = GetComponent<SupervisorBrain>();
            _agent = GetComponent<NavMeshAgent>();
            if (animator == null) animator = GetComponentInChildren<Animator>(true);
            if (brain == null || _agent == null || animator == null)
            {
                Debug.LogWarning("SupervisorAnimator: needs a SupervisorBrain, a NavMeshAgent and an Animator (on your model). Disabled.", this);
                enabled = false;
                return;
            }

            animator.applyRootMotion = false; // the NavMeshAgent moves the character, not the animation
            if (animator.runtimeAnimatorController == null)
                Debug.LogWarning("SupervisorAnimator: the Animator has no controller. Build one with School Escape > Setup > Supervisor Animator Builder.", this);

            _speedHash = Animator.StringToHash(speedParameter);
            _turnHash = Animator.StringToHash(turnParameter);
            _lookHash = Animator.StringToHash(lookingAroundParameter);
            _chasingHash = Animator.StringToHash(chasingParameter);
            _caughtHash = Animator.StringToHash(caughtParameter);
            _noticeHash = Animator.StringToHash(noticeTrigger);
            _spottedHash = Animator.StringToHash(spottedTrigger);
            _gaveUpHash = Animator.StringToHash(gaveUpTrigger);
            foreach (AnimatorControllerParameter p in animator.parameters) _parameters.Add(p.nameHash);

            _lastYaw = transform.eulerAngles.y;
        }

        private void OnEnable()
        {
            if (brain != null) brain.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            if (brain != null) brain.StateChanged -= OnStateChanged;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // Speed
            Vector3 v = _agent.velocity;
            v.y = 0f;
            float speed = v.magnitude;
            SetFloat(_speedHash, speed, speedDamp, dt);

            // Match the animation speed to the real speed so the feet do not slide
            if (matchFootSpeed)
            {
                float playback = 1f;
                if (speed > 0.1f)
                {
                    float natural = Mathf.Clamp(speed, walkClipSpeed, runClipSpeed);
                    playback = Mathf.Clamp(speed / natural, minPlaybackSpeed, maxPlaybackSpeed);
                }
                animator.speed = playback;
            }

            // Turning (optional, for turn-in-place animations)
            float yaw = transform.eulerAngles.y;
            float rate = Mathf.DeltaAngle(_lastYaw, yaw) / dt;
            _lastYaw = yaw;
            float turnSpeed = brain.Settings != null ? Mathf.Max(1f, brain.Settings.TurnSpeed) : 240f;
            SetFloat(_turnHash, Mathf.Clamp(rate / turnSpeed, -1f, 1f), 0.1f, dt);

            // Looking around during pauses (random chance per pause)
            bool looking = brain.IsLookingAround;
            if (looking && !_wasLooking) _wantsLook = Random.value <= lookAroundChance;
            if (!looking) _wantsLook = false;
            _wasLooking = looking;
            SetBool(_lookHash, looking && _wantsLook);
        }

        private void OnStateChanged(SupervisorStateKind from, SupervisorStateKind to)
        {
            ResetTrigger(_noticeHash);
            ResetTrigger(_spottedHash);
            ResetTrigger(_gaveUpHash);

            SetBool(_chasingHash, to == SupervisorStateKind.Chase);
            SetBool(_caughtHash, to == SupervisorStateKind.Catch);

            switch (to)
            {
                case SupervisorStateKind.Suspicious:
                    SetTrigger(_noticeHash);
                    break;
                case SupervisorStateKind.Chase:
                    SetTrigger(_spottedHash);
                    break;
                case SupervisorStateKind.Patrol:
                    if (from == SupervisorStateKind.Search || from == SupervisorStateKind.Investigate) SetTrigger(_gaveUpHash);
                    break;
            }
        }

        // Safe setters: parameters that are not in the controller are ignored.
        private void SetFloat(int hash, float value, float damp, float dt)
        {
            if (_parameters.Contains(hash)) animator.SetFloat(hash, value, damp, dt);
        }

        private void SetBool(int hash, bool value)
        {
            if (_parameters.Contains(hash)) animator.SetBool(hash, value);
        }

        private void SetTrigger(int hash)
        {
            if (_parameters.Contains(hash)) animator.SetTrigger(hash);
        }

        private void ResetTrigger(int hash)
        {
            if (_parameters.Contains(hash)) animator.ResetTrigger(hash);
        }
    }
}

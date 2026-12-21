using UnityEngine;
using SchoolEscape.Stealth;

namespace SchoolEscape.NPC {
    /// <summary>Stands still (used when no patrol route is set).</summary>
    public sealed class IdleState : SupervisorState {
        public IdleState(SupervisorBrain brain) : base(brain) { }
        public override SupervisorStateKind Kind => SupervisorStateKind.Idle;
        public override void Enter() => Brain.Stop();
    }

    /// <summary>Walks the patrol route and waits at each waypoint.</summary>
    public sealed class PatrolState : SupervisorState {
        private int _index;
        private int _direction = 1;
        private float _wait;
        private bool _waiting;

        public PatrolState(SupervisorBrain brain) : base(brain) { }
        public override SupervisorStateKind Kind => SupervisorStateKind.Patrol;
        public override bool IsLookingAround => _waiting;

        public override void Enter() => Restart();

        public void Restart() {
            PatrolRoute route = Brain.Route;
            if (route == null || route.Count == 0) { Brain.GoTo(Brain.Idle); return; }

            Brain.SetSpeed(Brain.Settings.PatrolSpeed);
            _index = route.NearestIndex(Brain.transform.position);
            _waiting = false;
            WalkToCurrent();
        }

        private void WalkToCurrent() {
            PatrolRoute route = Brain.Route;
            for (int i = 0; i < route.Count; i++) {
                if (Brain.MoveTo(route.GetPoint(_index).position)) return;
                _index = route.NextIndex(_index, ref _direction);
            }
            Brain.GoTo(Brain.Idle);
        }

        public override void Tick(float dt) {
            PatrolRoute route = Brain.Route;
            if (route == null) return;
            Brain.SetSpeed(Brain.Settings.PatrolSpeed);

            if (_waiting) {
                _wait -= dt;
                if (_wait <= 0f) {
                    _index = route.NextIndex(_index, ref _direction);
                    _waiting = false;
                    WalkToCurrent();
                }
                return;
            }

            if (Brain.HasArrived()) {
                _waiting = true;
                _wait = route.WaitAt(_index);
                Brain.Stop();
            }
        }
    }

    /// <summary>Alert level: stops and looks toward something unusual, then carries on.</summary>
    public sealed class SuspiciousState : SupervisorState {
        private float _timer;

        public SuspiciousState(SupervisorBrain brain) : base(brain) { }
        public override SupervisorStateKind Kind => SupervisorStateKind.Suspicious;

        public override void Enter() {
            Brain.Stop();
            _timer = Brain.Settings.AlertLookSeconds;
        }

        public override void Tick(float dt) {
            Brain.FaceTowards(Brain.InvestigationPoint, Brain.Settings.TurnSpeed);
            _timer -= dt;
            if (_timer <= 0f) Brain.ReturnToDefault();
        }
    }

    /// <summary>Walks to the suspicious spot and looks around.</summary>
    public sealed class InvestigateState : SupervisorState {
        private bool _looking;
        private float _timer;
        private float _baseYaw;

        public InvestigateState(SupervisorBrain brain) : base(brain) { }
        public override SupervisorStateKind Kind => SupervisorStateKind.Investigate;
        public override bool IsLookingAround => _looking;

        public override void Enter() => Retarget();

        public void Retarget() {
            _looking = false;
            Brain.SetSpeed(Brain.Settings.InvestigateSpeed);
            if (!Brain.MoveTo(Brain.InvestigationPoint)) Brain.ReturnToDefault();
        }

        public override void Tick(float dt) {
            SupervisorSettings s = Brain.Settings;
            if (!_looking) {
                Brain.SetSpeed(s.InvestigateSpeed);
                if (Brain.HasArrived()) {
                    _looking = true;
                    _timer = s.InvestigateLookSeconds;
                    _baseYaw = Brain.transform.eulerAngles.y;
                    Brain.Stop();
                }
                return;
            }

            _timer -= dt;
            float elapsed = s.InvestigateLookSeconds - _timer;
            Brain.transform.rotation = Quaternion.Euler(0f, _baseYaw + Mathf.Sin(elapsed * 2f) * s.LookAroundDegrees, 0f);
            if (_timer <= 0f) Brain.ReturnToDefault();
        }
    }

    /// <summary>Searches random spots around the last known position for a while.</summary>
    public sealed class SearchState : SupervisorState {
        private float _timer;
        private float _pause;

        public SearchState(SupervisorBrain brain) : base(brain) { }
        public override SupervisorStateKind Kind => SupervisorStateKind.Search;
        public override bool IsLookingAround => _pause > 0f;
        public override bool BlocksSuspicionDecay => true;

        public override void Enter() {
            _timer = Brain.Settings.SearchSeconds;
            _pause = 0f;
            Brain.SetSpeed(Brain.Settings.SearchSpeed);
            PickPoint();
        }

        private void PickPoint() {
            for (int i = 0; i < 8; i++) {
                Vector2 r = Random.insideUnitCircle * Brain.Settings.SearchRadius;
                Vector3 p = Brain.SearchCenter + new Vector3(r.x, 0f, r.y);
                if (Brain.MoveTo(p)) return;
            }
            Brain.MoveTo(Brain.SearchCenter);
        }

        public override void Tick(float dt) {
            _timer -= dt;
            if (_timer <= 0f) { Brain.ReturnToDefault(); return; }
            Brain.SetSpeed(Brain.Settings.SearchSpeed);

            if (_pause > 0f) {
                _pause -= dt;
                Brain.transform.Rotate(0f, Brain.Settings.SearchTurnSpeed * dt, 0f);
                if (_pause <= 0f) PickPoint();
                return;
            }
            if (Brain.HasArrived()) {
                _pause = Brain.Settings.SearchPointPause;
                Brain.Stop();
            }
        }
    }

    /// <summary>Follows the player. Stops the player when close enough.</summary>
    public sealed class ChaseState : SupervisorState {
        private float _lostTime;
        private float _repath;
        private float _pause;

        public ChaseState(SupervisorBrain brain) : base(brain) { }
        public override SupervisorStateKind Kind => SupervisorStateKind.Chase;
        public override bool BlocksSuspicionDecay => true;

        public override void Enter() {
            _lostTime = 0f;
            _repath = 0f;
            _pause = Brain.Settings.SpottedPauseSeconds;
            if (_pause > 0f) Brain.Stop();
            Brain.SetSpeed(Brain.Settings.ChaseSpeed);
            if (Brain.Suspicion != null) Brain.Suspicion.RaiseToAtLeast(SuspicionLevel.Searching);
            Brain.NotifySpotted();
        }

        public override void Tick(float dt) {
            PlayerStealthTarget player = Brain.Player;
            SupervisorVision vision = Brain.Vision;
            if (player == null) { Brain.ReturnToDefault(); return; }

            Brain.SetSpeed(Brain.Settings.ChaseSpeed);

            Vector3 flat = player.Position - Brain.transform.position;
            flat.y = 0f;
            if (flat.magnitude <= Brain.Settings.CatchDistance && !player.IsHidden) {
                Brain.GoTo(Brain.Catch);
                return;
            }

            // The short 'spotted' moment: stops, turns to the player and reacts before running.
            if (_pause > 0f) {
                _pause -= dt;
                Brain.FaceTowards(player.Position, 480f);
                return;
            }

            if (vision.CanSeePlayer) {
                _lostTime = 0f;
                _repath -= dt;
                if (_repath <= 0f) {
                    _repath = Brain.Settings.ChaseRepathInterval;
                    Brain.MoveTo(player.Position, 15f);
                }
                return;
            }

            if (_lostTime <= 0f) Brain.MoveTo(vision.LastKnownPosition, 15f);
            _lostTime += dt;
            if (_lostTime >= Brain.Settings.LoseSightSeconds * Brain.LoseSightMultiplier) {
                Brain.SearchCenter = vision.LastKnownPosition;
                Brain.NotifyLostPlayer();
                Brain.GoTo(Brain.Search);
            }
        }
    }

    /// <summary>The supervisor stops, turns to the player and the caught sequence takes over.</summary>
    public sealed class CatchState : SupervisorState {
        public CatchState(SupervisorBrain brain) : base(brain) { }
        public override SupervisorStateKind Kind => SupervisorStateKind.Catch;
        public override bool BlocksSuspicionDecay => true;

        public override void Enter() {
            Brain.Stop();
            Brain.NotifyCaught();
        }

        public override void Tick(float dt) {
            if (Brain.Player != null) Brain.FaceTowards(Brain.Player.Position, 360f);
        }
    }
}
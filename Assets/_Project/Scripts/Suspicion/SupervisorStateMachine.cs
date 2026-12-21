using System;

namespace SchoolEscape.NPC {
    public enum SupervisorStateKind { Idle, Patrol, Suspicious, Investigate, Search, Chase, Catch }

    /// <summary>Base class of every supervisor behaviour. Each state is its own small class.</summary>
    public abstract class SupervisorState {
        protected readonly SupervisorBrain Brain;

        protected SupervisorState(SupervisorBrain brain) { Brain = brain; }

        public abstract SupervisorStateKind Kind { get; }
        /// <summary>While true, the player's suspicion cannot fall (e.g. while chasing).</summary>
        public virtual bool BlocksSuspicionDecay => false;
        /// <summary>True while the supervisor is standing still and looking around (used by the animator).</summary>
        public virtual bool IsLookingAround => false;

        public virtual void Enter() { }
        public virtual void Tick(float deltaTime) { }
        public virtual void Exit() { }
    }

    public sealed class SupervisorStateMachine {
        public SupervisorState Current { get; private set; }
        public event Action<SupervisorState, SupervisorState> Changed;

        public void ChangeState(SupervisorState next) {
            if (next == null || next == Current) return;
            SupervisorState previous = Current;
            previous?.Exit();
            Current = next;
            next.Enter();
            Changed?.Invoke(previous, next);
        }

        public void Tick(float deltaTime) => Current?.Tick(deltaTime);
    }
}
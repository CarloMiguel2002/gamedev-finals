namespace Showrunner.Player
{
    internal abstract class MovementState
    {
        protected readonly PlayerMovement m;
        protected MovementProfile P => m.Profile;

        protected MovementState(PlayerMovement movement) => m = movement;

        public abstract MovementStateId Id { get; }
        public virtual bool UsesPhysicsMove => true;

        public virtual bool CanEnter() => true;
        public virtual void Enter(MovementStateId from) { }
        public virtual void Exit(MovementStateId to) { }
        public abstract void Tick(float dt);
        public virtual void Reset() { }
    }
}

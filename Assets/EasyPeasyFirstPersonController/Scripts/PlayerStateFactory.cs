namespace EasyPeasyFirstPersonController
{
    public class PlayerStateFactory
    {
        FirstPersonController context;

        public PlayerStateFactory(FirstPersonController currentContext)
        {
            context = currentContext;
        }

        public PlayerBaseState Grounded() => new PlayerGroundedState(context, this);
        public PlayerBaseState Jumping() => new PlayerJumpingState(context, this);
        public PlayerBaseState Fall() => new PlayerFallState(context, this);
        public PlayerBaseState LedgeGrab() => new PlayerLedgeGrabState(context, this);
        public PlayerBaseState Hang() => new PlayerHangState(context, this);
        public PlayerBaseState Climb(UnityEngine.Vector3 target) => new PlayerClimbState(context, this, target);
    }
}
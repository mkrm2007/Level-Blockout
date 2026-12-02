namespace EasyPeasyFirstPersonController
{
    using UnityEngine;

    public class PlayerFallState : PlayerBaseState
    {
        public PlayerFallState(FirstPersonController currentContext, PlayerStateFactory playerStateFactory)
            : base(currentContext, playerStateFactory) { }

        public override void EnterState()
        {
            ctx.currentBobIntensity = 0;
            ctx.targetTilt = 0;
            ctx.RecordTakeoff();
        }

        public override void UpdateState()
        {
            ctx.targetFov = ctx.GetAirFov();

            ApplyGravity();
            ctx.ApplyAirMovement();
            CheckSwitchStates();
        }

        public override void ExitState() { }

        public override void CheckSwitchStates()
        {
            if (ctx.isGrounded && ctx.moveDirection.y <= 0)
            {
                SwitchState(factory.Grounded());
            }
            else if (ctx.jumpPressed && ctx.CanHang())
            {
                SwitchState(factory.Hang());
            }
            else if (ctx.CheckLedge(out _))
            {
                SwitchState(factory.LedgeGrab());
            }
        }

        private void ApplyGravity()
        {
            ctx.moveDirection.y -= ctx.gravity * Time.deltaTime;
            ctx.characterController.Move(new Vector3(0, ctx.moveDirection.y, 0) * Time.deltaTime);
        }
    }
}
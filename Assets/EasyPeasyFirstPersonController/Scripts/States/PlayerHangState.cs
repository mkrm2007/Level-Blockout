namespace EasyPeasyFirstPersonController
{
    using UnityEngine;

    /// <summary>
    /// Entered from the air by pressing Jump while touching a collider on hangLayer.
    /// The player's position is frozen; mouse look keeps working (handled by FirstPersonController).
    /// Press Jump while looking at the surface to climb up onto it (if there's room), otherwise Jump
    /// jumps off in the look direction. Drop (Ctrl / C) lets go.
    /// </summary>
    public class PlayerHangState : PlayerBaseState
    {
        private float hangTimer;

        public PlayerHangState(FirstPersonController currentContext, PlayerStateFactory playerStateFactory)
            : base(currentContext, playerStateFactory) { }

        public override void EnterState()
        {
            // Kill all momentum so we lock in place
            ctx.moveDirection = Vector3.zero;
            ctx.currentVelocity = Vector3.zero;

            ctx.currentBobIntensity = 0;
            ctx.targetFov = ctx.normalFov;
            hangTimer = 0;
        }

        public override void UpdateState()
        {
            hangTimer += Time.deltaTime;

            if (ctx.useClimbTilt)
            {
                // Small impact dip on grab, then a subtle idle sway
                float impact = Mathf.Exp(-hangTimer * 10f);
                float wobble = Mathf.Sin(hangTimer * 2f) * 0.03f;

                ctx.targetCameraY = ctx.standingCameraHeight - (impact * 0.2f) + wobble;
                ctx.targetTilt = Mathf.Sin(hangTimer * 1.5f) * 0.8f;
                ctx.targetFov = ctx.normalFov + (impact * 3f);
            }
            else
            {
                ctx.targetCameraY = ctx.standingCameraHeight;
                ctx.targetTilt = 0;
            }

            // No CharacterController.Move here: position stays locked.
            CheckSwitchStates();
        }

        public override void ExitState()
        {
            ctx.targetTilt = 0;
            ctx.targetFov = ctx.normalFov;
            ctx.currentHangCooldown = ctx.hangRegrabCooldown;
        }

        public override void CheckSwitchStates()
        {
            if (ctx.jumpPressed)
            {
                var climb = ctx.EvaluateHangClimb(out Vector3 climbTarget);

                if (climb == FirstPersonController.HangClimbResult.CanClimb)
                {
                    // Facing the surface with room on top: climb up
                    SwitchState(factory.Climb(climbTarget));
                    return;
                }

                if (climb == FirstPersonController.HangClimbResult.Blocked && ctx.hangHopUpWhenBlocked)
                {
                    // Facing it but can't climb yet: hop straight up (no push into the wall) so you can re-grab higher
                    ctx.currentVelocity = Vector3.zero;
                }
                else
                {
                    // Looking away: jump off toward where the player is looking (horizontally)
                    Vector3 lookDir = ctx.transform.forward;
                    lookDir.y = 0;
                    lookDir.Normalize();
                    ctx.currentVelocity = lookDir * ctx.hangJumpForwardSpeed;
                }

                ctx.nextJumpHeightMultiplier = ctx.hangJumpHeightMultiplier;
                SwitchState(factory.Jumping());
            }
            else if (ctx.input.drop)
            {
                ctx.moveDirection.y = 0;
                SwitchState(factory.Fall());
            }
        }
    }
}

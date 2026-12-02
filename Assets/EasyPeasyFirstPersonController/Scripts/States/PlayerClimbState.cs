namespace EasyPeasyFirstPersonController
{
    using UnityEngine;

    /// <summary>
    /// Smoothly pulls the player up onto a surface (used when pressing Jump while hanging and facing the surface).
    /// Timing and feel use the "Ledge Settings" values: climbDuration, climbHeightArc, climbTiltAmount.
    /// </summary>
    public class PlayerClimbState : PlayerBaseState
    {
        private readonly Vector3 targetPosition;
        private Vector3 startPosition;
        private float climbTimer;

        public PlayerClimbState(FirstPersonController currentContext, PlayerStateFactory playerStateFactory, Vector3 target)
            : base(currentContext, playerStateFactory)
        {
            targetPosition = target;
        }

        public override void EnterState()
        {
            startPosition = ctx.transform.position;
            climbTimer = 0;
            ctx.moveDirection = Vector3.zero;
            ctx.currentVelocity = Vector3.zero;
            ctx.currentBobIntensity = 0;

            // Move the transform directly during the climb so the controller doesn't snag on the edge
            ctx.characterController.enabled = false;
        }

        public override void UpdateState()
        {
            climbTimer += Time.deltaTime;
            float linearT = Mathf.Clamp01(climbTimer / Mathf.Max(ctx.climbDuration, 0.01f));

            // SmootherStep easing
            float easedT = linearT * linearT * linearT * (linearT * (6f * linearT - 15f) + 10f);
            float arc = Mathf.Sin(linearT * Mathf.PI);

            // Rise first, then move forward over the edge
            float verticalT = Mathf.Clamp01(easedT * 1.5f);
            Vector3 horizontal = Vector3.Lerp(
                new Vector3(startPosition.x, 0, startPosition.z),
                new Vector3(targetPosition.x, 0, targetPosition.z),
                easedT);
            float height = Mathf.Lerp(startPosition.y, targetPosition.y, verticalT) + arc * ctx.climbHeightArc;

            ctx.transform.position = new Vector3(horizontal.x, height, horizontal.z);

            if (ctx.useClimbTilt)
            {
                ctx.targetTilt = arc * ctx.climbTiltAmount;
                ctx.targetCameraY = ctx.standingCameraHeight + arc * 0.15f;
            }

            CheckSwitchStates();
        }

        public override void ExitState()
        {
            if (!ctx.characterController.enabled)
                ctx.characterController.enabled = true;
            ctx.targetTilt = 0;
            ctx.targetCameraY = ctx.standingCameraHeight;
        }

        public override void CheckSwitchStates()
        {
            if (climbTimer >= ctx.climbDuration)
            {
                ctx.transform.position = targetPosition;
                SwitchState(factory.Grounded());
            }
        }
    }
}

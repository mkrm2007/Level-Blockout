namespace EasyPeasyFirstPersonController
{
    using UnityEngine;

    public partial class FirstPersonController : MonoBehaviour
    {
        [Header("Settings")]
        public float walkSpeed = 3f;
        public float sprintSpeed = 5f;
        public float jumpSpeed = 4f;
        public float gravity = 9.81f;
        public float mouseSensitivity = 2f;
        public float strafeTiltAmount = 2f;

        [Header("Movement Polish")]
        public float groundAcceleration = 50f;
        public float groundDeceleration = 60f;
        [HideInInspector] public Vector3 currentVelocity;

        [Header("Air Control")]
        [Tooltip("How fast you can change speed/direction in the air (m/s per second). Lower = more committed, floaty jumps.")]
        public float airAcceleration = 5f;
        [Tooltip("How fast you slow down in the air when not pressing any movement keys. 0 = keep all momentum.")]
        public float airDeceleration = 5f;
        [Tooltip("Holding Sprint in the air keeps sprint speed. Off = air speed drifts back to walk speed after a sprint-jump.")]
        public bool sprintInAir = true;
        [Tooltip("Air strafing: changing input direction doesn't brake you, so you don't lose speed. See Air Strafe Style.")]
        public bool airStrafing = false;
        public enum AirStrafeStyle { Classic, Redirect }
        [Tooltip("Classic = Quake/Source style: side keys add sideways control on top of your momentum; hold A/D while turning the mouse the same way to curve and gain speed.\nRedirect = your whole velocity turns toward the pressed direction (pressing D alone swings you sideways).")]
        public AirStrafeStyle airStrafeStyle = AirStrafeStyle.Classic;
        [Tooltip("Classic style: how hard input pushes you in the air. Higher = snappier strafes and faster speed gain from mouse turning.")]
        public float airStrafeAcceleration = 12f;
        [Tooltip("Classic style: max speed you can add in the direction you're pressing (keeps your momentum intact; low values like 0.5-1 give classic strafe-jumping).")]
        public float airStrafeSpeedCap = 1f;
        [Tooltip("Redirect style: how fast your velocity turns toward the input direction (degrees per second).")]
        public float airStrafeTurnSpeed = 360f;
        [Tooltip("Maximum horizontal speed in the air. 0 = no limit.")]
        public float maxAirSpeed = 0f;
        [Tooltip("Never slow below the horizontal speed you left the ground/hang with (until you land). Off = air speed drifts toward your input speed.")]
        public bool keepTakeoffMomentum = true;
        [Tooltip("In the air, FOV widens with horizontal speed (normal FOV at walk speed, sprint FOV at sprint speed).")]
        public bool speedBasedAirFov = true;
        // Horizontal speed at the moment of leaving the ground / hang point
        [HideInInspector] public float airTakeoffSpeed;
        // Set by a state before switching to Jumping to scale that one jump's height (e.g. hang jumps)
        [HideInInspector] public float nextJumpHeightMultiplier = 1f;

        [Header("References")]
        public Transform playerCamera;
        public Transform cameraParent;
        public Transform groundCheck;
        public LayerMask groundMask;

        [HideInInspector] public CharacterController characterController;
        [HideInInspector] public IInputManager input;
        [HideInInspector] public Vector3 moveDirection;
        [HideInInspector] public bool isGrounded;

        private PlayerBaseState currentState;
        private PlayerStateFactory states;
        private float xRotation = 0f;
        [Tooltip("Mouse look is ignored for this long after the game starts or the window regains focus (prevents a camera jump).")]
        public float lookStartDelay = 0.15f;
        private float lookIgnoreTimer;
        private float currentTilt;
        private float tiltVelocity;

        public PlayerBaseState CurrentState { get => currentState; set => currentState = value; }

        [Header("Visual Settings")]
        public float normalFov = 60f;
        public float sprintFov = 75f;
        public float fovChangeSpeed = 8f;
        public float bobAmount = 0.03f;
        public float bobSpeed = 12f;
        public float recoilReturnSpeed = 5f;

        [HideInInspector] public Camera cam;
        [HideInInspector] public float targetFov;
        [HideInInspector] public float currentBobIntensity;
        [HideInInspector] public float currentBobSpeed;
        [HideInInspector] public float targetTilt;

        private float bobTimer;
        private float fovVelocity;
        private float originalCamY;

        [HideInInspector] public float cameraShakeTimer;
        [HideInInspector] public float cameraShakeIntensity;

        [Header("Height Settings")]
        public float standingCameraHeight = 1.75f;
        [HideInInspector] public float targetCameraY;

        [Header("Ledge Settings")]
        public LayerMask ledgeLayer;
        public float ledgeDetectionDistance = 1f;
        public float climbDuration = 0.6f;
        public float climbHeightArc = 0.4f;
        public float climbTiltAmount = -7f;

        [HideInInspector] public float currentLedgeCooldown;

        [Header("Hang Settings")]
        [Tooltip("Objects on these layers can be grabbed mid-air by pressing Jump while touching them.")]
        public LayerMask hangLayer;
        [Tooltip("Extra distance beyond the CharacterController's radius that still counts as touching a hang surface.")]
        public float hangDetectionPadding = 0.15f;
        [Tooltip("Horizontal launch speed in the look direction when jumping off a hang point (sprint speed is 5 by default).")]
        public float hangJumpForwardSpeed = 6f;
        [Tooltip("Jump height multiplier when jumping off a hang point (1 = same as a normal jump).")]
        public float hangJumpHeightMultiplier = 1.15f;
        [Tooltip("Time after letting go before you can grab again.")]
        public float hangRegrabCooldown = 0.3f;
        [Tooltip("When pressing Jump while hanging, you climb up instead of jumping if you're looking within this many degrees of the surface.")]
        [Range(0f, 180f)] public float hangClimbFacingAngle = 60f;
        [Tooltip("How far above the top of your head the surface's top edge can be and still be climbable.")]
        public float hangClimbMaxHeight = 2f;
        [Tooltip("If you're facing the surface but can't climb it (too tall / no room on top), Jump hops straight up so you can grab again higher, instead of jumping off.")]
        public bool hangHopUpWhenBlocked = true;
        [Tooltip("Log to the Console why a climb attempt failed.")]
        public bool debugHangClimb = false;
        [HideInInspector] public float currentHangCooldown;

        // True only on the frame Jump was pressed (input.jump is "held")
        [HideInInspector] public bool jumpPressed;
        private bool jumpHeldLastFrame;

        [Header("Visual Preferences")]
        public bool useFovKick = true;
        public bool useHeadBob = true;
        public bool useCameraTilt = true;
        public bool useClimbTilt = true;

        [Header("Debug")]
        public bool currentStateDebug = true;

        void OnGUI()
        {
            if (currentState != null && Application.isEditor && currentStateDebug)
                GUILayout.Label("Current State: " + currentState.GetType().Name);
        }

        private void Awake()
        {
            cam = playerCamera.GetComponent<Camera>();
            EnsureSingleAudioListener();

            // Start looking up/down at whatever X rotation the camera was given in the editor
            float startPitch = playerCamera.localEulerAngles.x;
            if (startPitch > 180f) startPitch -= 360f;
            xRotation = Mathf.Clamp(startPitch, -90f, 90f);
            lookIgnoreTimer = lookStartDelay;
            targetFov = normalFov;
            targetCameraY = standingCameraHeight;
            originalCamY = standingCameraHeight;

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            characterController = GetComponent<CharacterController>();
            input = GetComponent<IInputManager>();
            states = new PlayerStateFactory(this);

            currentState = states.Grounded();
            currentState.EnterState();
        }

        /// <summary>
        /// Makes the player camera's AudioListener the only enabled one in the scene
        /// (adds one if missing, disables every other listener, e.g. a leftover Main Camera).
        /// </summary>
        private void EnsureSingleAudioListener()
        {
            AudioListener own = playerCamera.GetComponent<AudioListener>();
            if (own == null)
                own = playerCamera.gameObject.AddComponent<AudioListener>();
            own.enabled = true;

            foreach (AudioListener listener in FindObjectsByType<AudioListener>(FindObjectsInactive.Include))
            {
                if (listener != own && listener.enabled)
                {
                    listener.enabled = false;
                    Debug.Log($"[FirstPersonController] Disabled extra AudioListener on '{listener.gameObject.name}'.", listener);
                }
            }
        }

        private void Update()
        {
            if (currentLedgeCooldown > 0)
                currentLedgeCooldown -= Time.deltaTime;
            if (currentHangCooldown > 0)
                currentHangCooldown -= Time.deltaTime;

            bool jumpHeld = input.jump;
            jumpPressed = jumpHeld && !jumpHeldLastFrame;
            jumpHeldLastFrame = jumpHeld;

            isGrounded = characterController.isGrounded || Physics.CheckSphere(groundCheck.position, characterController.radius * 0.9f, groundMask, QueryTriggerInteraction.Ignore);

            currentState.UpdateState();
            HandleRotation();
            UpdateVisuals();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            // Same mouse jump can happen when clicking back into the Game view
            if (hasFocus) lookIgnoreTimer = lookStartDelay;
        }

        private void HandleRotation()
        {
            float mouseX = input.lookInput.x * mouseSensitivity;
            float mouseY = input.lookInput.y * mouseSensitivity;

            // Ignore the mouse "jump" that happens when the cursor locks / the Game view gains focus,
            // so the starting rotation set in the editor is kept
            if (lookIgnoreTimer > 0f || !Application.isFocused || Cursor.lockState != CursorLockMode.Locked)
            {
                lookIgnoreTimer -= Time.unscaledDeltaTime;
                mouseX = 0f;
                mouseY = 0f;
            }

            transform.Rotate(Vector3.up * mouseX);

            xRotation -= mouseY;
            xRotation = Mathf.Clamp(xRotation, -90f, 90f);

            float strafeTilt = useCameraTilt ? (-input.moveInput.x * strafeTiltAmount) : 0;
            float combinedTargetTilt = (useCameraTilt ? targetTilt : 0) + strafeTilt;

            currentTilt = Mathf.SmoothDamp(currentTilt, combinedTargetTilt, ref tiltVelocity, 0.1f);
            playerCamera.localRotation = Quaternion.Euler(xRotation, 0, currentTilt);
        }

        public void UpdateVisuals()
        {
            if (!useFovKick)
            {
                targetFov = normalFov;
            }
            cam.fieldOfView = Mathf.SmoothDamp(cam.fieldOfView, targetFov, ref fovVelocity, 1f / fovChangeSpeed);

            // Smoothly track the base camera height independent of headbob
            originalCamY = Mathf.Lerp(originalCamY, targetCameraY, Time.deltaTime * 8f);

            float targetBobOffset = 0f;
            if (useHeadBob && characterController.velocity.magnitude > 0.1f && isGrounded)
            {
                bobTimer += Time.deltaTime * currentBobSpeed;
                targetBobOffset = Mathf.Sin(bobTimer) * currentBobIntensity;
            }
            else
            {
                // Smoothly reset timer to prevent snapping when starting to walk again
                bobTimer = Mathf.Lerp(bobTimer, 0, Time.deltaTime * 10f);
            }

            // Smoothly transition the actual camera Y to include the bob offset
            float desiredY = originalCamY + targetBobOffset;
            
            // Apply Camera Shake (Realistic Directional Impact)
            if (cameraShakeTimer > 0)
            {
                cameraShakeTimer -= Time.deltaTime;
                
                float normalizedTime = cameraShakeTimer / 0.4f; 
                float shakeFactor = normalizedTime * normalizedTime * normalizedTime; 
                
                // 1. Sharp dip downwards based on frontal impact
                float frontalImpact = Mathf.Abs(cameraShakeDirection.z) + 0.5f;
                float dipY = -cameraShakeIntensity * shakeFactor * frontalImpact;
                
                // 2. Sharp rotational roll towards the impact side
                float sideImpact = cameraShakeDirection.x;
                float dipTilt = (cameraShakeIntensity * 15f) * sideImpact * shakeFactor;
                
                // If it's purely a frontal crash with no side impact, add a slight random tilt
                if (Mathf.Abs(sideImpact) < 0.1f) 
                    dipTilt = (cameraShakeIntensity * 5f) * shakeFactor * (Mathf.PerlinNoise(Time.time, 0) > 0.5f ? 1 : -1);
                
                // 3. Organic rattle (much lighter now)
                float rattle = (Mathf.PerlinNoise(Time.time * 30f, 0f) - 0.5f) * (cameraShakeIntensity * 0.2f) * shakeFactor;

                desiredY += dipY + rattle;
                currentTilt += dipTilt + (rattle * 5f); 
            }

            float smoothedY = Mathf.Lerp(cameraParent.localPosition.y, desiredY, Time.deltaTime * 15f);

            cameraParent.localPosition = new Vector3(cameraParent.localPosition.x, smoothedY, cameraParent.localPosition.z);
        }

        [HideInInspector] public Vector3 cameraShakeDirection;
        public void TriggerCameraShake(float intensity, float duration, Vector3 direction = default)
        {
            cameraShakeIntensity = intensity;
            cameraShakeTimer = duration;
            cameraShakeDirection = direction.normalized;
        }

        public bool CheckLedge(out Vector3 climbPosition)
        {
            climbPosition = Vector3.zero;
            if (currentLedgeCooldown > 0) return false;

            RaycastHit wallHit;
            Vector3 wallOrigin = transform.position + Vector3.up * 1.5f;

            if (Physics.Raycast(wallOrigin, transform.forward, out wallHit, ledgeDetectionDistance, ledgeLayer, QueryTriggerInteraction.Ignore))
            {
                Vector3 ledgeOrigin = wallOrigin + Vector3.up * 0.6f + transform.forward * 0.2f;
                RaycastHit ledgeHit;

                if (!Physics.Raycast(ledgeOrigin, transform.forward, 0.5f, groundMask))
                {
                    if (Physics.Raycast(ledgeOrigin + transform.forward * 0.4f, Vector3.down, out ledgeHit, 1f, groundMask))
                    {
                        climbPosition = ledgeHit.point + Vector3.up * 1f;
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// True if the player's capsule is touching (or within hangDetectionPadding of) a collider on hangLayer.
        /// Works with both solid colliders and trigger volumes.
        /// </summary>
        public bool CanHang()
        {
            if (currentHangCooldown > 0) return false;
            return TryGetHangContact(out _);
        }

        /// <summary>
        /// Finds the closest point on any hang-layer collider the player is touching.
        /// </summary>
        public bool TryGetHangContact(out Vector3 contactPoint) => TryGetHangContact(out contactPoint, out _);

        public bool TryGetHangContact(out Vector3 contactPoint, out Collider contactCollider)
        {
            contactPoint = Vector3.zero;
            contactCollider = null;
            if (hangLayer.value == 0) return false;

            float radius = characterController.radius + characterController.skinWidth + hangDetectionPadding;
            Vector3 center = transform.TransformPoint(characterController.center);
            float halfSegment = Mathf.Max(characterController.height * 0.5f - characterController.radius, 0f);

            Collider[] hits = Physics.OverlapCapsule(center + Vector3.up * halfSegment, center - Vector3.up * halfSegment,
                radius, hangLayer, QueryTriggerInteraction.Collide);

            float bestDist = float.MaxValue;
            foreach (Collider hit in hits)
            {
                // ClosestPoint doesn't support non-convex MeshColliders, fall back to bounds for those
                bool supportsClosestPoint = !(hit is MeshCollider mesh && !mesh.convex);
                Vector3 point = supportsClosestPoint ? hit.ClosestPoint(center) : hit.ClosestPointOnBounds(center);

                float dist = (point - center).sqrMagnitude;
                if (dist < bestDist)
                {
                    bestDist = dist;
                    contactPoint = point;
                    contactCollider = hit;
                }
            }
            return hits.Length > 0;
        }

        public enum HangClimbResult { NotFacing, CanClimb, Blocked }

        /// <summary>
        /// While hanging: works out whether pressing Jump should climb onto the hang surface.
        /// NotFacing = looking away from the surface. Blocked = facing it but it's too tall or there's no room on top.
        /// </summary>
        public HangClimbResult EvaluateHangClimb(out Vector3 climbTarget)
        {
            climbTarget = Vector3.zero;
            if (!TryGetHangContact(out Vector3 contact, out Collider surface))
                return LogClimb(HangClimbResult.NotFacing, "not touching a hang surface");

            Vector3 facing = transform.forward;
            facing.y = 0;
            facing.Normalize();

            Vector3 toSurface = contact - transform.position;
            toSurface.y = 0;
            // Contact is (almost) straight above/below us, e.g. hanging under a beam: just use the look direction
            if (toSurface.sqrMagnitude < 0.01f) toSurface = facing;
            toSurface.Normalize();

            if (Vector3.Angle(facing, toSurface) > hangClimbFacingAngle)
                return LogClimb(HangClimbResult.NotFacing, $"looking {Vector3.Angle(facing, toSurface):0}° away from the surface (limit {hangClimbFacingAngle}°)");

            LayerMask solid = groundMask | hangLayer;
            float radius = characterController.radius;
            float bottomOffset = characterController.center.y - characterController.height * 0.5f;
            float feetY = transform.position.y + bottomOffset;
            float headY = feetY + characterController.height;

            // Start the downward search just above the top of the object we're holding (or the reach limit)
            // (bounds can be much taller than the actual edge on big meshes, so it's only used to cap the search)
            float surfaceTop = surface.bounds.max.y;
            float maxY = headY + hangClimbMaxHeight;
            float startY = Mathf.Max(Mathf.Min(surfaceTop, maxY), headY) + 0.2f;
            float rayLength = startY - (feetY - 0.1f);
            float halfSegment = Mathf.Max(characterController.height * 0.5f - radius, 0f);

            // Try a few spots past the edge: far first (safer footing), then closer (thin beams/ledges)
            float[] distances = { radius + 0.15f, radius * 0.6f, 0.1f };
            string lastReason = "no top surface found";

            foreach (float d in distances)
            {
                Vector3 origin = new Vector3(contact.x, startY, contact.z) + toSurface * d;
                if (!Physics.Raycast(origin, Vector3.down, out RaycastHit top, rayLength, solid, QueryTriggerInteraction.Ignore))
                {
                    lastReason = "no top surface found past the edge";
                    continue;
                }
                if (Vector3.Angle(top.normal, Vector3.up) > characterController.slopeLimit)
                {
                    lastReason = $"top is too steep ({Vector3.Angle(top.normal, Vector3.up):0}°)";
                    continue;
                }

                Vector3 target = top.point + Vector3.up * (characterController.skinWidth - bottomOffset);

                // Make sure the player actually fits standing up there
                Vector3 standCenter = target + transform.rotation * characterController.center + Vector3.up * 0.05f;
                if (Physics.CheckCapsule(standCenter + Vector3.up * halfSegment, standCenter - Vector3.up * halfSegment,
                    radius * 0.95f, solid, QueryTriggerInteraction.Ignore))
                {
                    lastReason = "not enough room to stand on top";
                    continue;
                }

                climbTarget = target;
                return LogClimb(HangClimbResult.CanClimb, null);
            }

            if (surfaceTop > maxY)
                lastReason += $" (top of '{surface.name}' may be out of reach: {surfaceTop - headY:0.00}m above your head, limit {hangClimbMaxHeight}m)";
            return LogClimb(HangClimbResult.Blocked, lastReason);
        }

        private HangClimbResult LogClimb(HangClimbResult result, string reason)
        {
            if (debugHangClimb && result != HangClimbResult.CanClimb)
                Debug.Log($"[Hang] Can't climb ({result}): {reason}", this);
            return result;
        }

        /// <summary>True if the player is holding sprint and moving forward, and sprint is allowed in the air.</summary>
        public bool IsAirSprinting() => sprintInAir && input.sprint && input.moveInput.y > 0;

        /// <summary>Call when leaving the ground / a hang point: remembers the takeoff speed for keepTakeoffMomentum.</summary>
        public void RecordTakeoff()
        {
            Vector3 flat = currentVelocity;
            flat.y = 0;
            airTakeoffSpeed = flat.magnitude;
        }

        /// <summary>FOV to use while airborne.</summary>
        public float GetAirFov()
        {
            if (!speedBasedAirFov)
                return IsAirSprinting() ? sprintFov : normalFov;

            Vector3 flat = currentVelocity;
            flat.y = 0;
            float t = Mathf.InverseLerp(walkSpeed, sprintSpeed, flat.magnitude);
            return Mathf.Lerp(normalFov, sprintFov, t);
        }

        /// <summary>
        /// Shared horizontal air movement for the Jumping and Fall states. Behaviour is set in the "Air Control" section.
        /// </summary>
        public void ApplyAirMovement()
        {
            float dt = Time.deltaTime;
            Vector3 velocity = currentVelocity;
            velocity.y = 0;

            Vector2 move = input.moveInput;
            Vector3 wish = Vector3.ClampMagnitude(transform.right * move.x + transform.forward * move.y, 1f);
            float wishSpeed = (IsAirSprinting() ? sprintSpeed : walkSpeed) * wish.magnitude;
            float momentumFloor = keepTakeoffMomentum ? airTakeoffSpeed : 0f;

            // Steering never drags you below your takeoff speed
            if (keepTakeoffMomentum)
                wishSpeed = Mathf.Max(wishSpeed, momentumFloor * wish.magnitude);

            if (wish.sqrMagnitude > 0.0001f)
            {
                Vector3 wishDir = wish.normalized;

                if (airStrafing && airStrafeStyle == AirStrafeStyle.Classic)
                {
                    // Quake/Source air acceleration: only add speed along wishDir up to a small cap.
                    // Your existing momentum is untouched, so A/D steer instead of swinging you sideways,
                    // and turning the mouse while holding a strafe key keeps adding speed.
                    float currentAlongWish = Vector3.Dot(velocity, wishDir);
                    float addSpeed = airStrafeSpeedCap - currentAlongWish;
                    if (addSpeed > 0f)
                    {
                        float accelSpeed = Mathf.Min(airStrafeAcceleration * Mathf.Max(wishSpeed, walkSpeed) * dt, addSpeed);
                        velocity += wishDir * accelSpeed;
                    }
                }
                else if (airStrafing)
                {
                    // Turn the velocity toward the input direction without braking
                    float speed = velocity.magnitude;
                    Vector3 dir = speed > 0.01f ? velocity / speed : wishDir;
                    dir = Vector3.RotateTowards(dir, wishDir, airStrafeTurnSpeed * Mathf.Deg2Rad * dt, 0f);

                    // Can speed up to wishSpeed, but never slows down from steering
                    if (speed < wishSpeed)
                        speed = Mathf.MoveTowards(speed, wishSpeed, airAcceleration * dt);

                    velocity = dir * speed;
                }
                else
                {
                    velocity = Vector3.MoveTowards(velocity, wishDir * wishSpeed, airAcceleration * dt);
                }
            }
            else
            {
                // No input: slow down, but not below takeoff speed (keeps the direction you're flying in)
                float speed = velocity.magnitude;
                if (speed > momentumFloor)
                {
                    float newSpeed = Mathf.Max(Mathf.MoveTowards(speed, 0f, airDeceleration * dt), momentumFloor);
                    velocity = speed > 0.0001f ? velocity * (newSpeed / speed) : Vector3.zero;
                }
            }

            if (maxAirSpeed > 0f)
                velocity = Vector3.ClampMagnitude(velocity, maxAirSpeed);

            currentVelocity = velocity;
            characterController.Move(velocity * dt);
        }
    }
}
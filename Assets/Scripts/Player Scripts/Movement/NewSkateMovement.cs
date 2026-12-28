using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class NewSkateMovement : MonoBehaviour
{
    [Header("Speed & Movement")]
    public float maxSpeed = 20f;
    [SerializeField] private float minSpeed = 2f;
    [SerializeField] private float groundDrag = 1f;
    [SerializeField] private float airDrag = 0.2f;
    [SerializeField] private float stopThreshold = 0.1f;

    [Header("Braking, Fast Fall & Free Look")]
    public bool stop;
    public bool isFastFalling;
    public bool isFreeLooking;
    [SerializeField] private float brakeForce = 20f;
    [SerializeField] private float fastFallForce = 35f;

    [Header("Over-Speed Handling")]
    [Tooltip("Fuerza con la que el patín intenta frenar hasta maxSpeed si vas demasiado rápido")]
    [SerializeField] private float overSpeedDrag = 10f;

    [Header("Steering & Charging (Clic Izquierdo)")]
    [Tooltip("Qué tan rápido gira el patín hacia la cámara de forma constante")]
    [SerializeField] private float steerSharpness = 8f;
    [SerializeField] private float maxChargeTime = 1.5f;
    [SerializeField] private float minImpulse = 5f;
    [SerializeField] private float maxImpulse = 20f;
    [Range(0f, 1f)]
    [SerializeField] private float airChargeMultiplier = 0.45f;

    [Header("Jumping (Clic Derecho)")]
    [SerializeField] private float jumpForce = 5f;

    [Header("Auto-Step (Bordes y Cordones)")]
    [SerializeField] private float maxStepHeight = 0.4f;
    [SerializeField] private float stepCheckDistance = 0.7f;
    [SerializeField] private float stepSmooth = 8f;

    [Header("Rampas Verticales y Level Out")]
    [SerializeField] private float rampMinAngle = 25f;
    [SerializeField] private float rampVerticalAssist = 6f;
    [SerializeField] private float rampForwardExitForce = 10f;
    [SerializeField] private float maxRampLaunchSpeed = 14f;
    [SerializeField] private float rampInwardNudge = 2.5f;
    [SerializeField] private float rampLaunchCooldown = 0.4f;

    [Header("Landing VFX")]
    [SerializeField] private ParticleSystem hardLandingParticles;
    [SerializeField] private float hardLandingThreshold = 12f;

    [Header("State (For External Scripts)")]
    public bool isSkating;
    public bool IsCharging => isCharging;
    public bool isFrozen;

    [Header("References")]
    [SerializeField] private Animator armAnimator;
    [SerializeField] private CameraMove cameraController;
    [SerializeField] private Original_PlayerGrind playerGrind;
    private WallSkate wallSkate;
    [SerializeField] private SoundController soundController;

    [Header("Cheats")]
    public bool isNoClip = false;
    [SerializeField] private float noClipSpeed = 15f;

    public float currentSpeed
    {
        get
        {
            Vector3 flatVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            return flatVel.magnitude;
        }
    }

    private Rigidbody rb;
    private Collider playerCollider;

    private float chargeStartTime;
    private bool isCharging;
    private bool hasUsedAirCharge;

    private bool wasOnRamp;
    private bool isInRampAir;
    private Vector3 lastRampInwardDir;
    private float rampLaunchCooldownTimer;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        playerCollider = GetComponent<Collider>();
        wallSkate = GetComponent<WallSkate>();
        if (playerGrind == null) playerGrind = GetComponent<Original_PlayerGrind>();
    }

    private void Update()
    {
        if (!isFrozen)
        {
            UpdatePlayerRotation();
            HandleNoClip();
        }
        UpdateArmAnimations();
    }

    private void FixedUpdate()
    {
        if (isFrozen || isNoClip) return;

        if (wallSkate != null && wallSkate.isWallSkating) return;

        if (playerGrind != null)
        {
            if (playerGrind.onRail) return;
            playerGrind.grindSpeed = currentSpeed;
        }

        bool grounded = CheckGround(out RaycastHit groundHit);

        if (grounded)
        {
            hasUsedAirCharge = false;
            if (!wasOnRamp) isInRampAir = false;
        }

        HandleRampLogic(grounded, groundHit);
        // HandleAutoStep(grounded);
        UpdateDrag(grounded);
        ApplyBraking(grounded);
        ApplyFastFall(grounded);
        HandleSteering(grounded);
        LimitSpeed();
        FreezeIfTooSlow(grounded);
    }

    private void UpdateArmAnimations()
    {
        if (armAnimator == null) return;

        if (playerGrind != null && playerGrind.onRail)
        {
            armAnimator.SetBool("isGrounded", true);
            armAnimator.SetBool("isPushing", false);
            armAnimator.SetBool("isSkating", true);
            return;
        }

        bool isMoving = currentSpeed > 0.1f;
        bool grounded = IsGrounded();

        armAnimator.SetBool("isGrounded", grounded);

        if (isCharging && grounded)
        {
            armAnimator.SetBool("isPushing", true);
            armAnimator.SetBool("isSkating", false);
        }
        else if (isMoving && grounded)
        {
            armAnimator.SetBool("isPushing", false);
            armAnimator.SetBool("isSkating", true);
        }
        else
        {
            armAnimator.SetBool("isPushing", false);
            armAnimator.SetBool("isSkating", false);
        }
    }

    private bool IsGrounded()
    {
        return Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, 1.2f);
    }

    private bool CheckGround(out RaycastHit hit)
    {
        float rayDistance = wasOnRamp ? 1.8f : 1.2f;
        return Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, out hit, rayDistance);
    }

    private void HandleRampLogic(bool grounded, RaycastHit groundHit)
    {
        if (rampLaunchCooldownTimer > 0f)
        {
            rampLaunchCooldownTimer -= Time.fixedDeltaTime;
        }

        if (grounded)
        {
            float slopeAngle = Vector3.Angle(groundHit.normal, Vector3.up);

            if (groundHit.collider.CompareTag("VertRamp") && slopeAngle >= rampMinAngle && slopeAngle < 85f)
            {
                wasOnRamp = true;
                isInRampAir = false;

                lastRampInwardDir = new Vector3(groundHit.normal.x, 0f, groundHit.normal.z).normalized;
                Vector3 rampUpHorizontal = -lastRampInwardDir;

                Vector3 flatVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
                float alignedSpeed = Vector3.Dot(flatVel, rampUpHorizontal);
                Vector3 snappedFlatVel = rampUpHorizontal * alignedSpeed;
                rb.linearVelocity = new Vector3(snappedFlatVel.x, rb.linearVelocity.y, snappedFlatVel.z);

                rb.AddForce(-groundHit.normal * 30f, ForceMode.Acceleration);
            }
            else
            {
                wasOnRamp = false;
            }
        }
        else
        {
            if (wasOnRamp && rampLaunchCooldownTimer <= 0f)
            {
                wasOnRamp = false;
                rampLaunchCooldownTimer = rampLaunchCooldown;

                if (rb.linearVelocity.y > 0.5f)
                {
                    isInRampAir = true;
                    float launchY = Mathf.Min(rb.linearVelocity.y + rampVerticalAssist, maxRampLaunchSpeed);
                    Vector3 inwardVel = lastRampInwardDir * rampInwardNudge;
                    rb.linearVelocity = new Vector3(inwardVel.x, launchY, inwardVel.z);
                }
            }
        }
    }

    private void HandleAutoStep(bool grounded)
    {
        if (!grounded || wasOnRamp || currentSpeed < stopThreshold) return;

        Vector3 moveDir = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z).normalized;
        Vector3 lowerOrigin = transform.position + Vector3.up * 0.1f;
        Vector3 upperOrigin = transform.position + Vector3.up * (maxStepHeight + 0.1f);

        if (Physics.Raycast(lowerOrigin, moveDir, stepCheckDistance))
        {
            if (!Physics.Raycast(upperOrigin, moveDir, stepCheckDistance + 0.15f))
            {
                rb.position += Vector3.up * (stepSmooth * Time.fixedDeltaTime);
            }
        }
    }

    private void UpdateDrag(bool grounded)
    {
        rb.linearDamping = grounded ? groundDrag : airDrag;
    }

    private void ApplyBraking(bool grounded)
    {
        if (stop && grounded && currentSpeed > stopThreshold)
        {
            Vector3 brakeDirection = -new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z).normalized;
            rb.AddForce(brakeDirection * brakeForce, ForceMode.Acceleration);
        }
    }

    private void ApplyFastFall(bool grounded)
    {
        if (isFastFalling && !grounded)
        {
            rb.AddForce(Vector3.down * fastFallForce, ForceMode.Acceleration);
        }
    }

    private void LimitSpeed()
    {
        Vector3 flatVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

        if (flatVelocity.magnitude > maxSpeed)
        {
            float overSpeedAmount = flatVelocity.magnitude - maxSpeed;
            Vector3 brakeDirection = -flatVelocity.normalized;
            rb.AddForce(brakeDirection * (overSpeedAmount * overSpeedDrag), ForceMode.Acceleration);
        }
    }

    private void FreezeIfTooSlow(bool grounded)
    {
        if (grounded && currentSpeed < stopThreshold)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
        }
    }

    private void HandleSteering(bool grounded)
    {
        if (grounded && !stop && !wasOnRamp && !isFreeLooking && currentSpeed > stopThreshold)
        {
            Vector3 targetDir = GetCameraForwardDirection();
            Vector3 currentVel = rb.linearVelocity;
            Vector3 flatVel = new Vector3(currentVel.x, 0f, currentVel.z);
            float currentMag = flatVel.magnitude;

            Vector3 newDir = Vector3.Lerp(flatVel.normalized, targetDir, Time.fixedDeltaTime * steerSharpness).normalized;
            rb.linearVelocity = new Vector3(newDir.x * currentMag, currentVel.y, newDir.z * currentMag);
        }
    }

    // --- CARGA (CLIC IZQUIERDO) ---
    public void OnChargePressed()
    {
        StartCharge();
    }

    public void OnChargeReleased()
    {
        if (isCharging)
        {
            ReleaseCharge();
        }
    }

    public float GetChargePercent()
    {
        if (!isCharging) return 0f;
        float heldTime = Time.time - chargeStartTime;
        return Mathf.Clamp01(heldTime / maxChargeTime);
    }

    private void StartCharge()
    {
        if (isNoClip || (playerGrind != null && playerGrind.onRail) || (wallSkate != null && wallSkate.isWallSkating)) return;
        if (!IsGrounded() && hasUsedAirCharge) return;

        isSkating = true;
        isCharging = true;
        chargeStartTime = Time.time;
    }

    private void ReleaseCharge()
    {
        if (!isCharging) return;
        float chargePercent = GetChargePercent();
        isCharging = false;
        isSkating = false;

        bool grounded = IsGrounded();
        float finalImpulse = Mathf.Lerp(minImpulse, maxImpulse, chargePercent);

        // Si estás en una VertRamp o en el aire de la rampa, el impulso va 100% vertical
        if (wasOnRamp || isInRampAir)
        {
            if (!grounded)
            {
                if (hasUsedAirCharge) return;
                finalImpulse *= airChargeMultiplier;
                hasUsedAirCharge = true;
            }

            float newY = Mathf.Min(rb.linearVelocity.y + finalImpulse, maxRampLaunchSpeed);
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, newY, rb.linearVelocity.z);

            if (cameraController != null) cameraController.ApplyPushFeedback(chargePercent);
            return;
        }

        if (!grounded)
        {
            if (hasUsedAirCharge) return;
            finalImpulse *= airChargeMultiplier;
            hasUsedAirCharge = true;
        }

        Vector3 pushDirection = GetCameraForwardDirection();
        rb.AddForce(pushDirection * finalImpulse, ForceMode.VelocityChange);

        if (cameraController != null) cameraController.ApplyPushFeedback(chargePercent);
    }


    // --- SALTO Y LEVEL OUT (CLIC DERECHO) ---
    public void Jump()
    {
        if (isNoClip) return;

        if (playerGrind != null && playerGrind.onRail)
        {
            playerGrind.ThrowOffRail();
            return;
        }

        if (wallSkate != null && wallSkate.isWallSkating)
        {
            wallSkate.WallJump();
            if (soundController != null) soundController.JumpSFX();
            return;
        }

        // LEVEL OUT: si estás en el filo subiendo o en el aire de la rampa, te saca hacia la plataforma
        if ((wasOnRamp && rb.linearVelocity.y > 0.5f) || isInRampAir)
        {
            isInRampAir = false;
            wasOnRamp = false;
            isFastFalling = false;
            rampLaunchCooldownTimer = rampLaunchCooldown;

            Vector3 exitDir = -lastRampInwardDir;
            float exitY = Mathf.Max(rb.linearVelocity.y * 0.35f, 2.5f);
            rb.linearVelocity = new Vector3(exitDir.x * rampForwardExitForce, exitY, exitDir.z * rampForwardExitForce);
            return;
        }

        if (IsGrounded())
        {
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            rb.AddForce(Vector3.up * jumpForce, ForceMode.VelocityChange);
            if (soundController != null) soundController.JumpSFX();
        }
    }

    // --- FRENO, FREE LOOK Y FAST FALL ---
    public void SetBrake(bool active)
    {
        stop = active;
    }

    public void SetFreeLook(bool active)
    {
        isFreeLooking = active;
    }

    public void SetFastFall(bool active)
    {
        isFastFalling = active;
    }

    private void UpdatePlayerRotation()
    {
        if (cameraController == null) return;
        Vector3 camEuler = cameraController.transform.eulerAngles;
        transform.rotation = Quaternion.Euler(0f, camEuler.y, 0f);
    }

    private Vector3 GetCameraForwardDirection()
    {
        if (cameraController == null) return transform.forward;
        Vector3 forward = cameraController.transform.forward;
        forward.y = 0;
        return forward.normalized;
    }

    private void HandleNoClip()
    {
        if (!isNoClip || cameraController == null) return;
        Vector3 direction = cameraController.transform.forward;
        transform.Translate(direction.normalized * noClipSpeed * Time.deltaTime, Space.World);
    }

    public void ToggleNoClip()
    {
        isNoClip = !isNoClip;

        if (isNoClip)
        {
            if (playerGrind != null && playerGrind.onRail) playerGrind.ThrowOffRail();
            if (wallSkate != null && wallSkate.isWallSkating) wallSkate.StopWallSkate();

            isCharging = false;
            isSkating = false;
            isFreeLooking = false;
            stop = false;
            isFastFalling = false;

            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }

        rb.useGravity = !isNoClip;
        rb.isKinematic = isNoClip;
        if (playerCollider != null) playerCollider.enabled = !isNoClip;
    }

    public void FreezePlayer()
    {
        isFrozen = true;
        isCharging = false;
        stop = false;
        isFreeLooking = false;
        isFastFalling = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (isFrozen || isNoClip || hardLandingParticles == null) return;

        foreach (ContactPoint contact in collision.contacts)
        {
            if (contact.normal.y > 0.5f)
            {
                if (Mathf.Abs(collision.relativeVelocity.y) >= hardLandingThreshold)
                {
                    hardLandingParticles.Play();
                }
                break;
            }
        }
    }
}

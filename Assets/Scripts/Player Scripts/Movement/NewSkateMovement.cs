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

    [Header("Braking & Fast Fall")]
    public bool stop;
    [SerializeField] private float brakeForce = 20f;
    [SerializeField] private float fastFallForce = 35f;

    [Header("Landing VFX")]
    [SerializeField] private ParticleSystem hardLandingParticles;
    [SerializeField] private float hardLandingThreshold = 12f;

    [Header("Over-Speed Handling")]
    [Tooltip("Fuerza con la que el patín intenta frenar hasta maxSpeed si vas demasiado rápido")]
    [SerializeField] private float overSpeedDrag = 10f;

    [Header("Steering & Charging (Clic Izquierdo)")]
    [Tooltip("Qué tan rápido gira el patín hacia la cámara al mantener un solo clic")]
    [SerializeField] private float steerSharpness = 8f;
    [SerializeField] private float maxChargeTime = 1.5f;
    [SerializeField] private float minImpulse = 5f;
    [SerializeField] private float maxImpulse = 20f;

    [Header("Jumping (Clic Derecho)")]
    [SerializeField] private float jumpForce = 5f;
    [SerializeField] private float doubleClickThreshold = 0.3f;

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
    private bool isSteering;

    private float lastLeftClickTime = -1f;
    private float lastRightClickTime = -1f;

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

        UpdateDrag();
        ApplyBraking();
        HandleSteering();
        LimitSpeed();
        FreezeIfTooSlow();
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

    private void UpdateDrag()
    {
        rb.linearDamping = IsGrounded() ? groundDrag : airDrag;
    }

    private void ApplyBraking()
    {
        if (!stop) return;

        if (IsGrounded())
        {
            if (currentSpeed > stopThreshold)
            {
                Vector3 brakeDirection = -new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z).normalized;
                rb.AddForce(brakeDirection * brakeForce, ForceMode.Acceleration);
            }
        }
        else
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

    private void FreezeIfTooSlow()
    {
        if (IsGrounded() && currentSpeed < stopThreshold)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
        }
    }

    private void HandleSteering()
    {
        if (isSteering && IsGrounded() && !isCharging && currentSpeed > stopThreshold)
        {
            Vector3 targetDir = GetCameraForwardDirection();
            Vector3 currentVel = rb.linearVelocity;
            Vector3 flatVel = new Vector3(currentVel.x, 0f, currentVel.z);
            float currentMag = flatVel.magnitude;

            Vector3 newDir = Vector3.Lerp(flatVel.normalized, targetDir, Time.fixedDeltaTime * steerSharpness).normalized;
            rb.linearVelocity = new Vector3(newDir.x * currentMag, currentVel.y, newDir.z * currentMag);
        }
    }

    public void OnSteerChargePressed()
    {
        if (Time.time - lastLeftClickTime <= doubleClickThreshold)
        {
            StartCharge();
            isSteering = false;
        }
        else
        {
            isSteering = true;
            isCharging = false;
        }

        lastLeftClickTime = Time.time;
    }

    public void OnSteerChargeReleased()
    {
        if (isCharging)
        {
            ReleaseCharge();
        }
        isSteering = false;
    }

    public float GetChargePercent()
    {
        if (!isCharging) return 0f;
        float heldTime = Time.time - chargeStartTime;
        return Mathf.Clamp01(heldTime / maxChargeTime);
    }

    private void StartCharge()
    {
        if (isNoClip || !IsGrounded() || (playerGrind != null && playerGrind.onRail) || (wallSkate != null && wallSkate.isWallSkating)) return;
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

        float finalImpulse = Mathf.Lerp(minImpulse, maxImpulse, chargePercent);
        Vector3 pushDirection = GetCameraForwardDirection();
        rb.AddForce(pushDirection * finalImpulse, ForceMode.VelocityChange);

        if (cameraController != null) cameraController.ApplyPushFeedback(chargePercent);
    }

    public void Jump()
    {
        if (isNoClip) return;

        if (Time.time - lastRightClickTime <= doubleClickThreshold)
        {
            if (playerGrind != null && playerGrind.onRail)
            {
                playerGrind.ThrowOffRail();
            }
            else if (wallSkate != null && wallSkate.isWallSkating)
            {
                wallSkate.WallJump();
                if (soundController != null) soundController.JumpSFX();
            }
            else if (IsGrounded())
            {
                rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
                rb.AddForce(Vector3.up * jumpForce, ForceMode.VelocityChange);
                if (soundController != null) soundController.JumpSFX();
            }
            lastRightClickTime = -1f;
        }
        else
        {
            lastRightClickTime = Time.time;
        }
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
            isSteering = false;
            isSkating = false;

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
        isSteering = false;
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
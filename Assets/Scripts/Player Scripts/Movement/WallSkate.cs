using UnityEngine;

public class WallSkate : MonoBehaviour
{
    [Header("Detection")]
    [SerializeField] private LayerMask wallLayer;
    [SerializeField] private float wallCheckDistance = 1.0f;
    [SerializeField] private float minSpeedToWallSkate = 6f;
    [SerializeField] private float wallExitCooldown = 0.35f;

    [Header("Wall Physics")]
    [SerializeField] private float wallGravity = 1.5f; 
    [SerializeField] private float stickToWallForce = 15f; 

    [Header("Wall Jump")]
    [SerializeField] private float wallJumpUpForce = 7f;
    [SerializeField] private float wallJumpSideForce = 8f; 
    [SerializeField] private float wallJumpForwardBoost = 4f; 

    public bool isWallSkating { get; private set; }
    public Vector3 WallNormal { get; private set; }
    public Vector3 WallForward { get; private set; }

    private Rigidbody rb;
    private Original_PlayerGrind playerGrind;
    private float lastWallExitTime = -1f;
    private float currentWallSpeed;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        playerGrind = GetComponent<Original_PlayerGrind>();
    }

    private void FixedUpdate()
    {
        if (playerGrind != null && playerGrind.onRail)
        {
            if (isWallSkating) StopWallSkate();
            return;
        }

        if (isWallSkating)
        {
            UpdateWallSkate();
        }
        else
        {
            CheckForWall();
        }
    }

    private void CheckForWall()
    {
        if (Time.time - lastWallExitTime < wallExitCooldown) return;
        if (IsGrounded()) return; 

        Vector3 flatVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        if (flatVel.magnitude < minSpeedToWallSkate) return;

        RaycastHit hit;
        bool wallRight = Physics.Raycast(transform.position, transform.right, out hit, wallCheckDistance, wallLayer);
        bool wallLeft = !wallRight && Physics.Raycast(transform.position, -transform.right, out hit, wallCheckDistance, wallLayer);

        if (wallRight || wallLeft)
        {
            StartWallSkate(hit, flatVel);
        }
    }

    private void StartWallSkate(RaycastHit hit, Vector3 entryFlatVel)
    {
        isWallSkating = true;
        WallNormal = hit.normal;
        currentWallSpeed = entryFlatVel.magnitude;

        Vector3 wallRightDir = Vector3.Cross(WallNormal, Vector3.up).normalized;
        WallForward = Vector3.Dot(wallRightDir, entryFlatVel.normalized) >= 0f ? wallRightDir : -wallRightDir;

        rb.useGravity = false;
        rb.linearVelocity = WallForward * currentWallSpeed;
    }

    private void UpdateWallSkate()
    {
        if (IsGrounded() || !Physics.Raycast(transform.position, -WallNormal, out RaycastHit hit, wallCheckDistance * 1.4f, wallLayer))
        {
            StopWallSkate();
            return;
        }

        WallNormal = hit.normal;
        Vector3 wallRightDir = Vector3.Cross(WallNormal, Vector3.up).normalized;
        WallForward = Vector3.Dot(wallRightDir, WallForward) >= 0f ? wallRightDir : -wallRightDir;

        float nextY = rb.linearVelocity.y - (wallGravity * Time.fixedDeltaTime);
        rb.linearVelocity = (WallForward * currentWallSpeed) + (Vector3.up * nextY);

        rb.AddForce(-WallNormal * stickToWallForce, ForceMode.Acceleration);
    }

    public void WallJump()
    {
        if (!isWallSkating) return;

        Vector3 jumpVelocity = (WallForward * (currentWallSpeed + wallJumpForwardBoost))
                             + (WallNormal * wallJumpSideForce)
                             + (Vector3.up * wallJumpUpForce);

        StopWallSkate();
        rb.linearVelocity = jumpVelocity;
    }

    public void StopWallSkate()
    {
        isWallSkating = false;
        lastWallExitTime = Time.time;
        rb.useGravity = true;
    }

    private bool IsGrounded()
    {
        return Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, 1.2f);
    }
}
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

public class Original_PlayerGrind : MonoBehaviour
{
    [Header("Grind Settings")]
    public bool onRail;
    public float grindSpeed;
    [SerializeField] private float minEntrySpeed = 5f;
    [SerializeField] private float minGrindSpeed = 10f;
    [SerializeField] private float heightOffset = 1.0f;
    [SerializeField] private float exitJumpForce = 5f;
    [SerializeField] private float railCooldown = 0.25f;

    public Vector3 CurrentGrindDirection => lastGrindDirection;

    [Header("References")]
    [SerializeField] private Original_RailScript currentRailScript;
    [SerializeField] private ParticleSystem grindParticles;

    private Rigidbody rb;
    private float timeForFullSpline;
    private float elapsedTime;
    private float activeGrindSpeed;
    private float lastRailExitTime = -1f;
    private Vector3 lastGrindDirection;
    private Vector3 preCollisionVelocity;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        if (!onRail && rb != null && !rb.isKinematic)
        {
            preCollisionVelocity = rb.linearVelocity;
        }
    }

    private void Update()
    {
        if (onRail)
        {
            MovePlayerAlongRail();

            if (grindParticles != null && !grindParticles.isPlaying)
                grindParticles.Play();
        }
        else
        {
            if (grindParticles != null && grindParticles.isPlaying)
                grindParticles.Stop();
        }
    }

    private void MovePlayerAlongRail()
    {
        if (currentRailScript == null) return;

        float progress = elapsedTime / timeForFullSpline;
        if (progress < 0f || progress > 1f)
        {
            ThrowOffRail(false);
            return;
        }

        SplineUtility.Evaluate(currentRailScript.railSpline.Spline, progress, out float3 pos, out float3 tangent, out float3 up);

        Vector3 worldPos = currentRailScript.LocalToWorldConversion(pos);
        Vector3 worldTangent = currentRailScript.LocalDirectionToWorld(tangent).normalized;
        lastGrindDirection = currentRailScript.normalDir ? worldTangent : -worldTangent;

        transform.position = worldPos + (Vector3.up * heightOffset);

        if (currentRailScript.normalDir)
            elapsedTime += Time.deltaTime;
        else
            elapsedTime -= Time.deltaTime;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (onRail || Time.time - lastRailExitTime < railCooldown) return;

        if (collision.gameObject.CompareTag("Rail"))
        {
            float entrySpeed = Mathf.Max(preCollisionVelocity.magnitude, grindSpeed);
            if (entrySpeed < minEntrySpeed) return;

            Original_RailScript rail = collision.gameObject.GetComponent<Original_RailScript>();
            if (rail == null) return;

            currentRailScript = rail;
            StartGrind();
        }
    }
    private void StartGrind()
    {
        onRail = true;

        Vector3 flatVel = new Vector3(preCollisionVelocity.x, 0f, preCollisionVelocity.z);
        activeGrindSpeed = Mathf.Max(flatVel.magnitude, grindSpeed, minGrindSpeed);

        Vector3 approachDir = flatVel.magnitude > 0.5f ? flatVel.normalized : transform.forward;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.useGravity = false;
        rb.isKinematic = true;

        timeForFullSpline = currentRailScript.totalSplineLength / activeGrindSpeed;

        float normalisedTime = currentRailScript.CalculateTargetRailPoint(transform.position, out Vector3 splinePoint);
        elapsedTime = timeForFullSpline * normalisedTime;

        SplineUtility.Evaluate(currentRailScript.railSpline.Spline, normalisedTime, out float3 pos, out float3 forward, out float3 up);
        currentRailScript.CalculateDirection(forward, approachDir);

        Vector3 worldTangent = currentRailScript.LocalDirectionToWorld(forward).normalized;
        lastGrindDirection = currentRailScript.normalDir ? worldTangent : -worldTangent;

        transform.position = splinePoint + (Vector3.up * heightOffset);
    }

    public void ThrowOffRail(bool jumpOff = true)
    {
        if (!onRail) return;

        onRail = false;
        lastRailExitTime = Time.time;
        currentRailScript = null;

        rb.isKinematic = false;
        rb.useGravity = true;

        Vector3 exitVelocity = lastGrindDirection * activeGrindSpeed;
        if (jumpOff)
        {
            exitVelocity.y = exitJumpForce;
        }

        rb.linearVelocity = exitVelocity;

        if (grindParticles != null && grindParticles.isPlaying)
            grindParticles.Stop();
    }
}
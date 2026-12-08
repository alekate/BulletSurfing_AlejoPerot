using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

public class Original_RailScript : MonoBehaviour
{
    public bool normalDir;
    public SplineContainer railSpline;
    public float totalSplineLength;

    [SerializeField] private float collisionAngle;

    private void Start()
    {
        railSpline = GetComponent<SplineContainer>();
        totalSplineLength = railSpline.CalculateLength();
    }

    public Vector3 LocalToWorldConversion(float3 localPoint)
    {
        return transform.TransformPoint((Vector3)localPoint);
    }

    public Vector3 LocalDirectionToWorld(float3 localDir)
    {
        return transform.TransformDirection((Vector3)localDir);
    }

    public float3 WorldToLocalConversion(Vector3 worldPoint)
    {
        return transform.InverseTransformPoint(worldPoint);
    }

    public float CalculateTargetRailPoint(Vector3 playerPos, out Vector3 worldPosOnSpline)
    {
        float3 nearestPoint;
        float time;
        SplineUtility.GetNearestPoint(railSpline.Spline, WorldToLocalConversion(playerPos), out nearestPoint, out time);
        worldPosOnSpline = LocalToWorldConversion(nearestPoint);
        return time;
    }

    public void CalculateDirection(float3 localRailForward, Vector3 playerMoveDir)
    {
        Vector3 worldRailFwd = LocalDirectionToWorld(localRailForward);
        worldRailFwd.y = 0f;
        playerMoveDir.y = 0f;

        worldRailFwd.Normalize();
        playerMoveDir.Normalize();

        collisionAngle = Vector3.Dot(worldRailFwd, playerMoveDir);
        normalDir = collisionAngle >= 0f;
    }
}
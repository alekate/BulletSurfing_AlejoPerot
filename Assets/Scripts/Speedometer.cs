using UnityEngine;

public class Speedometer : MonoBehaviour
{
    [Header("Settings")]
    public Transform targetObject;
    public Transform needle;
    public float additionalNeedleRotation = 0f;
    public bool useKilometersPerHour = true;

    [Header("Smoothing & Limits")]
    [SerializeField] private float needleSmoothSpeed = 8f;
    [SerializeField] private float maxDisplaySpeed = 120f; 
    [SerializeField] private float deadzone = 0.2f; 

    private Rigidbody targetRb;
    private Vector3 previousPosition;
    private float currentSpeed;
    private float smoothedSpeed;

    void Start()
    {
        if (targetObject == null)
        {
            Debug.LogWarning("Speedometer: No target object assigned.");
            enabled = false;
            return;
        }

        targetRb = targetObject.GetComponent<Rigidbody>();
        previousPosition = targetObject.position;
    }

    void Update()
    {
        float deltaTime = Time.deltaTime;
        if (deltaTime <= 0f) return;

        float rawSpeed;

        if (targetRb != null && !targetRb.isKinematic)
        {
            Vector3 flatVel = new Vector3(targetRb.linearVelocity.x, 0f, targetRb.linearVelocity.z);
            rawSpeed = flatVel.magnitude;
        }
        else
        {
            Vector3 displacement = targetObject.position - previousPosition;
            displacement.y = 0f;
            rawSpeed = displacement.magnitude / deltaTime;
        }

        previousPosition = targetObject.position;

        if (rawSpeed < deadzone) rawSpeed = 0f;

        float multiplier = useKilometersPerHour ? 3.6f : 6.5f;
        currentSpeed = Mathf.Clamp(rawSpeed * multiplier, 0f, maxDisplaySpeed);

        smoothedSpeed = Mathf.Lerp(smoothedSpeed, currentSpeed, deltaTime * needleSmoothSpeed);

        RotateNeedle(smoothedSpeed);
    }

    private void RotateNeedle(float speed)
    {
        if (needle == null) return;

        float rotationAmount = additionalNeedleRotation - speed;
        Vector3 currentRotation = needle.localEulerAngles;
        needle.localEulerAngles = new Vector3(currentRotation.x, currentRotation.y, rotationAmount);
    }

    public float GetCurrentSpeed()
    {
        return smoothedSpeed;
    }
}
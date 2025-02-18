using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class SailShipController : MonoBehaviour
{
    [Header("Ship Movement")]
    [SerializeField] private float moveSpeed = 5f;        // Forward/backward speed
    [SerializeField] private float rotationSpeed = 100f;  // Left/right rotation speed
    [SerializeField] private float maxTiltAngle = 15f;      // Maximum tilt angle when turning

    [Header("Water Interaction")]
    [SerializeField] private Vector4 waveSpeed;     // Matches _WaveSpeed in the shader
    [SerializeField] private Vector4 amplitude;     // Matches _Amplitude in the shader
    [SerializeField] private Vector4 frequency;     // Matches _Frequency in the shader
    [SerializeField] private float buoyancyOffset = 0.5f;   // Adjust to match the ship's pivot

    private Rigidbody rb;
    private float targetTilt;  // For a smooth banking effect

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;  // We control buoyancy manually
    }

    void Update()
    {
        HandleMovement();
    }

    void FixedUpdate()
    {
        ApplyBuoyancyAndTilt();
    }

    private void HandleMovement()
    {
        // Get input values
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        // Move forward/backward while preserving vertical velocity (from buoyancy)
        Vector3 forwardMovement = transform.forward * vertical * moveSpeed;
        rb.linearVelocity = new Vector3(forwardMovement.x, rb.linearVelocity.y, forwardMovement.z);

        // Rotate the ship around the Y-axis
        float rotationAmount = horizontal * rotationSpeed * Time.deltaTime;
        transform.Rotate(Vector3.up, rotationAmount);

        // Smoothly adjust target tilt for a banking effect during turns
        targetTilt = Mathf.Lerp(targetTilt, -horizontal * maxTiltAngle, Time.deltaTime * 5f);
    }

    private void ApplyBuoyancyAndTilt()
    {
        Vector3 currentPos = transform.position;

        // Calculate water height based on our wave formula
        float waterHeight = GetWaterHeight(currentPos.x, currentPos.z);

        // Set the ship's position so its pivot stays at the correct height above the water
        Vector3 targetPosition = new Vector3(currentPos.x, waterHeight + buoyancyOffset, currentPos.z);
        rb.MovePosition(targetPosition);

        // Calculate and apply the smooth rotation with tilt
        Quaternion targetRotation = Quaternion.Euler(targetTilt, transform.eulerAngles.y, 0f);
        rb.MoveRotation(Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 5f));
    }

    // Replicates the shader's wave math on the CPU
    private float GetWaterHeight(float x, float z)
    {
        // Primary wave (directional sine wave)
        float angle1 = 0.5f;
        Vector2 dir1 = new Vector2(Mathf.Cos(angle1), Mathf.Sin(angle1));
        float wave1 = Mathf.Sin(Vector2.Dot(new Vector2(x, z), dir1) * frequency.x + Time.time * waveSpeed.x) * amplitude.x;
        
        // Secondary wave (perpendicular cosine wave)
        float angle2 = angle1 + Mathf.PI * 0.5f; // 90 degrees in radians
        Vector2 dir2 = new Vector2(Mathf.Cos(angle2), Mathf.Sin(angle2));
        float wave2 = Mathf.Cos(Vector2.Dot(new Vector2(x, z), dir2) * frequency.y + Time.time * waveSpeed.y) * amplitude.y;
        
        // High frequency ripples (combined sine and cosine)
        float wave3 = Mathf.Sin(x * 15f + Time.time * waveSpeed.z) * amplitude.z +
                      Mathf.Cos(z * 12f + Time.time * waveSpeed.w) * amplitude.z;
        
        // Combine the waves (with a slight reduction for the high frequency component)
        return wave1 + wave2 + wave3 * 0.5f;
    }
}

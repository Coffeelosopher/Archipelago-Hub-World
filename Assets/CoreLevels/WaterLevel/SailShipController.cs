using UnityEngine;

public class SailShipController : MonoBehaviour
{
    [Header("Ship Movement")]
    public float moveSpeed = 10f; // Forward/backward speed
    public float rotationSpeed = 100f; // Left/right rotation speed

    [Header("Water Interaction")]
    public Vector4 waveSpeed; // Matches _WaveSpeed in the shader
    public Vector4 amplitude; // Matches _Amplitude in the shader
    public Vector4 frequency; // Matches _Frequency in the shader
    public float buoyancyOffset = 0.5f; // Adjust to match the ship's pivot

    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        // Handle ship movement
        float horizontal = Input.GetAxis("Horizontal"); // Left/right rotation
        float vertical = Input.GetAxis("Vertical"); // Forward/backward movement

        // Move forward/backward
        rb.AddForce(transform.forward * vertical * moveSpeed);

        // Rotate left/right
        transform.Rotate(Vector3.up, horizontal * rotationSpeed * Time.deltaTime);
    }

    void FixedUpdate()
    {
        // Get the ship's current X/Z position
        Vector3 shipPos = transform.position;

        // Sample the water height at the ship's position
        float waterHeight = GetWaterHeight(shipPos.x, shipPos.z);

        // Adjust the ship's Y position to match the water height + offset
        Vector3 newPosition = new Vector3(
            shipPos.x,
            waterHeight + buoyancyOffset,
            shipPos.z
        );

        // Apply buoyancy (use Rigidbody for smooth physics-based movement)
        rb.MovePosition(newPosition);
    }

    // Function to get water height (matching your shader's wave formula)
    private float GetWaterHeight(float x, float z)
    {
        // Primary wave (directional)
        float angle1 = 0.5f;
        Vector2 dir1 = new Vector2(Mathf.Cos(angle1), Mathf.Sin(angle1));
        float wave1 = Mathf.Sin(Vector2.Dot(new Vector2(x, z), dir1) * frequency.x + Time.time * waveSpeed.x) * amplitude.x;

        // Secondary wave (perpendicular)
        float angle2 = angle1 + 1.5708f; // 90 degrees in radians
        Vector2 dir2 = new Vector2(Mathf.Cos(angle2), Mathf.Sin(angle2));
        float wave2 = Mathf.Cos(Vector2.Dot(new Vector2(x, z), dir2) * frequency.y + Time.time * waveSpeed.y) * amplitude.y;

        // High frequency ripples
        float wave3 = Mathf.Sin(x * 15 + Time.time * waveSpeed.z) * amplitude.z;
        wave3 += Mathf.Cos(z * 12 + Time.time * waveSpeed.w) * amplitude.z;

        // Combine waves
        return wave1 + wave2 + wave3 * 0.5f;
    }
}
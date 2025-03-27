using UnityEngine;

public class DoorMovement : MonoBehaviour
{
    // Speed at which the object moves.
    public float speed = 2.8f;
    // Maximum distance the object will move from its starting point.
    public float range = 4f;
    // Direction in which the object should move (e.g., Vector3.right for horizontal movement).
    public Vector3 direction = Vector3.forward;

    // The starting position of the object.
    private Vector3 startPosition;
    // The current offset from the starting position.
    private float currentOffset = 0f;
    // Current movement direction: 1 means moving in the positive direction; -1 means moving in the negative.
    private int moveDirection = 1;
    
    void Start()
    {
        startPosition = transform.position;
        direction.Normalize();
    }

    void Update()
    {
        // Update the offset based on speed, delta time, and the current direction.
        currentOffset += speed * Time.deltaTime * moveDirection;

        // Check if we've reached the boundaries. If so, reverse the direction.
        if (currentOffset > range)
        {
            currentOffset = range;
            moveDirection = -1;
        }
        else if (currentOffset < 0)
        {
            currentOffset = 0;
            moveDirection = 1;
        }

        // Update the object's position relative to the start.
        transform.position = startPosition + direction * currentOffset;
    }
    /*
    // Speed at which the object moves
    public float speed = 0.3f;
    // Maximum distance the object will move from its starting point
    public float range = 2.0f;
    // Direction in which the object should move (e.g., Vector3.right for horizontal movement)
    public Vector3 direction = new Vector3(0, 0, 1);
    
    // Store the starting position so we know where to move relative to it
    private Vector3 startPosition;
    
    void Start()
    {
        startPosition = transform.position;
    }
    
    void Update()
    {
        // Mathf.PingPong returns a value between 0 and 'range'
        float offset = Mathf.PingPong(Time.time * speed, range);
        // Move in the given direction, offset from the starting position.
        transform.position = startPosition + direction.normalized * offset;
    }
    */
}

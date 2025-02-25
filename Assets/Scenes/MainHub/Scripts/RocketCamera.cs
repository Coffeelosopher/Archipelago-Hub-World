using UnityEngine;

public class RocketCamera : MonoBehaviour
{
    [Header("Target Settings")]
    [Tooltip("The player transform to follow.")]
    public Transform target;

    [Header("Third-Person Settings")]
    [Tooltip("Offset from the target in third-person mode.")]
    public Vector3 thirdPersonOffset = new Vector3(0, 2, -5);
    [Tooltip("Speed at which the camera moves to its third-person position.")]
    public float smoothSpeed = 5f;

    [Header("First-Person Settings")]
    [Tooltip("Offset from the target’s position for first-person view (e.g. head height).")]
    public Vector3 firstPersonOffset = new Vector3(0, 1.5f, 0);

    private void LateUpdate()
    {
        // Check if the player is boosting (Shift held).
        bool boosting = Input.GetKey(KeyCode.LeftShift);

        if (boosting)
        {
            // *** FIRST-PERSON MODE ***
            // Lock camera to the player's first-person position and rotation.
            transform.position = target.position + target.TransformVector(firstPersonOffset);
            transform.rotation = target.rotation;
        }
        else
        {
            // *** THIRD-PERSON MODE ***
            // Smoothly move the camera to the desired third-person position.
            Vector3 desiredPosition = target.position + target.TransformVector(thirdPersonOffset);
            transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);

            // Make the camera look at the player (optionally aiming at the player's head).
            Vector3 lookAtPoint = target.position + Vector3.up * firstPersonOffset.y;
            transform.LookAt(lookAtPoint);
        }
    }
}
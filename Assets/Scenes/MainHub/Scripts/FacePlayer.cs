using UnityEngine;

/// <summary>
/// This class makes the GameObject (Text above a portal) face the player.
/// </summary>
public class FacePlayer : MonoBehaviour
{
    /// <summary>
    /// Reference to the player GameObject.
    /// </summary>
    private GameObject player;

    /// <summary>
    /// Initializes the player GameObject by finding it using the "Player" tag.
    /// </summary>
    void Start()
    {
        // Find the player
        player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogError("Player not found! Make sure the player has the 'Player' tag.");
        }
    }

    /// <summary>
    /// Updates the rotation of the GameObject to face the player.
    /// </summary>
    void Update()
    {
        if (player != null)
        {
            Vector3 directionToPlayer = transform.position - player.transform.position;
            directionToPlayer.y = 0; 
            Quaternion targetRotation = Quaternion.LookRotation(directionToPlayer);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 5f);
        }
    }
}
using UnityEngine;

public class FacePlayer : MonoBehaviour
{
    private GameObject player;

    void Start()
    {
        // Find the player
        player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogError("Player not found! Make sure the player has the 'Player' tag.");
        }
    }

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
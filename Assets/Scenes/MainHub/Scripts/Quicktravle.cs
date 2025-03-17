using UnityEngine;


namespace Scenes.MainHub.Scripts
{
    public class Quicktravle : MonoBehaviour
    {
        public float spawnAboveGround = 30;
        public GameObject player;
        public PlayerFlightSwapper flightSwapper;
        public PlayerController playerController;
        
    
    
        

        public void Update()
        {
            if (Input.GetKeyDown(KeyCode.T))
            {
                Debug.Log("T key pressed");
                QuicktravleToCoordinate(10, 10, 10);
            }
        }

        public void QuicktravleToIsland(GameObject island)
        {
            // teleport the player to the island
            if (playerController.enabled)
            {
                flightSwapper.SwapFlightMode();
            }
            Vector3 playerPos = island.transform.position;
            playerPos.y += spawnAboveGround;
            player.transform.position = playerPos;
            Debug.Log("Player teleported to island");
        }

        public void QuicktravleToCoordinate(float xCoordinate, float yCoordinate, float zCoordinate)
        {
            if (playerController.enabled)
            {
                flightSwapper.SwapFlightMode();
            }
            player.transform.position = new Vector3(xCoordinate, yCoordinate + spawnAboveGround, zCoordinate);
            Debug.Log("Player teleported to coordinates");
        }
    }
}

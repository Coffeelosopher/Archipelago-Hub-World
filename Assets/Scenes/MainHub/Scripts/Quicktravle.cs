using System;
using UnityEngine;


namespace Scenes.MainHub.Scripts
{
    public class Quicktravle : MonoBehaviour
    {
        public float xCoordinate = 0;
        public float yCoordinate = 0;
        public float zCoordinate = 10;
        public float spawnAboveGround = 30;
        public GameObject island = null;
        public GameObject player;
        public PlayerFlightSwapper flightSwapper;
        public PlayerController PlayerController;
        
    
    
        public delegate void QuicktravleEventHandler();
        public event QuicktravleEventHandler OnQuicktravle;

        public void Update()
        {
            if (Input.GetKeyDown(KeyCode.T))
            {
                Debug.Log("T key pressed");
                QuicktravleToIsland(island);
            }
        }

        public void QuicktravleToIsland(GameObject island)
        {
            // teleport the player to the island
            if (PlayerController.enabled)
            {
                flightSwapper.SwapFlightMode();
            }
            Vector3 playerPos = island.transform.position;
            playerPos.y += yCoordinate + spawnAboveGround;
            player.transform.position = playerPos;
            Debug.Log("Player teleported to island");
            OnQuicktravle?.Invoke();
            
        }
    }
}

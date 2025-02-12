using UnityEngine;

public class CapsuleController : MonoBehaviour
{
     public float movementSpeed = 2f;

     public GameObject prefab;
     
     private Rigidbody rb;
     void Start()
     {
          rb = GetComponent<Rigidbody>();
     }

     private void Update()
     {
          HandleMovement();
     }

     public void HandleMovement()
     {
          if(Input.GetKey(KeyCode.W))
               rb.AddForce(transform.forward * movementSpeed);
          if(Input.GetKey(KeyCode.S))
               rb.AddForce(-transform.forward * movementSpeed);
          if(Input.GetKey(KeyCode.A))
               rb.AddForce(-transform.right * movementSpeed);
          if(Input.GetKey(KeyCode.D))
               rb.AddForce(transform.right * movementSpeed);
          
          if(Input.GetKey(KeyCode.Q))
          {
               Instantiate(prefab);
          }
               
     }
}

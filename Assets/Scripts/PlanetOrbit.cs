using UnityEngine;

public class PlanetOrbit : MonoBehaviour
{
    public Transform sun;
    public float orbitSpeed = 10f; 
    public float orbitRadius = 5f; 
    
    private float angle = 0f;

    void Update()
    {
        if (sun != null)
        {
            angle += orbitSpeed * Time.deltaTime;
            float x = Mathf.Cos(angle) * orbitRadius;
            float z = Mathf.Sin(angle) * orbitRadius;
            
            transform.position = new Vector3(sun.position.x + x, transform.position.y, sun.position.z + z);
        }
    }
}
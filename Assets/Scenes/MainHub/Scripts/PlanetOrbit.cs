using UnityEngine;

/// <summary>
/// Class to handle the orbit of a planet around a sun.
/// </summary>
public class PlanetOrbit : MonoBehaviour
{
    /// <summary>
    /// The sun around which the planet orbits.
    /// </summary>
    public Transform sun;
    
    public float orbitSpeed = 10f; 
    public float orbitRadius = 5f; 
    private float angle = 0f;

    /// <summary>
    /// Updates the planet's position to simulate orbit around the sun.
    /// </summary>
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
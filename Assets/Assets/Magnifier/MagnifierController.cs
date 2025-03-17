using UnityEngine;

public class magnifierController : MonoBehaviour
{
    public Transform activeWeapon;
    public Transform defaultPosition;
    public Transform usePosition;
    public Vector3 magnifierPosition; // Set to 0 0 0 in inspector
    internal bool lockMagnifierON = false;
    internal bool magnifierON = false;
    public float aimSpeed = 0.25f; // Time to enter ADS
    public Camera astroCamFirst; // First person Astronaut camera

    public Renderer magnifierRenderer; // Assign the magnifier's renderer in the Inspector
    private Material magnifierMaterial;
    private float totalDistance;

    void Start()
    {
        if (magnifierRenderer == null)
        {
            // Attempt to get the renderer from the activeWeapon if not assigned
            magnifierRenderer = activeWeapon.GetComponent<Renderer>();
        }

        if (magnifierRenderer != null)
        {
            // Create a material instance to avoid affecting other objects
            magnifierMaterial = magnifierRenderer.material;
        }
        else
        {
            Debug.LogError("Magnifier Renderer not assigned or found.");
        }

        // Calculate the total distance between default and use positions
        totalDistance = Vector3.Distance(defaultPosition.localPosition, usePosition.localPosition);

        // Check for invalid setup
        if (totalDistance <= Mathf.Epsilon)
        {
            Debug.LogError("Default and Use positions are too close or the same. This will cause division by zero.");
        }
    }

    void Update()
    {
        magnifierON = Input.GetButton("inspect");
        
        useMagnifier(magnifierON || lockMagnifierON); // Handle movement
        
        activeWeapon.localPosition = magnifierPosition;

        // Update transparency if material is available
        if (magnifierMaterial != null && totalDistance > 0)
        {
            float currentDistanceToUse = Vector3.Distance(magnifierPosition, usePosition.localPosition);
            float alpha = currentDistanceToUse / totalDistance;
            SetMaterialAlpha(alpha);
        }
    }

    public void useMagnifier(bool use)
    {
        Vector3 targetPosition = use ? usePosition.localPosition : defaultPosition.localPosition;
        magnifierPosition = Vector3.Lerp(magnifierPosition, targetPosition, aimSpeed * Time.deltaTime);
    }

    private void SetMaterialAlpha(float alpha)
    {
        Color color = magnifierMaterial.color;
        color.a = alpha;
        magnifierMaterial.color = color;
    }
}
using UnityEngine;

public class magnifierController : MonoBehaviour
{
    public Transform activeWeapon;
    public Transform defaultPosition;
    public Transform usePosition;
    public Vector3 magnifierPosition;
    internal bool lockMagnifierON = false;
    internal bool magnifierON = false;
    public float aimSpeed = 0.25f;
    public Camera astroCamFirst;

    [Header("Transparency Settings")]
    public Renderer magnifierRenderer; // Assign the renderer with "Gray_part" material
    private Material grayPartMaterial;
    private float totalDistance;
    private const float START_ALPHA = 1f;        // 255 in 0-1 scale
    private const float END_ALPHA = 0.4157f;     // ≈106 in 0-1 scale

    void Start()
    {
        totalDistance = Vector3.Distance(defaultPosition.localPosition, usePosition.localPosition);
        
        // Get the Gray_part material
        if (magnifierRenderer != null)
        {
            foreach (Material mat in magnifierRenderer.materials)
            {
                if (mat.name.StartsWith("Gray_part"))
                {
                    grayPartMaterial = new Material(mat);
                    magnifierRenderer.material = grayPartMaterial;
                    break;
                }
            }
        }

        if (grayPartMaterial == null)
        {
            Debug.LogError("Gray_part material not found!");
        }
    }

    void Update()
    {
        magnifierON = Input.GetButton("inspect");
        
        useMagnifier(magnifierON || lockMagnifierON);
        activeWeapon.localPosition = magnifierPosition;

        UpdateTransparency();
    }

    void UpdateTransparency()
    {
        if (grayPartMaterial == null || totalDistance <= 0) return;

        float currentDistance = Vector3.Distance(magnifierPosition, usePosition.localPosition);
        float progress = 1 - (currentDistance / totalDistance);
        float alpha = Mathf.Lerp(START_ALPHA, END_ALPHA, progress);
        
        SetMaterialAlpha(alpha);
    }

    public void useMagnifier(bool use)
    {
        Vector3 targetPosition = use ? usePosition.localPosition : defaultPosition.localPosition;
        magnifierPosition = Vector3.Lerp(magnifierPosition, targetPosition, aimSpeed * Time.deltaTime);
    }

    void SetMaterialAlpha(float alpha)
    {
        Color color = grayPartMaterial.color;
        color.a = alpha;
        grayPartMaterial.color = color;
    }
}
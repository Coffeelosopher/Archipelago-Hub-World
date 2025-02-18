using UnityEngine;

public class IslandGradientGen : MonoBehaviour
{
    [Header("Gradient Settings")]
    [Tooltip("Gradient for the grass part (e.g., bright green at center to darker green at edges)")]
    public Gradient grassGradient;
    [Tooltip("Gradient for the rock part (e.g., light gray at the top to dark gray at the bottom)")]
    public Gradient rockGradient;
    
    [Tooltip("Texture width – increase for a smoother gradient")]
    public int textureWidth = 256;
    
    // Generates a 1D texture from the provided gradient.
    private Texture2D GenerateGradientTexture(Gradient gradient)
    {
        Texture2D texture = new Texture2D(textureWidth, 1, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;

        for (int i = 0; i < textureWidth; i++)
        {
            float t = (float)i / (textureWidth - 1);
            Color color = gradient.Evaluate(t);
            texture.SetPixel(i, 0, color);
        }
        
        texture.Apply();
        return texture;
    }

    private void Start()
    {
        // Generate textures for grass and rock using the assigned gradients.
        Texture2D grassTexture = GenerateGradientTexture(grassGradient);
        Texture2D rockTexture = GenerateGradientTexture(rockGradient);
        
        // Get the renderer and its materials.
        Renderer renderer = GetComponent<Renderer>();
        Material[] mats = renderer.materials;
        
        // We assume here that submesh 0 is grass and submesh 1 is rock.
        if (mats.Length >= 2)
        {
            mats[0].SetTexture("_GradientTex", grassTexture);
            mats[1].SetTexture("_GradientTex", rockTexture);
        }
        else if (mats.Length == 1)
        {
            // If there is only one material, assign the grass texture as default.
            mats[0].SetTexture("_GradientTex", grassTexture);
        }
    }
}
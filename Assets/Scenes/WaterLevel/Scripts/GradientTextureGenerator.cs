using UnityEngine;

public class GradientTextureGenerator : MonoBehaviour
{
    public Gradient gradient; // Set up your gradient in the Inspector
    public int textureWidth = 256; // Increase for a smoother gradient

    public Texture2D GenerateGradientTexture()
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
        // Generate the gradient texture and assign it to the material
        Texture2D generatedTexture = GenerateGradientTexture();
        GetComponent<Renderer>().material.SetTexture("_GradientTex", generatedTexture);
    }
}
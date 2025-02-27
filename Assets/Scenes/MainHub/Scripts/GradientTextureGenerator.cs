using UnityEngine;

/// <summary>
/// Class responsible for generating a gradient texture.
/// </summary>
public class GradientTextureGenerator : MonoBehaviour
{
    /// <summary>
    /// The gradient to be used for generating the texture.
    /// Set up your gradient in the Inspector.
    /// </summary>
    public Gradient gradient;

    /// <summary>
    /// The width of the texture. Increase for a smoother gradient.
    /// </summary>
    public int textureWidth = 256;

    /// <summary>
    /// Generates a gradient texture based on the specified gradient and texture width.
    /// </summary>
    /// <returns>A Texture2D object representing the gradient texture.</returns>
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

    /// <summary>
    /// Generates the gradient texture and assigns it to the material.
    /// </summary>
    private void Start()
    {
        Texture2D generatedTexture = GenerateGradientTexture();
        GetComponent<Renderer>().material.SetTexture("_GradientTex", generatedTexture);
    }
}
using UnityEngine;

public class MinimapFog : MonoBehaviour
{
    [Header("Fading Settings")]
    [SerializeField] private Transform player;
    [SerializeField] private int textureSize = 100;
    [SerializeField] private int revealRadius = 5;
    [SerializeField] private float fadeSpeed = 0.04f;

    private Texture2D fogTexture;
    private Color[] pixels;
    private Renderer fogRenderer;

    // set up the initial look for fog
    private void Start()
    {
        fogRenderer = GetComponent<Renderer>();

        fogTexture = new Texture2D(
            textureSize,
            textureSize,
            TextureFormat.RGBA32,
            false
        );

        fogTexture.filterMode = FilterMode.Bilinear;
        fogTexture.wrapMode = TextureWrapMode.Clamp;

        pixels = new Color[textureSize * textureSize];

        // Start completely black.
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = new Color(0, 0, 0, 1);

        fogTexture.SetPixels(pixels);
        fogTexture.Apply();

        fogRenderer.material.SetColor("_BaseColor", Color.white);
        fogRenderer.material.SetTexture("_BaseMap", fogTexture);
    }


    private void Update()
    {
        // Slowly return all fog.
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i].a = Mathf.MoveTowards(
                pixels[i].a,
                1f,
                fadeSpeed * Time.deltaTime
            );
        }

        Bounds plane = fogRenderer.bounds;

        // gets the player position on the fog coordinate system
        float u = Mathf.InverseLerp(
            plane.min.x,
            plane.max.x,
            player.position.x
        );

        float v = Mathf.InverseLerp(
            plane.min.z,
            plane.max.z,
            player.position.z
        );

        // fix mirror issue
        u = 1f - u;
        v= 1f - v;

        // the center for revealing or the player's location
        int centerX = Mathf.RoundToInt(u * (textureSize - 1));
        int centerY = Mathf.RoundToInt(v * (textureSize - 1));


        // Make a transparent circle around the player.
        for (int y = -revealRadius; y <= revealRadius; y++)
        {
            for (int x = -revealRadius; x <= revealRadius; x++)
            {
                if (x * x + y * y > revealRadius * revealRadius) continue;

                int pixelX = centerX + x;
                int pixelY = centerY + y;
                if (pixelX < 0 || pixelX >= textureSize ||pixelY < 0 || pixelY >= textureSize)continue;

                int index = pixelY * textureSize + pixelX;
                pixels[index].a = 0f;
            }
        }

        fogTexture.SetPixels(pixels);
        fogTexture.Apply();
    }
}
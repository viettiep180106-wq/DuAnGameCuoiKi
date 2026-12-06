using UnityEngine;

internal sealed class MatchZoomSpotlight : MonoBehaviour
{
    private SpriteRenderer shade;
    private SpriteRenderer beam;
    private SpriteRenderer glow;
    private Sprite shadeSprite;
    private Sprite beamSprite;
    private Sprite glowSprite;
    private Vector3 feetOffset;
    private float actorHeight;

    public void Begin(SpriteRenderer target, Material material)
    {
        if (shade == null)
        {
            shadeSprite = MakeSprite("Spotlight shade", 1, (_, _) => 1f);
            beamSprite = MakeSprite("Spotlight cone", 96, BeamOpacity);
            glowSprite = MakeSprite("Spotlight ground glow", 64, (x, y) =>
                1f - Mathf.SmoothStep(0f, 1f, new Vector2(x * 2f - 1f, y * 2f - 1f).magnitude));
            shade = CreateRenderer(shadeSprite);
            beam = CreateRenderer(beamSprite);
            glow = CreateRenderer(glowSprite);
        }

        Bounds bounds = target.bounds;
        feetOffset = new Vector3(bounds.center.x, bounds.min.y + bounds.size.y * .025f, bounds.center.z) - target.transform.position;
        actorHeight = Mathf.Max(.1f, bounds.size.y);
        SetLayer(shade, target, -2, material);
        SetLayer(glow, target, -1, material);
        SetLayer(beam, target, 2, material);
        gameObject.SetActive(true);
    }

    public void Show(Camera camera, SpriteRenderer target, float amount)
    {
        if (!gameObject.activeSelf || !target || !target.enabled || !target.gameObject.activeInHierarchy) return;
        Vector3 feet = target.transform.position + feetOffset;
        float viewportDepth = camera.WorldToViewportPoint(feet).z;
        Vector3 upperEdge = camera.ViewportToWorldPoint(new Vector3(.5f, 1f, viewportDepth));
        Vector3 center = camera.ViewportToWorldPoint(new Vector3(.5f, .5f, viewportDepth));
        float viewportHeight = camera.orthographicSize * 2f;
        shade.transform.SetPositionAndRotation(center, camera.transform.rotation);
        shade.transform.localScale = new Vector3(viewportHeight * camera.aspect * 1.015f, viewportHeight * 1.015f, 1f);
        shade.color = new Color(.04f, .06f, .12f, .54f * amount);

        glow.transform.position = feet;
        glow.transform.localScale = new Vector3(actorHeight * 1.72f, actorHeight * .35f, 1f);
        glow.color = new Color(1f, .75f, .21f, .85f * amount);

        float bottom = feet.y - actorHeight * .065f;
        float beamHeight = Mathf.Max(.1f, upperEdge.y - bottom);
        beam.transform.position = new Vector3(feet.x, bottom + beamHeight * .5f, feet.z);
        beam.transform.localScale = new Vector3(actorHeight * 1.62f, beamHeight, 1f);
        beam.color = new Color(1f, .84f, .29f, .75f * amount);
    }

    public void Clear() => gameObject.SetActive(false);

    private SpriteRenderer CreateRenderer(Sprite sprite)
    {
        var child = new GameObject(sprite.name, typeof(SpriteRenderer));
        child.transform.SetParent(transform, false);
        var renderer = child.GetComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        return renderer;
    }

    private static void SetLayer(SpriteRenderer visual, SpriteRenderer target, int orderOffset, Material material)
    {
        visual.gameObject.layer = target.gameObject.layer;
        visual.sortingLayerID = target.sortingLayerID;
        visual.sortingOrder = target.sortingOrder + orderOffset;
        visual.sharedMaterial = material != null ? material : target.sharedMaterial;
        visual.color = Color.clear;
    }

    private static float BeamOpacity(float x, float y)
    {
        float halfWidth = Mathf.Lerp(.39f, .10f, y);
        float side = Mathf.Abs(x - .5f);
        float edge = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(halfWidth * .80f, halfWidth * 1.14f, side));
        float floorFade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .05f, y));
        return edge * floorFade * Mathf.Lerp(.28f, .79f, y);
    }

    private static Sprite MakeSprite(string label, int size, System.Func<float, float, float> sample)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = label,
            wrapMode = TextureWrapMode.Clamp
        };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            byte alpha = (byte)Mathf.RoundToInt(255f * sample((x + .5f) / size, (y + .5f) / size));
            pixels[y * size + x] = new Color32(255, 255, 255, alpha);
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * .5f, size, 0, SpriteMeshType.FullRect);
        sprite.name = label;
        return sprite;
    }

    private void OnDestroy()
    {
        Release(shadeSprite);
        Release(beamSprite);
        Release(glowSprite);
    }

    private static void Release(Sprite sprite)
    {
        if (sprite == null) return;
        Destroy(sprite.texture);
        Destroy(sprite);
    }
}

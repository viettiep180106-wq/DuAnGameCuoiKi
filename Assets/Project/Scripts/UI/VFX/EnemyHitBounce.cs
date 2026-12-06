using UnityEngine;

[DefaultExecutionOrder(100)]
internal sealed class EnemyHitBounce : MonoBehaviour
{
    private const float Duration = .21f;
    private SpriteRenderer source;
    private SpriteRenderer visual;
    private MaterialPropertyBlock properties;
    private float elapsed;
    private float height;

    public static void Play(SpriteRenderer renderer)
    {
        if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy || renderer.sprite == null) return;
        var bounce = renderer.GetComponent<EnemyHitBounce>();
        if (bounce == null)
        {
            if (renderer.forceRenderingOff) return;
            bounce = renderer.gameObject.AddComponent<EnemyHitBounce>();
            bounce.source = renderer;
        }
        if (renderer.forceRenderingOff && !bounce.enabled) return;
        bounce.height = renderer.bounds.size.y;
        bounce.elapsed = 0f;
        bounce.enabled = true;
    }

    private void LateUpdate()
    {
        elapsed += Mathf.Min(Time.deltaTime, .06f);
        if (elapsed >= Duration || source == null || !source.enabled || source.sprite == null)
        {
            enabled = false;
            return;
        }
        if (visual == null)
        {
            var child = new GameObject("Hit Bounce");
            child.layer = gameObject.layer;
            child.transform.SetParent(transform, false);
            visual = child.AddComponent<SpriteRenderer>();
            properties = new MaterialPropertyBlock();
        }

        // Follow the frame and tint the Animator and any status effects set on the original renderer.
        visual.sprite = source.sprite;
        visual.sharedMaterial = source.sharedMaterial;
        visual.color = source.color;
        visual.flipX = source.flipX;
        visual.flipY = source.flipY;
        visual.drawMode = source.drawMode;
        if (source.drawMode != SpriteDrawMode.Simple) visual.size = source.size;
        visual.maskInteraction = source.maskInteraction;
        visual.sortingLayerID = source.sortingLayerID;
        visual.sortingOrder = source.sortingOrder;
        visual.spriteSortPoint = source.spriteSortPoint;
        source.GetPropertyBlock(properties);
        visual.SetPropertyBlock(properties);

        float progress = elapsed / Duration;
        float hop = Mathf.Sin(progress * Mathf.PI);
        float recoil = Mathf.Sin(Mathf.Sqrt(progress) * Mathf.PI);
        float awayFromPlayer = Player.Instance != null && Player.Instance.transform.position.x > transform.position.x ? -1f : 1f;
        visual.transform.position = transform.position + new Vector3(awayFromPlayer * height * .055f * recoil, height * .067f * hop, 0f);
        visual.enabled = true;
        source.forceRenderingOff = true;
    }

    private void OnDisable()
    {
        if (visual == null) return;
        if (source != null && visual.enabled) source.forceRenderingOff = false;
        visual.enabled = false;
    }
}

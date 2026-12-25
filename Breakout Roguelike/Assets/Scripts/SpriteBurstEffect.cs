using UnityEngine;

public class SpriteBurstEffect : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;
    private float duration;
    private float elapsed;
    private float startScale;
    private float endScale;

    public static void Spawn(
        Sprite sprite,
        Vector3 position,
        float duration = 0.22f,
        float startScale = 0.65f,
        float endScale = 1.25f,
        int sortingOrder = 5)
    {
        if (sprite == null)
        {
            return;
        }

        GameObject go = new GameObject("SpriteBurstEffect");
        go.transform.position = position;
        go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;

        SpriteBurstEffect fx = go.AddComponent<SpriteBurstEffect>();
        fx.spriteRenderer = sr;
        fx.duration = Mathf.Max(0.05f, duration);
        fx.startScale = startScale;
        fx.endScale = endScale;
        go.transform.localScale = Vector3.one * startScale;
    }

    void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);

        float scale = Mathf.Lerp(startScale, endScale, t);
        transform.localScale = Vector3.one * scale;

        if (spriteRenderer != null)
        {
            Color c = spriteRenderer.color;
            c.a = 1f - t;
            spriteRenderer.color = c;
        }

        if (t >= 1f)
        {
            Destroy(gameObject);
        }
    }
}

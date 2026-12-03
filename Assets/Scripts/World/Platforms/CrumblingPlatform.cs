using System.Collections;
using UnityEngine;
using KindFall.Player.Princess;

namespace KindFall.World.Platforms
{
    /// <summary>
    /// Prenses üzerine bastığında titreyip kısa süre içinde yıkılan çatlak gotik taş platform.
    /// Belirli bir süre sonra yeniden oluşarak parkur ve Ejderha kurtarma dinamikleri sunar.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class CrumblingPlatform : MonoBehaviour
    {
        [Header("Yıkılma & Yenilenme Ayarları")]
        [SerializeField] private float shakeDuration = 0.72f;
        [SerializeField] private float respawnDelay = 2.8f;
        [SerializeField] private float shakeMagnitude = 0.065f;
        [SerializeField] private SpriteRenderer visualRenderer;

        private BoxCollider2D col;
        private Vector3 visualOriginLocalPos;
        private Color baseColor = Color.white;
        private bool isTriggered;
        private static Sprite debrisSprite;

        private void Awake()
        {
            col = GetComponent<BoxCollider2D>();
            if (visualRenderer == null) visualRenderer = GetComponentInChildren<SpriteRenderer>();
            if (visualRenderer != null)
            {
                visualOriginLocalPos = visualRenderer.transform.localPosition;
                baseColor = visualRenderer.color;
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (isTriggered) return;
            if (collision.collider.GetComponentInParent<PrincessController>() == null) return;

            // Yalnızca Prenses üstüne bastığında tetikle (alttan kafa vurunca değil)
            if (col != null && collision.collider.bounds.min.y >= col.bounds.max.y - 0.34f)
            {
                StartCoroutine(CrumbleRoutine());
            }
        }

        private IEnumerator CrumbleRoutine()
        {
            isTriggered = true;
            float elapsed = 0f;

            while (elapsed < shakeDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / shakeDuration);
                if (visualRenderer != null)
                {
                    float offsetX = Random.Range(-shakeMagnitude, shakeMagnitude) * (0.5f + progress);
                    float offsetY = Random.Range(-shakeMagnitude * 0.4f, shakeMagnitude * 0.4f);
                    visualRenderer.transform.localPosition = visualOriginLocalPos + new Vector3(offsetX, offsetY, 0f);
                    visualRenderer.color = Color.Lerp(baseColor, new Color(1f, 0.48f, 0.25f, 1f), progress);
                }
                yield return null;
            }

            // Yıkılma anı: taş parçacıkları saç ve collider'ı kapat
            SpawnDebrisBurst();
            col.enabled = false;
            if (visualRenderer != null)
            {
                visualRenderer.transform.localPosition = visualOriginLocalPos;
                visualRenderer.enabled = false;
            }

            yield return new WaitForSeconds(respawnDelay);

            // Yeniden oluşum (yumuşak görünürlük geçişi)
            col.enabled = true;
            if (visualRenderer != null)
            {
                visualRenderer.enabled = true;
                float fade = 0f;
                while (fade < 0.28f)
                {
                    fade += Time.deltaTime;
                    float a = Mathf.Clamp01(fade / 0.28f);
                    visualRenderer.color = new Color(baseColor.r, baseColor.g, baseColor.b, a);
                    yield return null;
                }
                visualRenderer.color = baseColor;
            }

            isTriggered = false;
        }

        private void SpawnDebrisBurst()
        {
            EnsureDebrisSprite();
            for (int i = 0; i < 8; i++)
            {
                GameObject chunk = new GameObject("StoneDebris");
                chunk.transform.position = transform.position + new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(-0.15f, 0.15f), 0f);
                float sz = Random.Range(0.75f, 1.35f);
                chunk.transform.localScale = new Vector3(sz, sz, 1f);

                SpriteRenderer sr = chunk.AddComponent<SpriteRenderer>();
                sr.sprite = debrisSprite;
                sr.color = i % 3 == 0 ? new Color(1f, 0.52f, 0.22f, 1f) : new Color(0.42f, 0.44f, 0.50f, 1f);
                sr.sortingOrder = 6;

                Rigidbody2D rb = chunk.AddComponent<Rigidbody2D>();
                rb.gravityScale = 2.6f;
                rb.linearVelocity = new Vector2(Random.Range(-2.0f, 2.0f), Random.Range(0.5f, 2.2f));
                rb.angularVelocity = Random.Range(-260f, 260f);

                Destroy(chunk, 0.65f);
            }
        }

        private static void EnsureDebrisSprite()
        {
            if (debrisSprite != null) return;
            Texture2D tex = new Texture2D(6, 6, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color[] cols = new Color[36];
            for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.Apply();
            debrisSprite = Sprite.Create(tex, new Rect(0, 0, 6, 6), new Vector2(0.5f, 0.5f), 32f);
        }
    }
}

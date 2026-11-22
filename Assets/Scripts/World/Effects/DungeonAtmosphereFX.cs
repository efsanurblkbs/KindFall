using System.Collections.Generic;
using UnityEngine;

namespace KindFall.World.Effects
{
    /// <summary>
    /// Zindan arka planını canlı tutmak için havada süzülen hafif toz ve kor parçacıkları oluşturur.
    /// </summary>
    public class DungeonAtmosphereFX : MonoBehaviour
    {
        [SerializeField] private int moteCount = 34;
        [SerializeField] private Vector2 areaMin = new Vector2(-17f, -1.4f);
        [SerializeField] private Vector2 areaMax = new Vector2(17f, 6.2f);
        [SerializeField] private Color emberColor = new Color(1f, 0.68f, 0.28f, 0.72f);
        [SerializeField] private Color dustColor = new Color(0.68f, 0.84f, 1f, 0.42f);

        private struct Mote
        {
            public Transform Transform;
            public SpriteRenderer Renderer;
            public Vector2 Velocity;
            public float Phase;
            public Color BaseColor;
        }

        private readonly List<Mote> motes = new List<Mote>();
        private Sprite moteSprite;

        private void Awake()
        {
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            tex.Apply();
            moteSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 32f);

            for (int i = 0; i < moteCount; i++)
            {
                GameObject obj = new GameObject($"AtmosphereMote_{i}");
                obj.transform.SetParent(transform, false);
                obj.transform.position = new Vector3(
                    Random.Range(areaMin.x, areaMax.x),
                    Random.Range(areaMin.y, areaMax.y),
                    0f
                );

                SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
                sr.sprite = moteSprite;
                sr.sortingOrder = -3;

                bool isEmber = i % 3 == 0;
                Color baseCol = isEmber ? emberColor : dustColor;
                sr.color = baseCol;

                motes.Add(new Mote
                {
                    Transform = obj.transform,
                    Renderer = sr,
                    Velocity = new Vector2(Random.Range(-0.18f, 0.22f), Random.Range(0.12f, 0.36f)),
                    Phase = Random.Range(0f, Mathf.PI * 2f),
                    BaseColor = baseCol
                });
            }
        }

        private void Update()
        {
            float t = Time.time;
            for (int i = 0; i < motes.Count; i++)
            {
                Mote m = motes[i];
                if (m.Transform == null) continue;

                Vector3 p = m.Transform.position;
                p.x += (m.Velocity.x + Mathf.Sin(t * 1.2f + m.Phase) * 0.14f) * Time.deltaTime;
                p.y += m.Velocity.y * Time.deltaTime;

                if (p.y > areaMax.y) p.y = areaMin.y;
                if (p.x < areaMin.x) p.x = areaMax.x;
                else if (p.x > areaMax.x) p.x = areaMin.x;

                m.Transform.position = p;

                float pulse = 0.55f + 0.45f * Mathf.Sin(t * 2.4f + m.Phase);
                Color c = m.BaseColor;
                c.a = m.BaseColor.a * pulse;
                m.Renderer.color = c;
            }
        }

        private void OnDestroy()
        {
            if (moteSprite != null && moteSprite.texture != null)
            {
                Destroy(moteSprite.texture);
                Destroy(moteSprite);
            }
        }
    }
}

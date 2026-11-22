using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using KindFall.Player.Common;
using KindFall.Player.Dragon;
using KindFall.Player.Princess;

namespace KindFall.World.Hazards
{
    /// <summary>
    /// Lav havuzu / sürekli tehlike alanı.
    /// Karakter değdiğinde 1 kalp götürür; içinde kalmaya devam ederse her aralıkta can götürerek ölüme yol açar.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class LavaPoolHazard : MonoBehaviour
    {
        [Header("Lav Hasar Ayarları")]
        [SerializeField] private int heartDamagePerTick = 1;
        [SerializeField] private float continuousTickInterval = 0.85f;
        [SerializeField] private bool affectDragon = false;

        [Header("Canlı Lav Animasyonu")]
        [SerializeField] private Sprite[] lavaFrames;
        [SerializeField] private float animFps = 3.5f;

        private readonly Dictionary<PlayerHealth, float> nextDamageTime = new Dictionary<PlayerHealth, float>();
        private SpriteRenderer spriteRenderer;
        private Light2D glowLight;

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            col.isTrigger = true;
            spriteRenderer = GetComponent<SpriteRenderer>();
            glowLight = GetComponentInChildren<Light2D>();
        }

        private void Update()
        {
            if (spriteRenderer != null && lavaFrames != null && lavaFrames.Length > 1)
            {
                int idx = Mathf.FloorToInt(Time.time * animFps) % lavaFrames.Length;
                if (lavaFrames[idx] != null) spriteRenderer.sprite = lavaFrames[idx];
            }
            if (glowLight != null)
            {
                glowLight.intensity = 1.35f + Mathf.Sin(Time.time * 4.2f) * 0.25f;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryDamage(other, immediate: true);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryDamage(other, immediate: false);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            PlayerHealth health = ResolveHealth(other);
            if (health != null)
            {
                nextDamageTime.Remove(health);
            }
        }

        private void TryDamage(Collider2D other, bool immediate)
        {
            if (other == null) return;
            if (!affectDragon && other.GetComponentInParent<DragonController>() != null) return;

            PlayerHealth health = ResolveHealth(other);
            if (health == null) return;

            if (immediate || !nextDamageTime.TryGetValue(health, out float readyTime) || Time.time >= readyTime)
            {
                if (health.TakeHeartDamage(heartDamagePerTick, bypassInvulnerability: !immediate))
                {
                    nextDamageTime[health] = Time.time + continuousTickInterval;
                }
            }
        }

        private static PlayerHealth ResolveHealth(Collider2D other)
        {
            PrincessController princess = other.GetComponentInParent<PrincessController>();
            if (princess != null)
            {
                return princess.GetComponent<PlayerHealth>() ?? princess.gameObject.AddComponent<PlayerHealth>();
            }

            DragonController dragon = other.GetComponentInParent<DragonController>();
            if (dragon != null)
            {
                return dragon.GetComponent<PlayerHealth>() ?? dragon.gameObject.AddComponent<PlayerHealth>();
            }

            return null;
        }
    }
}

using System;
using System.Collections;
using UnityEngine;
using KindFall.Player.Dragon;
using KindFall.Player.Princess;
using KindFall.UI;

namespace KindFall.Player.Common
{
    /// <summary>
    /// Prenses ve Yavru Ejderha için ortak 3 kalplik can sistemi.
    /// Hasar alındığında kısa süreli dokunulmazlık/yanıp sönme verir; 0 kalpte bölümü yeniden başlatır.
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        [Header("Can Ayarları")]
        [SerializeField] private int maxHearts = 3;
        [SerializeField] private float invulnerabilityDuration = 1.0f;

        /// <summary>
        /// Mevcut kalp sayısı.
        /// </summary>
        public int CurrentHearts { get; private set; }

        /// <summary>
        /// Maksimum kalp sayısı.
        /// </summary>
        public int MaxHearts => maxHearts;

        /// <summary>
        /// Karakter şu anda hasar almaz (dokunulmazlık) durumunda mı?
        /// </summary>
        public bool IsInvulnerable => Time.time < invulnerableUntil;

        /// <summary>
        /// Can değiştiğinde tetiklenir (CurrentHearts, MaxHearts).
        /// </summary>
        public event Action<int, int> OnHealthChanged;

        /// <summary>
        /// Tüm kalpler tükendiğinde tetiklenir.
        /// </summary>
        public event Action OnDied;

        private float invulnerableUntil;
        private bool isDead;
        private SpriteRenderer[] renderers;
        private Coroutine flashCoroutine;

        private void Awake()
        {
            CurrentHearts = maxHearts;
            renderers = GetComponentsInChildren<SpriteRenderer>(true);
        }

        private void Start()
        {
            OnHealthChanged?.Invoke(CurrentHearts, maxHearts);
        }

        /// <summary>
        /// Bölüm boyunca karaktere ekstra kalp hakkı ekler (ör. büyücü kafesi kırıldığında).
        /// </summary>
        public void GrantExtraHeart(int amount = 1)
        {
            if (isDead || amount <= 0) return;
            maxHearts += amount;
            CurrentHearts += amount;
            OnHealthChanged?.Invoke(CurrentHearts, maxHearts);
        }

        /// <summary>
        /// Karaktere belirtilen kalp sayısı kadar hasar uygular.
        /// </summary>
        public bool TakeHeartDamage(int hearts = 1, bool bypassInvulnerability = false)
        {
            if (isDead || hearts <= 0 || GameOverUI.IsShowing) return false;
            if (!bypassInvulnerability && IsInvulnerable) return false;

            CurrentHearts = Mathf.Max(0, CurrentHearts - hearts);
            invulnerableUntil = Time.time + invulnerabilityDuration;
            OnHealthChanged?.Invoke(CurrentHearts, maxHearts);

            if (CurrentHearts <= 0)
            {
                Die();
                return true;
            }

            if (flashCoroutine != null) StopCoroutine(flashCoroutine);
            flashCoroutine = StartCoroutine(DamageFlashRoutine());
            return true;
        }

        /// <summary>
        /// Karakteri öldürür ve gotik ölüm (Game Over) ekranını açar.
        /// </summary>
        public void Die()
        {
            if (isDead) return;
            isDead = true;
            CurrentHearts = 0;
            OnHealthChanged?.Invoke(CurrentHearts, maxHearts);
            OnDied?.Invoke();

            PrincessController princess = GetComponent<PrincessController>();
            if (princess != null)
            {
                princess.Die();
            }
            else
            {
                DragonController dragon = GetComponent<DragonController>();
                if (dragon != null)
                {
                    if (dragon.IsCarryingPrincess) dragon.StopCarry();
                    dragon.SetControlActive(false);
                    if (dragon.Rb != null) dragon.Rb.linearVelocity = Vector2.zero;
                }
                SetTint(new Color(1f, 0.25f, 0.25f, 1f));
                StartCoroutine(ShowDragonGameOverRoutine(0.40f));
            }
        }

        private IEnumerator DamageFlashRoutine()
        {
            float endTime = Time.time + invulnerabilityDuration;
            bool toggle = false;
            while (Time.time < endTime && !isDead)
            {
                toggle = !toggle;
                SetTint(toggle ? new Color(1f, 0.42f, 0.42f, 0.75f) : Color.white);
                yield return new WaitForSeconds(0.1f);
            }
            if (!isDead) SetTint(Color.white);
            flashCoroutine = null;
        }

        private IEnumerator ShowDragonGameOverRoutine(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            GameOverUI.Show(fallenIsDragon: true);
        }

        private void SetTint(Color color)
        {
            if (renderers == null) return;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null) renderers[i].color = color;
            }
        }
    }
}

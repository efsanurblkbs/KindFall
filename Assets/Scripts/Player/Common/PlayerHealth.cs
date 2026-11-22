using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using KindFall.Player.Princess;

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
            if (isDead || hearts <= 0) return false;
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
        /// Karakteri öldürür ve sahneyi yeniden başlatır.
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
                StartCoroutine(ReloadAfterDelayRoutine(0.65f));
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
            SetTint(Color.white);
            flashCoroutine = null;
        }

        private IEnumerator ReloadAfterDelayRoutine(float delay)
        {
            yield return new WaitForSeconds(delay);
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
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

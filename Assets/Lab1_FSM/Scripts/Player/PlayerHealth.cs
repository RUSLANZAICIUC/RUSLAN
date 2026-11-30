using System;
using UnityEngine;

namespace Lab1.FSM
{
    /// <summary>
    /// Здоровье игрока, отбрасывание, вспышка при попадании, смерть и авто-респаун.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerHealth : MonoBehaviour
    {
        public int maxHealth = 100;
        public float respawnDelay = 2f;
        public float knockbackForce = 7.5f;
        public Vector3 spawnPoint;
        public Renderer[] bodyRenderers;
        public Color baseColor = new Color(0.15f, 0.72f, 1f);
        [Tooltip("Режим бессмертия для демонстрации (клавиша G)")]
        public bool invulnerable;

        PlayerController controller;
        Material[] bodyMaterials;
        float flashTimer;
        float respawnTimer;

        public int Current { get; private set; }
        public bool IsAlive => Current > 0;

        public event Action<int, Vector3> Damaged;
        public event Action Died;
        public event Action Respawned;

        void Awake()
        {
            controller = GetComponent<PlayerController>();
            Current = maxHealth;
            CacheMaterials();
        }

        void Start()
        {
            CacheMaterials();
        }

        void CacheMaterials()
        {
            if (bodyRenderers == null || bodyRenderers.Length == 0 || bodyMaterials != null) return;
            bodyMaterials = new Material[bodyRenderers.Length];
            for (int i = 0; i < bodyRenderers.Length; i++)
                if (bodyRenderers[i] != null) bodyMaterials[i] = bodyRenderers[i].material;
        }

        public void TakeDamage(int amount, Vector3 sourcePosition)
        {
            if (!IsAlive) return;
            if (!invulnerable) Current = Mathf.Max(0, Current - amount);

            flashTimer = 0.28f;
            Vector3 dir = transform.position - sourcePosition;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f) controller.AddKnockback(dir.normalized * knockbackForce);

            Damaged?.Invoke(amount, sourcePosition);

            if (!IsAlive)
            {
                controller.InputEnabled = false;
                respawnTimer = respawnDelay;
                Died?.Invoke();
            }
        }

        void Update()
        {
            if (!IsAlive)
            {
                respawnTimer -= Time.deltaTime;
                if (respawnTimer <= 0f) Respawn();
            }

            flashTimer -= Time.deltaTime;
            if (bodyMaterials != null)
            {
                Color c = baseColor;
                if (!IsAlive) c = new Color(0.22f, 0.24f, 0.28f);
                else if (flashTimer > 0f) c = Color.Lerp(baseColor, new Color(1f, 0.2f, 0.35f), flashTimer / 0.28f);
                if (invulnerable && IsAlive) c = Color.Lerp(c, new Color(0.6f, 1f, 0.9f), 0.35f);

                for (int i = 0; i < bodyMaterials.Length; i++)
                    MaterialUtil.SetColor(bodyMaterials[i], c);
            }
        }

        void Respawn()
        {
            Current = maxHealth;
            controller.TeleportTo(spawnPoint);
            controller.InputEnabled = true;
            Respawned?.Invoke();
        }
    }
}

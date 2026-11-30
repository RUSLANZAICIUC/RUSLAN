using UnityEngine;

namespace Lab1.FSM
{
    /// <summary>
    /// Состояние телепортации: выбор безопасной точки -> заряд/сжатие -> Warp -> появление -> внеочередной скан 360°.
    /// </summary>
    public class TeleportState : EnemyState
    {
        enum Phase { Charging, Appearing, Done }

        readonly TeleportEnemy tp;
        Phase phase;
        float timer;
        Vector3 destination;

        public TeleportState(TeleportEnemy enemy) : base(enemy) { tp = enemy; }
        public override string Name => "Teleport";
        public bool IsComplete => phase == Phase.Done;
        public Vector3 Destination => destination;

        public override void Enter()
        {
            base.Enter();
            timer = 0f;
            enemy.Stop();

            Vector3 target = enemy.LastKnownPlayerPosition;
            Vector3 targetVelocity = enemy.HasTarget && enemy.Player != null ? enemy.Player.Velocity : Vector3.zero;

            if (!tp.Ability.TryFindDestination(target, targetVelocity, enemy.HasTarget, out destination))
            {
                tp.Ability.DelayRetry(0.9f);
                phase = Phase.Done;
                return;
            }

            phase = Phase.Charging;
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (phase == Phase.Done) return;

            timer += dt;
            if (phase == Phase.Charging)
            {
                if (enemy.Player != null) enemy.LookAt(destination);
                float k = Mathf.Clamp01(timer / Mathf.Max(0.01f, tp.teleportChargeTime));
                SetVisualWarp(1f - k * 0.9f, 1f + k * 1.6f);
                if (timer >= tp.teleportChargeTime)
                {
                    tp.Ability.Use(destination, enemy.Agent);
                    phase = Phase.Appearing;
                    timer = 0f;
                }
            }
            else if (phase == Phase.Appearing)
            {
                float k = Mathf.Clamp01(timer / Mathf.Max(0.01f, tp.teleportAppearTime));
                SetVisualWarp(0.1f + k * 0.9f, 2.6f - k * 1.6f);
                if (enemy.Player != null) enemy.LookAt(enemy.Player.transform.position);
                if (timer >= tp.teleportAppearTime)
                {
                    SetVisualWarp(1f, 1f);
                    tp.ScanNow();
                    phase = Phase.Done;
                }
            }
        }

        public override void Exit()
        {
            SetVisualWarp(1f, 1f);
        }

        void SetVisualWarp(float xz, float y)
        {
            if (enemy.visualRoot != null)
                enemy.visualRoot.localScale = new Vector3(xz, y, xz);
        }
    }
}

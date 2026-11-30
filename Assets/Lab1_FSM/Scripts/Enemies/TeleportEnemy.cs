using UnityEngine;

namespace Lab1.FSM
{
    /// <summary>
    /// Тип №2 — телепортирующийся противник (Phase Stalker).
    /// Обнаружение: периодическое круговое сканирование 360° радиусом 1 м (RadialScanSensor).
    /// После захвата цели отслеживает её в пределах trackingRange при прямой видимости.
    /// Дополнен состоянием Teleport (Chase -> Teleport при бегстве игрока; Search -> Teleport к последней точке).
    /// </summary>
    [RequireComponent(typeof(RadialScanSensor), typeof(TeleportAbility))]
    public class TeleportEnemy : EnemyBase
    {
        [Header("Телепортер")]
        public float trackingRange = 9f;
        public float teleportTriggerDistance = 2.8f;
        public float searchTeleportDistance = 2.2f;
        public float teleportChargeTime = 0.32f;
        public float teleportAppearTime = 0.24f;

        public RadialScanSensor Scanner { get; private set; }
        public TeleportAbility Ability { get; private set; }
        public TeleportState Teleport { get; private set; }

        public bool IsLocked { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            Scanner = GetComponent<RadialScanSensor>();
            Ability = GetComponent<TeleportAbility>();
        }

        protected override void BuildStates()
        {
            base.BuildStates();
            Teleport = new TeleportState(this);
        }

        protected override void BuildTransitions()
        {
            base.BuildTransitions();

            Fsm.AddTransition(Chase, Teleport,
                () => Ability.IsReady && DistanceToPlayer > teleportTriggerDistance,
                "игрок далеко, телепорт наперерез");

            Fsm.AddTransition(Search, Teleport,
                () => Ability.IsReady && !Search.ReachedLastKnownPosition &&
                      Direction8.FlatDistance(transform.position, LastKnownPlayerPosition) > searchTeleportDistance,
                "мгновенный прыжок к последней точке");

            Fsm.AddTransition(Teleport, Chase, () => Teleport.IsComplete && HasTarget,
                "телепорт завершён, цель в захвате");
            Fsm.AddTransition(Teleport, Search, () => Teleport.IsComplete,
                "телепорт завершён, поиск цели");
        }

        protected override void UpdatePerception()
        {
            if (!PlayerAlive || Player == null)
            {
                IsLocked = false;
                PlayerVisible = false;
                return;
            }

            if (Scanner.IsScanDue) ScanNow();

            if (IsLocked)
            {
                bool trackable = DistanceToPlayer <= trackingRange &&
                                 !LineOfSight.IsBlocked(transform.position + Vector3.up * 1.2f,
                                     Player.transform.position + Vector3.up * 1.0f);
                PlayerVisible = trackable;
                if (!trackable && Time.time - LastSeenTime > loseTargetDelay)
                    IsLocked = false;
            }
            else
            {
                PlayerVisible = false;
            }
        }

        public bool ScanNow()
        {
            bool found = Scanner.Scan(Player);
            if (found)
            {
                IsLocked = true;
                PlayerVisible = true;
                LastKnownPlayerPosition = Player.transform.position;
                LastSeenTime = Time.time;
            }
            return found;
        }
    }
}

using UnityEngine;

namespace Lab1.FSM
{
    public abstract class EnemyState : IState
    {
        protected readonly EnemyBase enemy;
        protected float timeInState;

        protected EnemyState(EnemyBase enemy) { this.enemy = enemy; }

        public abstract string Name { get; }

        public virtual void Enter() { timeInState = 0f; }
        public virtual void Tick(float deltaTime) { timeInState += deltaTime; }
        public virtual void Exit() { }
    }

    public class IdleState : EnemyState
    {
        public IdleState(EnemyBase enemy) : base(enemy) { }
        public override string Name => "Idle";
        public bool Finished => timeInState >= enemy.idleDuration;

        public override void Enter()
        {
            base.Enter();
            enemy.Stop();
        }
    }

    public class PatrolState : EnemyState
    {
        int index = -1;
        int visited;
        bool waiting;
        float waitTimer;

        public PatrolState(EnemyBase enemy) : base(enemy) { }
        public override string Name => "Patrol";
        public bool LoopCompleted { get; private set; }
        public int CurrentPointIndex => index;

        public override void Enter()
        {
            base.Enter();
            LoopCompleted = false;
            visited = 0;
            waiting = false;

            var pts = enemy.patrolPoints;
            if (pts == null || pts.Length == 0)
            {
                LoopCompleted = true;
                return;
            }

            index = NearestPointIndex();
            enemy.MoveTo(pts[index].position, enemy.patrolSpeed);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            var pts = enemy.patrolPoints;
            if (LoopCompleted || pts == null || pts.Length == 0) return;

            if (waiting)
            {
                waitTimer += dt;
                if (waitTimer >= enemy.patrolWaitTime)
                {
                    waiting = false;
                    index = (index + 1) % pts.Length;
                    enemy.MoveTo(pts[index].position, enemy.patrolSpeed);
                }
                return;
            }

            if (enemy.ReachedDestination)
            {
                visited++;
                enemy.Stop();
                if (visited > pts.Length)
                {
                    LoopCompleted = true;
                    return;
                }
                waiting = true;
                waitTimer = 0f;
            }
        }

        int NearestPointIndex()
        {
            var pts = enemy.patrolPoints;
            int best = 0;
            float bestDist = float.MaxValue;
            for (int i = 0; i < pts.Length; i++)
            {
                if (!pts[i]) continue;
                float d = Direction8.FlatDistance(enemy.transform.position, pts[i].position);
                if (d < bestDist) { bestDist = d; best = i; }
            }
            return best;
        }
    }

    public class ChaseState : EnemyState
    {
        const float RepathInterval = 0.08f;
        float repathTimer;

        public ChaseState(EnemyBase enemy) : base(enemy) { }
        public override string Name => "Chase";

        public override void Enter()
        {
            base.Enter();
            repathTimer = 0f;
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            repathTimer -= dt;
            if (repathTimer <= 0f)
            {
                repathTimer = RepathInterval;
                enemy.MoveTo(enemy.LastKnownPlayerPosition, enemy.chaseSpeed, enemy.attackRange * 0.72f);
            }

            if (enemy.PlayerVisible && enemy.Player != null)
                enemy.LookAt(enemy.Player.transform.position);
        }
    }

    public class AttackState : EnemyState
    {
        float windupTimer;

        public AttackState(EnemyBase enemy) : base(enemy) { }
        public override string Name => "Attack";
        public bool IsWindingUp { get; private set; }
        public bool CanLeave => !IsWindingUp;

        public override void Enter()
        {
            base.Enter();
            enemy.Stop();
            IsWindingUp = false;
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (enemy.Player != null) enemy.LookAt(enemy.Player.transform.position);

            if (!IsWindingUp && Time.time >= enemy.NextAttackTime)
            {
                IsWindingUp = true;
                windupTimer = 0f;
                enemy.RaiseAttackWindup();
            }

            if (IsWindingUp)
            {
                windupTimer += dt;
                if (windupTimer >= enemy.attackWindup)
                {
                    IsWindingUp = false;
                    enemy.NextAttackTime = Time.time + enemy.attackCooldown;
                    enemy.PerformAttackHit();
                }
            }
        }

        public override void Exit()
        {
            IsWindingUp = false;
        }
    }

    public class SearchState : EnemyState
    {
        enum Phase { MovingToLastKnown, LookingAround }

        Phase phase;
        float lookTimer;
        float baseYaw;

        public SearchState(EnemyBase enemy) : base(enemy) { }
        public override string Name => "Search";
        public bool Finished { get; private set; }
        public bool ReachedLastKnownPosition => phase == Phase.LookingAround;
        public string PhaseName => phase == Phase.MovingToLastKnown ? "идёт к последней точке" : "осматривается";

        public override void Enter()
        {
            base.Enter();
            Finished = false;
            phase = Phase.MovingToLastKnown;
            enemy.MoveTo(enemy.LastKnownPlayerPosition, enemy.searchSpeed, 0.2f);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);

            if (phase == Phase.MovingToLastKnown)
            {
                if (enemy.ReachedDestination)
                {
                    enemy.Stop();
                    phase = Phase.LookingAround;
                    lookTimer = 0f;
                    baseYaw = enemy.transform.eulerAngles.y;
                }
            }
            else
            {
                lookTimer += dt;
                float t = lookTimer / Mathf.Max(0.01f, enemy.searchLookDuration);
                float yaw = baseYaw + Mathf.Sin(t * Mathf.PI * 2f) * enemy.searchLookAngle;
                enemy.LookAtYaw(yaw);
                if (lookTimer >= enemy.searchLookDuration) Finished = true;
            }

            if (timeInState >= enemy.searchMaxDuration) Finished = true;
        }
    }
}

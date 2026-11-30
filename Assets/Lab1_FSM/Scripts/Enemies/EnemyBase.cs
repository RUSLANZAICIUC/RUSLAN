using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Lab1.FSM
{
    /// <summary>
    /// Базовый контроллер вражеского NPC с NavMeshAgent и конечным автоматом состояний:
    /// Idle -> Patrol -> Chase -> Attack, а также Chase -> Search -> Patrol.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public abstract class EnemyBase : MonoBehaviour
    {
        public static readonly List<EnemyBase> All = new List<EnemyBase>();
        public static event Action<EnemyBase, IState, IState, string> AnyStateChanged;

        [Header("Общее")]
        public string displayName = "Enemy";
        public Transform[] patrolPoints;
        public float idleDuration = 2f;
        public float patrolWaitTime = 0.5f;
        public Transform visualRoot;

        [Header("Перемещение")]
        public float patrolSpeed = 2.3f;
        public float chaseSpeed = 3.8f;
        public float searchSpeed = 2.9f;
        public float turnSpeed = 540f;

        [Header("Атака")]
        public float attackRange = 1.6f;
        public float attackCooldown = 1.0f;
        public float attackWindup = 0.28f;
        public int attackDamage = 10;

        [Header("Поиск")]
        public float searchLookDuration = 4f;
        public float searchMaxDuration = 12f;
        public float searchLookAngle = 110f;

        [Header("Память")]
        public float loseTargetDelay = 0.65f;

        public NavMeshAgent Agent { get; private set; }
        public PlayerController Player { get; private set; }
        public PlayerHealth PlayerHealth { get; private set; }
        public StateMachine Fsm { get; private set; }

        public bool PlayerVisible { get; protected set; }
        public Vector3 LastKnownPlayerPosition { get; protected set; }
        public float LastSeenTime { get; protected set; } = -999f;
        public float NextAttackTime { get; set; }

        public IdleState Idle { get; private set; }
        public PatrolState Patrol { get; private set; }
        public ChaseState Chase { get; private set; }
        public AttackState Attack { get; private set; }
        public SearchState Search { get; private set; }

        public event Action AttackWindupStarted;
        public event Action<bool> AttackPerformed;

        public bool PlayerAlive => PlayerHealth != null && PlayerHealth.IsAlive;
        public bool HasTarget => PlayerAlive && Time.time - LastSeenTime <= loseTargetDelay;
        public float DistanceToPlayer => Player != null
            ? Direction8.FlatDistance(transform.position, Player.transform.position)
            : float.PositiveInfinity;
        public bool PlayerInAttackRange => PlayerAlive && DistanceToPlayer <= attackRange;
        public string StateName => Fsm != null && Fsm.Current != null ? Fsm.Current.Name : "-";
        public bool IsWindingUp => Attack != null && Attack.IsWindingUp;

        public bool IsMoving
        {
            get
            {
                if (Agent == null) return false;
                Vector3 v = Agent.velocity;
                v.y = 0f;
                return v.sqrMagnitude > 0.04f;
            }
        }

        public Vector3 Heading
        {
            get
            {
                if (IsMoving)
                {
                    Vector3 v = Agent.velocity;
                    v.y = 0f;
                    return v.normalized;
                }
                return transform.forward;
            }
        }

        Vector3? lookPoint;
        float? desiredYaw;

        protected virtual void Awake()
        {
            Agent = GetComponent<NavMeshAgent>();
            Agent.updateRotation = false;
            Agent.autoBraking = true;
        }

        protected virtual void OnEnable() => All.Add(this);
        protected virtual void OnDisable() => All.Remove(this);

        public void SetPlayer(PlayerController player)
        {
            Player = player;
            PlayerHealth = player != null ? player.GetComponent<PlayerHealth>() : null;
        }

        protected virtual void Start()
        {
            if (Player == null) SetPlayer(FindAnyObjectByType<PlayerController>());
            LastKnownPlayerPosition = transform.position;

            Fsm = new StateMachine();
            Fsm.StateChanged += (from, to, reason) => AnyStateChanged?.Invoke(this, from, to, reason);

            BuildStates();
            BuildTransitions();
            Fsm.SetInitialState(Idle);
        }

        protected virtual void BuildStates()
        {
            Idle = new IdleState(this);
            Patrol = new PatrolState(this);
            Chase = new ChaseState(this);
            Attack = new AttackState(this);
            Search = new SearchState(this);
        }

        protected virtual void BuildTransitions()
        {
            Fsm.AddTransition(Idle, Chase, () => PlayerVisible, "игрок обнаружен");
            Fsm.AddTransition(Idle, Patrol, () => Idle.Finished, "время ожидания истекло");

            Fsm.AddTransition(Patrol, Chase, () => PlayerVisible, "игрок обнаружен");
            Fsm.AddTransition(Patrol, Idle, () => Patrol.LoopCompleted, "маршрут пройден");

            Fsm.AddTransition(Chase, Attack, () => PlayerVisible && PlayerInAttackRange, "цель в радиусе атаки");
            Fsm.AddTransition(Chase, Search, () => !HasTarget, "игрок потерян");

            Fsm.AddTransition(Attack, Search, () => !HasTarget && Attack.CanLeave, "игрок потерян");
            Fsm.AddTransition(Attack, Chase, () => Attack.CanLeave && DistanceToPlayer > attackRange + 0.35f,
                "цель вышла из зоны удара");

            Fsm.AddTransition(Search, Chase, () => PlayerVisible, "игрок обнаружен повторно");
            Fsm.AddTransition(Search, Patrol, () => Search.Finished, "поиск не дал результата");
        }

        protected abstract void UpdatePerception();

        protected virtual void Update()
        {
            if (Fsm == null) return;

            UpdatePerception();
            if (PlayerVisible && Player != null)
            {
                LastKnownPlayerPosition = Player.transform.position;
                LastSeenTime = Time.time;
            }

            Fsm.Tick(Time.deltaTime);
            UpdateRotation(Time.deltaTime);
        }

        public void MoveTo(Vector3 destination, float speed, float stoppingDistance = 0.1f)
        {
            if (!Agent.isOnNavMesh) return;
            Agent.isStopped = false;
            Agent.speed = speed;
            Agent.stoppingDistance = stoppingDistance;
            Agent.SetDestination(destination);
        }

        public void Stop()
        {
            if (!Agent.isOnNavMesh) return;
            Agent.isStopped = true;
            Agent.ResetPath();
            Agent.velocity = Vector3.zero;
        }

        public bool ReachedDestination
        {
            get
            {
                if (!Agent.isOnNavMesh) return true;
                if (Agent.pathPending) return false;
                if (!Agent.hasPath) return true;
                return Agent.remainingDistance <= Agent.stoppingDistance + 0.12f;
            }
        }

        public void LookAt(Vector3 point) => lookPoint = point;
        public void LookAtYaw(float yaw) => desiredYaw = yaw;

        void UpdateRotation(float dt)
        {
            Quaternion? target = null;

            if (desiredYaw.HasValue)
            {
                target = Quaternion.Euler(0f, desiredYaw.Value, 0f);
            }
            else
            {
                Vector3 dir = Vector3.zero;
                if (lookPoint.HasValue) dir = lookPoint.Value - transform.position;
                else if (IsMoving) dir = Agent.velocity;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.0001f) target = Quaternion.LookRotation(dir);
            }

            if (target.HasValue)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target.Value, turnSpeed * dt);

            lookPoint = null;
            desiredYaw = null;
        }

        internal void RaiseAttackWindup() => AttackWindupStarted?.Invoke();

        internal void PerformAttackHit()
        {
            bool hit = PlayerAlive && DistanceToPlayer <= attackRange + 0.25f;
            if (hit) PlayerHealth.TakeDamage(attackDamage, transform.position);
            AttackPerformed?.Invoke(hit);
        }

        public static Color ColorForState(string stateName)
        {
            switch (stateName)
            {
                case "Idle": return new Color(0.43f, 0.50f, 0.58f);
                case "Patrol": return new Color(0.11f, 0.91f, 0.71f);
                case "Chase": return new Color(1.00f, 0.55f, 0.10f);
                case "Attack": return new Color(1.00f, 0.16f, 0.31f);
                case "Search": return new Color(1.00f, 0.88f, 0.26f);
                case "Teleport": return new Color(0.77f, 0.30f, 1.00f);
                default: return Color.white;
            }
        }

        protected virtual void OnDrawGizmosSelected()
        {
            if (patrolPoints != null && patrolPoints.Length > 1)
            {
                Gizmos.color = new Color(0.11f, 0.91f, 0.71f);
                for (int i = 0; i < patrolPoints.Length; i++)
                {
                    var a = patrolPoints[i];
                    var b = patrolPoints[(i + 1) % patrolPoints.Length];
                    if (a && b) Gizmos.DrawLine(a.position, b.position);
                }
            }

            Gizmos.color = new Color(1f, 0.2f, 0.35f);
            Gizmos.DrawWireSphere(transform.position, attackRange);

            if (Application.isPlaying)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawSphere(LastKnownPlayerPosition + Vector3.up * 0.1f, 0.2f);
            }
        }
    }
}

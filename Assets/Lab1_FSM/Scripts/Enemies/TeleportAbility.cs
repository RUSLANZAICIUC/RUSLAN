using System;
using UnityEngine;
using UnityEngine.AI;

namespace Lab1.FSM
{
    /// <summary>
    /// Способность телепортации с ограничениями:
    /// перезарядка, максимальная дистанция, расчёт точки перехвата и запрет телепорта в препятствия.
    /// </summary>
    public class TeleportAbility : MonoBehaviour
    {
        public float cooldown = 4.5f;
        public float maxDistance = 6.5f;
        public float distanceFromTarget = 1.25f;
        public float clearanceRadius = 0.45f;
        public float clearanceHeight = 2f;

        readonly Collider[] overlap = new Collider[16];
        float readyTime;

        public bool IsReady => Time.time >= readyTime;
        public float CooldownRemaining => Mathf.Max(0f, readyTime - Time.time);
        public float CooldownProgress => cooldown > 0.01f ? 1f - Mathf.Clamp01(CooldownRemaining / cooldown) : 1f;
        public int UseCount { get; private set; }

        public event Action<Vector3, Vector3> Teleported;

        void Start()
        {
            readyTime = Time.time + cooldown * 0.4f;
        }

        public bool TryFindDestination(Vector3 target, Vector3 targetVelocity, bool requireLineOfSight, out Vector3 destination)
        {
            Vector3 from = transform.position;
            Vector3 toTarget = target - from;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;
            Vector3 dirToTarget = dist > 0.01f ? toTarget / dist : transform.forward;

            targetVelocity.y = 0f;
            if (targetVelocity.sqrMagnitude > 0.25f)
            {
                Vector3 ahead = target + targetVelocity.normalized * distanceFromTarget;
                if (Validate(ahead, target, requireLineOfSight, out destination)) return true;
            }

            Vector3 ideal = dist - distanceFromTarget <= maxDistance
                ? target - dirToTarget * distanceFromTarget
                : from + dirToTarget * maxDistance;
            if (Validate(ideal, target, requireLineOfSight, out destination)) return true;

            for (float r = 0.6f; r <= 2.4f; r += 0.6f)
            {
                for (int k = 0; k < 12; k++)
                {
                    Vector3 offset = Quaternion.Euler(0f, k * 30f, 0f) * Vector3.forward * r;
                    if (Validate(ideal + offset, target, requireLineOfSight, out destination)) return true;
                }
            }

            destination = from;
            return false;
        }

        public bool Validate(Vector3 point, Vector3 target, bool requireLineOfSight, out Vector3 destination)
        {
            destination = point;

            if (!NavMesh.SamplePosition(point, out NavMeshHit hit, 0.55f, NavMesh.AllAreas))
                return false;
            destination = hit.position;

            if (Direction8.FlatDistance(transform.position, destination) > maxDistance)
                return false;

            Vector3 bottom = destination + Vector3.up * (clearanceRadius + 0.1f);
            Vector3 top = destination + Vector3.up * (clearanceHeight - clearanceRadius);
            int n = Physics.OverlapCapsuleNonAlloc(bottom, top, clearanceRadius, overlap, Physics.AllLayers,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (overlap[i].transform.IsChildOf(transform)) continue;
                return false;
            }

            if (requireLineOfSight &&
                LineOfSight.IsBlocked(destination + Vector3.up * 1.2f, target + Vector3.up * 1.0f))
                return false;

            return true;
        }

        public void Use(Vector3 destination, NavMeshAgent agent)
        {
            Vector3 from = transform.position;
            if (agent != null && agent.isOnNavMesh) agent.Warp(destination);
            else transform.position = destination;
            readyTime = Time.time + cooldown;
            UseCount++;
            Teleported?.Invoke(from, destination);
        }

        public void DelayRetry(float seconds) => readyTime = Time.time + seconds;

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.77f, 0.30f, 1f, 0.65f);
            Gizmos.DrawWireSphere(transform.position, maxDistance);
        }
    }
}

using UnityEngine;

namespace Lab1.FSM
{
    /// <summary>
    /// Направленное поле зрения (180°) для обычного врага.
    /// Цель обнаружена только при выполнении всех условий:
    /// 1) дистанция <= viewRadius;
    /// 2) угол к направлению взгляда <= viewAngle / 2;
    /// 3) прямая видимость (Raycast) не перекрыта препятствием.
    /// </summary>
    public class FieldOfViewSensor : MonoBehaviour
    {
        [Tooltip("Дальность обнаружения, м")]
        public float viewRadius = 8f;

        [Range(1f, 360f), Tooltip("Угол обзора, градусы")]
        public float viewAngle = 180f;

        [Tooltip("Высота глаз NPC")]
        public float eyeHeight = 1.35f;

        [Tooltip("Высота точки прицеливания на игроке")]
        public float targetHeight = 1.0f;

        public float LastDistance { get; private set; }
        public float LastAngle { get; private set; }
        public bool LastInRange { get; private set; }
        public bool LastInAngle { get; private set; }
        public bool LastHasLineOfSight { get; private set; }

        public Vector3 EyePosition => transform.position + Vector3.up * eyeHeight;

        public bool CanSee(Vector3 targetPosition)
        {
            Vector3 toTarget = targetPosition - transform.position;
            toTarget.y = 0f;

            LastDistance = toTarget.magnitude;
            LastAngle = LastDistance > 0.001f ? Vector3.Angle(transform.forward, toTarget) : 0f;
            LastInRange = LastDistance <= viewRadius;
            LastInAngle = LastAngle <= viewAngle * 0.5f;

            LastHasLineOfSight = LastInRange && LastInAngle &&
                                 !LineOfSight.IsBlocked(EyePosition, targetPosition + Vector3.up * targetHeight);

            return LastInRange && LastInAngle && LastHasLineOfSight;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.65f);
            Vector3 p = transform.position + Vector3.up * 0.05f;
            Vector3 left = Quaternion.Euler(0f, -viewAngle * 0.5f, 0f) * transform.forward;
            Vector3 right = Quaternion.Euler(0f, viewAngle * 0.5f, 0f) * transform.forward;
            Gizmos.DrawLine(p, p + left * viewRadius);
            Gizmos.DrawLine(p, p + right * viewRadius);

            const int steps = 32;
            Vector3 prev = p + left * viewRadius;
            for (int i = 1; i <= steps; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, -viewAngle * 0.5f + viewAngle * i / steps, 0f) * transform.forward;
                Vector3 next = p + dir * viewRadius;
                Gizmos.DrawLine(prev, next);
                prev = next;
            }
        }
    }
}

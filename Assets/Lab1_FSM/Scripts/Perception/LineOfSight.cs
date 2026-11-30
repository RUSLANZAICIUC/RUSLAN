using System.Collections.Generic;
using UnityEngine;

namespace Lab1.FSM
{
    /// <summary>
    /// Проверка прямой видимости (Line of Sight) с помощью Raycast.
    /// Коллайдеры персонажей (игрока и врагов) игнорируются; все остальные коллайдеры считаются препятствиями.
    /// </summary>
    public static class LineOfSight
    {
        static readonly RaycastHit[] Hits = new RaycastHit[32];
        static readonly Dictionary<Collider, bool> CharacterCache = new Dictionary<Collider, bool>();

        public static bool IsBlocked(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            float dist = d.magnitude;
            if (dist < 0.001f) return false;
            return Raycast(from, d / dist, dist, out _);
        }

        public static bool Raycast(Vector3 origin, Vector3 direction, float maxDistance, out float hitDistance)
        {
            int count = Physics.RaycastNonAlloc(origin, direction, Hits, maxDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            hitDistance = maxDistance;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                if (IsCharacter(Hits[i].collider)) continue;
                if (Hits[i].distance < hitDistance)
                {
                    hitDistance = Hits[i].distance;
                    found = true;
                }
            }
            return found;
        }

        public static bool IsCharacter(Collider c)
        {
            if (c == null) return false;
            if (CharacterCache.TryGetValue(c, out bool result)) return result;
            result = c.GetComponentInParent<EnemyBase>() != null || c.GetComponentInParent<PlayerController>() != null;
            CharacterCache[c] = result;
            return result;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() => CharacterCache.Clear();
    }
}

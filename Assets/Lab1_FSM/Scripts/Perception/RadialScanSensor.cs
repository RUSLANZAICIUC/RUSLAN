using System;
using UnityEngine;

namespace Lab1.FSM
{
    /// <summary>
    /// Периодическое круговое (360°) сканирование пространства для телепортирующегося врага.
    /// Согласно заданию: угол обзора 360°, радиус обнаружения по умолчанию 1 м,
    /// периодичность задаётся параметром scanInterval.
    /// </summary>
    public class RadialScanSensor : MonoBehaviour
    {
        [Tooltip("Радиус сканирования, м (по ТЗ: 1 м)")]
        public float scanRadius = 1f;

        [Tooltip("Периодичность сканирования, с")]
        public float scanInterval = 0.85f;

        [Tooltip("Высота центра сферы сканирования")]
        public float scanHeight = 1.0f;

        readonly Collider[] buffer = new Collider[16];

        public float NextScanTime { get; private set; }
        public float LastScanTime { get; private set; } = -999f;
        public bool LastScanFound { get; private set; }
        public int ScanCount { get; private set; }
        public float TimeToNextScan => Mathf.Max(0f, NextScanTime - Time.time);
        public Vector3 Center => transform.position + Vector3.up * scanHeight;

        public event Action<bool> Scanned;

        void Start()
        {
            NextScanTime = Time.time + UnityEngine.Random.Range(0f, scanInterval * 0.5f);
        }

        public bool IsScanDue => Time.time >= NextScanTime;

        public bool Scan(PlayerController player)
        {
            LastScanTime = Time.time;
            NextScanTime = Time.time + scanInterval;
            ScanCount++;

            bool found = false;
            if (player != null)
            {
                int n = Physics.OverlapSphereNonAlloc(Center, scanRadius, buffer, Physics.AllLayers,
                    QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    var pc = buffer[i].GetComponentInParent<PlayerController>();
                    if (pc != player) continue;
                    if (!LineOfSight.IsBlocked(Center, player.transform.position + Vector3.up * scanHeight))
                    {
                        found = true;
                        break;
                    }
                }
            }

            LastScanFound = found;
            Scanned?.Invoke(found);
            return found;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.95f, 1f, 0.75f);
            Gizmos.DrawWireSphere(Center, scanRadius);
        }
    }
}

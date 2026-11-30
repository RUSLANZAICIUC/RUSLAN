using UnityEngine;

namespace Lab1.FSM
{
    /// <summary>
    /// Тип №1 — обычный противник (Sentinel Bot).
    /// Обнаружение: направленное поле зрения 180° + Raycast.
    /// Перемещение: свободное (8+ направлений) через NavMeshAgent.
    /// </summary>
    [RequireComponent(typeof(FieldOfViewSensor))]
    public class NormalEnemy : EnemyBase
    {
        public FieldOfViewSensor Sensor { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            Sensor = GetComponent<FieldOfViewSensor>();
        }

        protected override void UpdatePerception()
        {
            PlayerVisible = PlayerAlive && Player != null && Sensor.CanSee(Player.transform.position);
        }
    }
}

using UnityEngine;
using UnityEngine.InputSystem;

namespace Lab1.FSM
{
    /// <summary>
    /// Тактическая 3D-камера под углом (58°): показывает всю арену целиком
    /// и позволяет переключаться (клавиша C) в режим слежения за игроком.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFit : MonoBehaviour
    {
        public Vector2 arenaSize = new Vector2(31f, 21f);
        public float pitchAngle = 58f;
        public float followDistance = 17f;
        [Range(0.5f, 1f)] public float usableFraction = 0.88f;

        public bool FollowPlayer { get; private set; }

        Camera cam;
        Transform player;

        void Awake()
        {
            cam = GetComponent<Camera>();
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k != null && k.cKey.wasPressedThisFrame)
                FollowPlayer = !FollowPlayer;
        }

        void LateUpdate()
        {
            if (player == null)
            {
                var pc = FindAnyObjectByType<PlayerController>();
                if (pc != null) player = pc.transform;
            }

            Quaternion rot = Quaternion.Euler(pitchAngle, 0f, 0f);
            Vector3 back = rot * Vector3.back;

            Vector3 targetPos;
            if (FollowPlayer && player != null)
            {
                targetPos = player.position + back * followDistance;
            }
            else
            {
                float halfFovRad = cam.fieldOfView * 0.5f * Mathf.Deg2Rad;
                float tanHalf = Mathf.Tan(halfFovRad);
                float aspect = Mathf.Max(0.2f, cam.aspect);
                float sinPitch = Mathf.Sin(pitchAngle * Mathf.Deg2Rad);

                float distByHeight = (arenaSize.y * 0.5f * sinPitch) / (usableFraction * tanHalf);
                float distByWidth = (arenaSize.x * 0.5f) / (usableFraction * aspect * tanHalf);
                float dist = Mathf.Max(distByHeight, distByWidth) + 2f;

                Vector3 center = new Vector3(0f, 0f, -0.8f);
                targetPos = center + back * dist;
            }

            transform.position = Vector3.Lerp(transform.position, targetPos, 1f - Mathf.Exp(-8f * Time.deltaTime));
            transform.rotation = rot;
        }
    }
}

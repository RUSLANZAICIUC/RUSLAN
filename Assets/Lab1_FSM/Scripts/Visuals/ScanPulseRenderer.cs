using UnityEngine;

namespace Lab1.FSM
{
    /// <summary>
    /// Визуализация 360°-сканера (кольцо радиусом scanRadius + импульс)
    /// и фазовых эффектов телепортации (энергетические столбы, кольца и дуга перемещения).
    /// </summary>
    public class ScanPulseRenderer : MonoBehaviour
    {
        public RadialScanSensor sensor;
        public TeleportAbility ability;
        public int segments = 48;
        public float pulseDuration = 0.45f;
        public Color idleColor = new Color(0.18f, 0.90f, 1f, 0.6f);
        public Color foundColor = new Color(1f, 0.16f, 0.31f, 0.95f);
        public Color teleportColor = new Color(0.77f, 0.30f, 1f, 0.9f);

        LineRenderer ring;
        LineRenderer pulse;
        float pulseTimer = 999f;
        bool pulseFound;

        void Start()
        {
            if (sensor == null) sensor = GetComponent<RadialScanSensor>();
            if (ability == null) ability = GetComponent<TeleportAbility>();

            ring = CreateRing("ScanRing", 0.055f);
            pulse = CreateRing("ScanPulse", 0.09f);
            SetRadius(ring, sensor.scanRadius);
            pulse.enabled = false;

            sensor.Scanned += OnScanned;
            if (ability != null) ability.Teleported += OnTeleported;
        }

        void OnDestroy()
        {
            if (sensor != null) sensor.Scanned -= OnScanned;
            if (ability != null) ability.Teleported -= OnTeleported;
        }

        LineRenderer CreateRing(string name, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.up * 0.07f;
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = true;
            lr.positionCount = segments;
            lr.widthMultiplier = width;
            lr.sharedMaterial = MaterialUtil.Unlit(Color.white);
            lr.startColor = idleColor;
            lr.endColor = idleColor;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return lr;
        }

        void SetRadius(LineRenderer lr, float r)
        {
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                lr.SetPosition(i, new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r));
            }
        }

        void OnScanned(bool found)
        {
            pulseTimer = 0f;
            pulseFound = found;
            pulse.enabled = true;
        }

        void OnTeleported(Vector3 from, Vector3 to)
        {
            FadeAndDestroy.SpawnPillar(from, teleportColor, 0.55f, 2.8f, 0.45f);
            FadeAndDestroy.SpawnPillar(to, teleportColor, 0.65f, 3.0f, 0.45f);
            FadeAndDestroy.SpawnRing(from + Vector3.up * 0.1f, teleportColor, 0.4f, 2.1f, 0.45f);
            FadeAndDestroy.SpawnRing(to + Vector3.up * 0.1f, teleportColor, 1.8f, 0.35f, 0.45f);
            FadeAndDestroy.SpawnLine(from + Vector3.up * 1.1f, to + Vector3.up * 1.1f, teleportColor, 0.14f, 0.55f);
        }

        void LateUpdate()
        {
            SetRadius(ring, sensor.scanRadius);
            Color rc = sensor.LastScanFound && Time.time - sensor.LastScanTime < 0.5f ? foundColor : idleColor;
            ring.startColor = rc;
            ring.endColor = rc;

            if (pulse.enabled)
            {
                pulseTimer += Time.deltaTime;
                float k = Mathf.Clamp01(pulseTimer / pulseDuration);
                SetRadius(pulse, Mathf.Lerp(0.1f, sensor.scanRadius * 1.2f, k));
                Color c = pulseFound ? foundColor : idleColor;
                c.a *= 1f - k * 0.75f;
                pulse.startColor = c;
                pulse.endColor = c;
                if (k >= 1f) pulse.enabled = false;
            }
        }
    }
}

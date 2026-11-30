using UnityEngine;

namespace Lab1.FSM
{
    /// <summary>
    /// Рисует радарный конус поля зрения (180°) на полу и внешний контур,
    /// обрезаемые препятствиями по Raycast.
    /// </summary>
    public class VisionConeRenderer : MonoBehaviour
    {
        public FieldOfViewSensor sensor;
        public EnemyBase enemy;
        public int segments = 64;
        public float height = 0.05f;
        public float alpha = 0.22f;

        Mesh mesh;
        Transform cone;
        LineRenderer border;
        Vector3[] vertices;
        Color[] colors;

        void Start()
        {
            if (sensor == null) sensor = GetComponent<FieldOfViewSensor>();
            if (enemy == null) enemy = GetComponent<EnemyBase>();

            var go = new GameObject("VisionCone");
            cone = go.transform;
            cone.SetParent(transform, false);

            mesh = new Mesh { name = "VisionCone" };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = MaterialUtil.Unlit(Color.white);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            vertices = new Vector3[segments + 2];
            colors = new Color[segments + 2];
            var tris = new int[segments * 3];
            for (int i = 0; i < segments; i++)
            {
                tris[i * 3] = 0;
                tris[i * 3 + 1] = i + 1;
                tris[i * 3 + 2] = i + 2;
            }
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.triangles = tris;

            var borderGo = new GameObject("VisionBorder");
            borderGo.transform.SetParent(cone, false);
            border = borderGo.AddComponent<LineRenderer>();
            border.useWorldSpace = false;
            border.loop = true;
            border.positionCount = segments + 2;
            border.widthMultiplier = 0.055f;
            border.sharedMaterial = MaterialUtil.Unlit(Color.white);
            border.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void LateUpdate()
        {
            if (sensor == null || mesh == null) return;

            float half = sensor.viewAngle * 0.5f;
            Vector3 eye = sensor.EyePosition;
            Vector3 origin = transform.position + Vector3.up * height;

            vertices[0] = cone.InverseTransformPoint(origin);
            for (int i = 0; i <= segments; i++)
            {
                float a = -half + sensor.viewAngle * i / segments;
                Vector3 dir = Quaternion.Euler(0f, a, 0f) * transform.forward;
                float d = sensor.viewRadius;
                if (LineOfSight.Raycast(eye, dir, d, out float hit)) d = hit;
                vertices[i + 1] = cone.InverseTransformPoint(origin + dir * d);
            }

            Color c = enemy != null ? EnemyBase.ColorForState(enemy.StateName) : Color.yellow;
            Color center = c; center.a = alpha * 1.35f;
            Color edge = c; edge.a = alpha * 0.45f;
            colors[0] = center;
            for (int i = 1; i < colors.Length; i++) colors[i] = edge;

            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.RecalculateBounds();

            if (border != null)
            {
                for (int i = 0; i < vertices.Length; i++)
                    border.SetPosition(i, vertices[i] + Vector3.up * 0.01f);
                Color bc = c;
                bc.a = 0.72f;
                border.startColor = bc;
                border.endColor = bc;
            }
        }
    }
}

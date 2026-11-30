using UnityEngine;

namespace Lab1.FSM
{
    public static class MaterialUtil
    {
        static Shader unlitShader;
        static Shader urpLitShader;
        static Shader urpUnlitShader;

        public static void SetColor(Material m, Color c)
        {
            if (m == null) return;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.IsKeywordEnabled("_EMISSION") && m.HasProperty("_EmissionColor"))
                m.SetColor("_EmissionColor", c * 1.4f);
        }

        public static Material Paint(GameObject go, Color c, float smoothness = 0.45f, float metallic = 0.15f)
        {
            var r = go.GetComponent<Renderer>();
            if (r == null) return null;
            var m = CreateLit(c, smoothness, metallic);
            r.sharedMaterial = m;
            return m;
        }

        public static Material PaintEmissive(GameObject go, Color c, float intensity = 1.6f)
        {
            var r = go.GetComponent<Renderer>();
            if (r == null) return null;
            var m = CreateLit(c, 0.7f, 0.2f);
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * intensity);
            r.sharedMaterial = m;
            return m;
        }

        public static Material CreateLit(Color c, float smoothness = 0.45f, float metallic = 0.15f)
        {
            if (urpLitShader == null) urpLitShader = Shader.Find("Universal Render Pipeline/Lit");
            Shader s = urpLitShader != null ? urpLitShader : Shader.Find("Standard");
            var m = new Material(s);
            SetColor(m, c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            return m;
        }

        public static Material Unlit(Color c)
        {
            if (unlitShader == null) unlitShader = Shader.Find("Sprites/Default");
            return new Material(unlitShader) { color = c };
        }

        public static Material CreateGridFloorMaterial(Color baseBg, Color majorGrid, Color minorGrid, float tilingX, float tilingZ)
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            tex.anisoLevel = 8;

            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isMajor = x < 3 || y < 3;
                    bool isMinor = !isMajor && (Mathf.Abs(x - size / 2) < 1 || Mathf.Abs(y - size / 2) < 1);
                    bool isCornerDot = (x < 7 && y < 7);

                    Color col = baseBg;
                    if (isMinor) col = minorGrid;
                    if (isMajor) col = majorGrid;
                    if (isCornerDot) col = Color.Lerp(majorGrid, Color.white, 0.25f);
                    pixels[y * size + x] = col;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(true, true);

            var m = CreateLit(Color.white, 0.25f, 0.1f);
            if (m.HasProperty("_BaseMap"))
            {
                m.SetTexture("_BaseMap", tex);
                m.SetTextureScale("_BaseMap", new Vector2(tilingX, tilingZ));
            }
            else if (m.HasProperty("_MainTex"))
            {
                m.SetTexture("_MainTex", tex);
                m.SetTextureScale("_MainTex", new Vector2(tilingX, tilingZ));
            }
            return m;
        }

        public static Material CreateEmissiveUnlit(Color c)
        {
            if (urpUnlitShader == null) urpUnlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            Shader s = urpUnlitShader != null ? urpUnlitShader : Shader.Find("Sprites/Default");
            var m = new Material(s);
            SetColor(m, c);
            return m;
        }
    }

    public class FadeAndDestroy : MonoBehaviour
    {
        public float lifetime = 0.5f;
        public float startScale = 1f;
        public float endScale = 0f;
        public Vector3 scaleAxis = Vector3.one;
        public Color color = Color.white;

        Material mat;
        LineRenderer line;
        float t;

        void Start()
        {
            var r = GetComponent<Renderer>();
            if (r != null) mat = r.material;
            line = GetComponent<LineRenderer>();
        }

        void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / Mathf.Max(0.001f, lifetime));
            Color c = color;
            c.a *= 1f - k;

            if (line != null)
            {
                line.startColor = c;
                line.endColor = c;
            }
            else
            {
                if (mat != null) MaterialUtil.SetColor(mat, c);
                float s = Mathf.Lerp(startScale, endScale, k);
                transform.localScale = new Vector3(
                    scaleAxis.x > 0f ? s * scaleAxis.x : transform.localScale.x,
                    scaleAxis.y > 0f ? s * scaleAxis.y : transform.localScale.y,
                    scaleAxis.z > 0f ? s * scaleAxis.z : transform.localScale.z);
            }

            if (t >= lifetime) Destroy(gameObject);
        }

        public static void SpawnSphere(Vector3 position, Color color, float startScale, float endScale, float lifetime)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "FX_Sphere";
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.position = position;
            go.transform.localScale = Vector3.one * startScale;
            go.GetComponent<Renderer>().sharedMaterial = MaterialUtil.Unlit(color);
            var f = go.AddComponent<FadeAndDestroy>();
            f.lifetime = lifetime;
            f.startScale = startScale;
            f.endScale = endScale;
            f.color = color;
        }

        public static void SpawnPillar(Vector3 position, Color color, float radius, float height, float lifetime)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "FX_Pillar";
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.position = position + Vector3.up * (height * 0.5f);
            go.transform.localScale = new Vector3(radius, height * 0.5f, radius);
            go.GetComponent<Renderer>().sharedMaterial = MaterialUtil.Unlit(color);
            var f = go.AddComponent<FadeAndDestroy>();
            f.lifetime = lifetime;
            f.startScale = radius;
            f.endScale = 0.02f;
            f.scaleAxis = new Vector3(1f, 0f, 1f);
            f.color = color;
        }

        public static void SpawnRing(Vector3 position, Color color, float startRadius, float endRadius, float lifetime, int segments = 32)
        {
            var go = new GameObject("FX_Ring");
            go.transform.position = position;
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = true;
            lr.positionCount = segments;
            lr.widthMultiplier = 0.08f;
            lr.sharedMaterial = MaterialUtil.Unlit(Color.white);
            lr.startColor = color;
            lr.endColor = color;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                lr.SetPosition(i, new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)));
            }
            var anim = go.AddComponent<RingExpandFade>();
            anim.startRadius = startRadius;
            anim.endRadius = endRadius;
            anim.lifetime = lifetime;
            anim.color = color;
            anim.line = lr;
        }

        public static void SpawnLine(Vector3 a, Vector3 b, Color color, float width, float lifetime)
        {
            var go = new GameObject("FX_Line");
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.SetPosition(0, a);
            lr.SetPosition(1, b);
            lr.widthMultiplier = width;
            lr.sharedMaterial = MaterialUtil.Unlit(Color.white);
            lr.startColor = color;
            lr.endColor = color;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var f = go.AddComponent<FadeAndDestroy>();
            f.lifetime = lifetime;
            f.color = color;
        }
    }

    public class RingExpandFade : MonoBehaviour
    {
        public float startRadius = 0.3f;
        public float endRadius = 2.0f;
        public float lifetime = 0.4f;
        public Color color = Color.white;
        public LineRenderer line;
        float t;

        void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / Mathf.Max(0.001f, lifetime));
            float r = Mathf.Lerp(startRadius, endRadius, k);
            transform.localScale = new Vector3(r, 1f, r);
            if (line != null)
            {
                Color c = color;
                c.a *= 1f - k;
                line.startColor = c;
                line.endColor = c;
            }
            if (t >= lifetime) Destroy(gameObject);
        }
    }

    public class Spinner : MonoBehaviour
    {
        public Vector3 speed = new Vector3(0f, 140f, 0f);
        void Update() => transform.Rotate(speed * Time.deltaTime, Space.Self);
    }

    public class Bobber : MonoBehaviour
    {
        public float amplitude = 0.1f;
        public float frequency = 2.4f;
        Vector3 basePos;
        float offset;

        void Start()
        {
            basePos = transform.localPosition;
            offset = Random.Range(0f, Mathf.PI * 2f);
        }

        void Update()
        {
            float y = Mathf.Sin(Time.time * frequency + offset) * amplitude;
            transform.localPosition = basePos + new Vector3(0f, y, 0f);
        }
    }
}

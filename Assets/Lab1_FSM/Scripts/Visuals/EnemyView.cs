using UnityEngine;

namespace Lab1.FSM
{
    /// <summary>
    /// Диетическая визуализация состояния врага: светящееся ядро/вставки, поворотный бейдж
    /// состояния и 8-направленного курса (↑↗→↘↓↙←↖), а также эффекты замаха и удара.
    /// </summary>
    public class EnemyView : MonoBehaviour
    {
        public EnemyBase enemy;
        public Renderer[] accentRenderers;
        public Transform scaleTarget;
        public Vector3 labelOffset = new Vector3(0f, 2.75f, 0f);

        Material[] accentMaterials;
        TextMesh label;
        float windupFlash;
        float punch;
        Vector3 baseScale = Vector3.one;
        Camera mainCam;

        void Awake()
        {
            if (enemy == null) enemy = GetComponent<EnemyBase>();
        }

        void Start()
        {
            mainCam = Camera.main;

            if (accentRenderers != null)
            {
                accentMaterials = new Material[accentRenderers.Length];
                for (int i = 0; i < accentRenderers.Length; i++)
                {
                    if (accentRenderers[i] != null)
                        accentMaterials[i] = accentRenderers[i].material;
                }
            }

            if (scaleTarget != null) baseScale = scaleTarget.localScale;

            var labelGo = new GameObject("StateLabel");
            labelGo.transform.SetParent(transform, false);
            label = labelGo.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.font = font;
            labelGo.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            label.fontSize = 64;
            label.characterSize = 0.085f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.fontStyle = FontStyle.Bold;

            enemy.AttackWindupStarted += OnWindup;
            enemy.AttackPerformed += OnAttack;
        }

        void OnDestroy()
        {
            if (enemy == null) return;
            enemy.AttackWindupStarted -= OnWindup;
            enemy.AttackPerformed -= OnAttack;
        }

        void OnWindup() => windupFlash = enemy.attackWindup;

        void OnAttack(bool hit)
        {
            punch = 0.22f;
            if (hit && enemy.Player != null)
            {
                Vector3 a = transform.position + Vector3.up * 1.15f;
                Vector3 b = enemy.Player.transform.position + Vector3.up * 1.15f;
                Color strikeColor = new Color(1f, 0.16f, 0.31f, 1f);
                FadeAndDestroy.SpawnLine(a, b, strikeColor, 0.22f, 0.24f);
                FadeAndDestroy.SpawnSphere(b, strikeColor, 0.35f, 1.3f, 0.25f);
                FadeAndDestroy.SpawnRing(enemy.Player.transform.position + Vector3.up * 0.12f, strikeColor, 0.35f, 1.6f, 0.3f);
            }
        }

        void LateUpdate()
        {
            string state = enemy.StateName;
            Color c = EnemyBase.ColorForState(state);

            if (windupFlash > 0f)
            {
                windupFlash -= Time.deltaTime;
                c = Color.Lerp(c, Color.white, Mathf.PingPong(Time.time * 18f, 1f));
            }

            if (accentMaterials != null)
            {
                for (int i = 0; i < accentMaterials.Length; i++)
                    MaterialUtil.SetColor(accentMaterials[i], c);
            }

            if (scaleTarget != null)
            {
                punch = Mathf.Max(0f, punch - Time.deltaTime);
                float s = 1f + punch * 1.25f;
                scaleTarget.localScale = new Vector3(baseScale.x * s, baseScale.y, baseScale.z * s);
            }

            if (label != null)
            {
                if (mainCam == null) mainCam = Camera.main;
                label.transform.position = transform.position + labelOffset;
                if (mainCam != null) label.transform.rotation = mainCam.transform.rotation;
                label.text = $"{state.ToUpperInvariant()}  {Direction8.Arrow(enemy.Heading)} {Direction8.ShortName(enemy.Heading)}";
                label.color = c;
            }
        }
    }
}

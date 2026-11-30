using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Lab1.FSM
{
    /// <summary>
    /// Минималистичный HUD: полоса HP игрока и компактные плашки состояний NPC.
    /// Клавиши: Tab — скрыть/показать HUD, G — бессмертие, C — камера, R — рестарт.
    /// </summary>
    public class DemoHud : MonoBehaviour
    {
        PlayerHealth player;
        bool visible = true;
        float damageFlash;

        GUIStyle labelStyle;
        GUIStyle smallStyle;
        Texture2D whiteTex;
        Texture2D cardBgTex;

        void OnEnable() => EnemyBase.AnyStateChanged += OnStateChanged;

        void OnDisable()
        {
            EnemyBase.AnyStateChanged -= OnStateChanged;
            if (player != null) player.Damaged -= OnDamaged;
        }

        void Start()
        {
            player = FindAnyObjectByType<PlayerHealth>();
            if (player != null) player.Damaged += OnDamaged;
            whiteTex = Texture2D.whiteTexture;

            cardBgTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            cardBgTex.SetPixel(0, 0, new Color(0.04f, 0.07f, 0.11f, 0.80f));
            cardBgTex.Apply();
        }

        void OnDamaged(int amount, Vector3 source) => damageFlash = 0.35f;

        void OnStateChanged(EnemyBase enemy, IState from, IState to, string reason)
        {
            string fromName = from != null ? from.Name : "Start";
            Debug.Log($"[FSM] {enemy.displayName}: {fromName} -> {to.Name} ({reason})");
        }

        void Update()
        {
            damageFlash = Mathf.Max(0f, damageFlash - Time.unscaledDeltaTime);
            var k = Keyboard.current;
            if (k == null) return;

            if (k.tabKey.wasPressedThisFrame) visible = !visible;
            if (k.gKey.wasPressedThisFrame && player != null) player.invulnerable = !player.invulnerable;
            if (k.equalsKey.wasPressedThisFrame || k.numpadPlusKey.wasPressedThisFrame)
                Time.timeScale = Mathf.Min(2f, Time.timeScale + 0.25f);
            if (k.minusKey.wasPressedThisFrame || k.numpadMinusKey.wasPressedThisFrame)
                Time.timeScale = Mathf.Max(0.25f, Time.timeScale - 0.25f);
            if (k.rKey.wasPressedThisFrame)
            {
                Time.timeScale = 1f;
                var scene = SceneManager.GetActiveScene();
                SceneManager.LoadScene(scene.buildIndex >= 0 ? scene.buildIndex : 0);
            }
        }

        void EnsureStyles()
        {
            if (labelStyle != null) return;
            labelStyle = new GUIStyle(GUI.skin.label) { richText = true, fontSize = 13, fontStyle = FontStyle.Bold };
            labelStyle.normal.textColor = new Color(0.90f, 0.94f, 0.98f);
            smallStyle = new GUIStyle(GUI.skin.label) { richText = true, fontSize = 11 };
            smallStyle.normal.textColor = new Color(0.68f, 0.77f, 0.87f);
        }

        void OnGUI()
        {
            if (damageFlash > 0f)
            {
                GUI.color = new Color(1f, 0.1f, 0.25f, damageFlash * 0.55f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), whiteTex);
                GUI.color = Color.white;
            }

            if (!visible) return;

            float scale = Mathf.Clamp(Screen.height / 1000f, 0.75f, 2f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float w = Screen.width / scale;
            EnsureStyles();

            DrawPlayerCard();

            const float chipW = 230f;
            const float chipH = 34f;
            float y = 12f;
            foreach (var e in EnemyBase.All)
            {
                DrawEnemyChip(e, new Rect(w - chipW - 12f, y, chipW, chipH));
                y += chipH + 6f;
            }
        }

        void DrawCard(Rect r, Color accent)
        {
            GUI.DrawTexture(r, cardBgTex);
            GUI.color = accent;
            GUI.DrawTexture(new Rect(r.x, r.y, 3f, r.height), whiteTex);
            GUI.color = Color.white;
        }

        void DrawBar(Rect r, float fill01, Color fillColor)
        {
            GUI.color = new Color(0.12f, 0.17f, 0.24f, 0.95f);
            GUI.DrawTexture(r, whiteTex);
            GUI.color = fillColor;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(fill01), r.height), whiteTex);
            GUI.color = Color.white;
        }

        void DrawPlayerCard()
        {
            var r = new Rect(12, 12, 220, 56);
            Color accent = player != null && player.invulnerable
                ? new Color(0.35f, 1f, 0.78f)
                : new Color(0.15f, 0.72f, 1f);
            DrawCard(r, accent);

            GUILayout.BeginArea(new Rect(r.x + 10, r.y + 5, r.width - 18, r.height - 8));
            if (player != null)
            {
                float hp01 = (float)player.Current / player.maxHealth;
                string status = player.IsAlive ? $"HP {player.Current}/{player.maxHealth}" : "<color=#ff4466>РЕСПАУН...</color>";
                if (player.invulnerable && player.IsAlive) status += " <color=#55ffcc>[GOD]</color>";
                GUILayout.Label(status, labelStyle);

                Rect bar = GUILayoutUtility.GetRect(195, 8);
                Color hpColor = Color.Lerp(new Color(1f, 0.18f, 0.35f), new Color(0.15f, 0.85f, 0.95f), hp01);
                DrawBar(bar, hp01, hpColor);
            }
            GUILayout.Label("WASD · G · C · R · Tab", smallStyle);
            GUILayout.EndArea();
        }

        void DrawEnemyChip(EnemyBase e, Rect r)
        {
            Color stateCol = EnemyBase.ColorForState(e.StateName);
            DrawCard(r, stateCol);

            string hex = ColorUtility.ToHtmlStringRGB(stateCol);
            string name = e is TeleportEnemy ? "Stalker" : "Sentinel";
            string extra = "";
            if (e is TeleportEnemy t)
                extra = t.Ability.IsReady ? " <color=#cc66ff>· TP</color>" : $" · {t.Ability.CooldownRemaining:0.0}с";

            GUI.Label(new Rect(r.x + 10, r.y + 7, r.width - 16, 22),
                $"{name}: <color=#{hex}>{e.StateName.ToUpperInvariant()}</color>{extra}", labelStyle);
        }
    }
}

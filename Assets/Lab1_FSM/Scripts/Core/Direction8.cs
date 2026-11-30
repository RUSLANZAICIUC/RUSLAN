using UnityEngine;

namespace Lab1.FSM
{
    /// <summary>
    /// Классификация вектора движения (в плоскости XZ) по 8 основным направлениям
    /// и вычисление плоской дистанции.
    /// </summary>
    public static class Direction8
    {
        static readonly string[] RuNames =
        {
            "вверх", "вверх-вправо", "вправо", "вниз-вправо",
            "вниз", "вниз-влево", "влево", "вверх-влево"
        };

        static readonly string[] ShortNames = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        static readonly string[] Arrows = { "↑", "↗", "→", "↘", "↓", "↙", "←", "↖" };

        public static int Index(Vector3 direction)
        {
            float angle = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            if (angle < 0f) angle += 360f;
            return Mathf.RoundToInt(angle / 45f) % 8;
        }

        public static string RuName(Vector3 direction) => RuNames[Index(direction)];
        public static string ShortName(Vector3 direction) => ShortNames[Index(direction)];
        public static string Arrow(Vector3 direction) => Arrows[Index(direction)];

        public static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}

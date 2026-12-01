using UnityEngine;
using UnityEngine.UI;

namespace S.Battle.UI
{
    public sealed class BattleHitMarker : MonoBehaviour
    {
        // Clockwise from the upper right. Opposite strokes form one diagonal.
        [SerializeField] Image[] strokes;
        static readonly Vector2[] Directions = {
            new Vector2(1, 1), new Vector2(1, -1), new Vector2(-1, -1), new Vector2(-1, 1)
        };
        static readonly Color HitColor = new Color32(255, 250, 239, 255);
        static readonly Color KillColor = new Color32(255, 86, 99, 255);
        const float HitDuration = .16f;
        const float KillDuration = .24f;
        const float BurstGap = .20f;
        float started = float.NegativeInfinity;
        int lastFrame = -1;
        int strongDiagonal;
        bool burst, lethal, visible;

        internal void Show(bool kill)
        {
            if (!isActiveAndEnabled) return;
            float now = Time.unscaledTime;
            if (lastFrame == Time.frameCount)
            {
                // Multiple impacts in one rendered frame share the strongest confirmation.
                if (!kill || lethal) return;
            }
            else
            {
                burst = now - started <= BurstGap;
                strongDiagonal = burst ? 1 - strongDiagonal : 0;
            }
            lastFrame = Time.frameCount;
            started = now;
            lethal = kill;
            if (!visible)
            {
                foreach (var stroke in strokes) stroke.enabled = true;
                visible = true;
            }
            Draw(0f);
        }

        void LateUpdate()
        {
            if (!visible) return;
            float age = Time.unscaledTime - started;
            if (age >= (lethal ? KillDuration : HitDuration)) Hide();
            else Draw(age);
        }

        void Draw(float age)
        {
            float duration = lethal ? KillDuration : HitDuration;
            float travel = Mathf.Clamp01(age / .10f);
            float settle = (1f - travel) * (1f - travel);
            float opacity = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(duration * .45f, duration, age));
            for (int i = 0; i < strokes.Length; i++)
            {
                bool accent = lethal || !burst || i % 2 == strongDiagonal;
                float length = (accent ? 21f : 11f) + settle * (lethal ? 12f : 6f);
                // Anchor the inner tip, so a larger stroke grows away from the aim point.
                float innerRadius = (lethal ? 11f : 9f) + settle * (accent ? 4f : 1f);
                float radius = innerRadius + length * .5f;
                var stroke = strokes[i];
                stroke.rectTransform.anchoredPosition = Directions[i] * (.70710678f * radius);
                stroke.rectTransform.sizeDelta = new Vector2(length, lethal ? 8f : 6.5f);
                var color = lethal ? KillColor : HitColor;
                color.a = opacity * (accent ? 1f : .6f);
                stroke.color = color;
            }
        }

        void Hide()
        {
            foreach (var stroke in strokes) stroke.enabled = false;
            visible = false;
        }

        void OnDisable()
        {
            if (visible) Hide();
            started = float.NegativeInfinity;
            lastFrame = -1;
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace S.Battle.UI
{
    [ExecuteAlways]
    public sealed class BattleHudBar : MonoBehaviour
    {
        [SerializeField] RectTransform viewport;
        [SerializeField] Image fill;
        [SerializeField, Range(0, 1)] float value = 1f;
        public float Value => value;
        public void SetValue(float normalized)
        {
            normalized = Mathf.Clamp01(normalized);
            if (value == normalized) return;
            value = normalized;
            Refresh();
        }
        void OnEnable() => Refresh();
        void OnRectTransformDimensionsChange() => Refresh();
#if UNITY_EDITOR
        void OnValidate() => UnityEditor.EditorApplication.delayCall += RefreshIfAlive;
        void RefreshIfAlive() { if (this) Refresh(); }
#endif
        void Refresh()
        {
            if (!viewport || !fill || !fill.sprite) return;
            float width = viewport.rect.width * value;
            fill.enabled = width > 0;
            if (!fill.enabled) return;
            var border = fill.sprite.border;
            // Keep both painted caps at native scale. At low health the mask reveals
            // only the remaining span, including the rounded right edge.
            float minimum = (border.x + border.z) / (fill.pixelsPerUnit * fill.pixelsPerUnitMultiplier) + 1f;
            var rt = fill.rectTransform;
            rt.sizeDelta = new Vector2(Mathf.Max(minimum, width), 0);
            rt.anchoredPosition = new Vector2(width, 0);
        }
    }
}

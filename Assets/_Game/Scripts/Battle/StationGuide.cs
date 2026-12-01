using UnityEngine;
using UnityEngine.Rendering;
using S.Battle.UI;

namespace S.Battle
{
    internal sealed class StationGuide : MonoBehaviour
    {
        BattleHudView hud;
        LineRenderer column;

        internal void Bind(BattleSession game, Material guideMaterial)
        {
            hud = game.Hud;
            column = gameObject.AddComponent<LineRenderer>();
            column.sharedMaterial = guideMaterial;
            column.shadowCastingMode = ShadowCastingMode.Off;
            column.receiveShadows = false;
            column.useWorldSpace = true;
            column.positionCount = 2;
            column.startWidth = column.endWidth = 1.65f;
            Vector3 basePoint = transform.position + Vector3.up * .2f;
            column.SetPosition(0, basePoint);
            column.SetPosition(1, basePoint + Vector3.up * (game.eyes.farClipPlane * 1.5f));
            LateUpdate();
        }

        void LateUpdate()
        {
            float distance = hud.MapOffset(transform.position).magnitude;
            float alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.2f, 1f, distance));
            column.enabled = alpha > 0f;
            var tint = new Color(1f, 1f, 1f, alpha);
            column.startColor = column.endColor = tint;
        }
    }
}

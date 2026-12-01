using UnityEngine;

namespace S.World
{
    [DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class StartMenuDayNightCycle : MonoBehaviour
    {
        [SerializeField, Min(0f)] float dayHoldSeconds = 12f;
        [SerializeField, Min(0.1f)] float transitionSeconds = 8f;
        [SerializeField, Min(0f)] float nightHoldSeconds = 12f;

        static readonly int NightBlend = Shader.PropertyToID("_StartMenuNightBlend");
        float elapsed;
        float previousBlend;
        bool rendering;

        public float Duration => dayHoldSeconds + nightHoldSeconds + 2f * transitionSeconds;
        public float NightAmount { get; private set; }

        void OnEnable() => SetCycleTime(0f);

        void Update() => SetCycleTime(elapsed + Time.unscaledDeltaTime);

        public void SetCycleTime(float seconds)
        {
            elapsed = Mathf.Repeat(seconds, Duration);
            float sinceDay = elapsed - dayHoldSeconds;
            float sinceNight = sinceDay - transitionSeconds - nightHoldSeconds;
            float amount = Mathf.Clamp01(sinceDay / transitionSeconds) - Mathf.Clamp01(sinceNight / transitionSeconds);
            NightAmount = Mathf.SmoothStep(0f, 1f, amount);
        }

        // Bind for this camera only, including explicit Camera.Render previews.
        void OnPreRender()
        {
            previousBlend = Shader.GetGlobalFloat(NightBlend);
            Shader.SetGlobalFloat(NightBlend, NightAmount);
            rendering = true;
        }

        void OnPostRender() => RestoreBlend();
        void OnDisable() => RestoreBlend();

        void RestoreBlend()
        {
            if (!rendering) return;
            Shader.SetGlobalFloat(NightBlend, previousBlend);
            rendering = false;
        }
    }
}

using UnityEngine;

namespace S.Battle
{
    public sealed class HornRound : InstrumentRound
    {
        public const float DefaultLifetime = 4f;
        [Min(.01f)] public float flightLifetime = DefaultLifetime;
        public Material flightMaterial, contactMaterial;
    }
}

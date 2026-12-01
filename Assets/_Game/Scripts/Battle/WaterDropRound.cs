using UnityEngine;

namespace S.Battle
{
    public sealed class WaterDropRound : InstrumentRound
    {
        [SerializeField] Mesh[] sprayVariants, stainVariants;
        [SerializeField] Mesh fanSpray, streakStain;

        internal void Splash(BattleSession session, RaycastHit hit, Vector3 incoming, float radius, Material pigment, float sizeMultiplier = 1f)
        {
            var tangent = Vector3.ProjectOnPlane(incoming.normalized, hit.normal);
            float bias = Mathf.SmoothStep(0f, 1f, tangent.magnitude);
            var spray = PickMesh(sprayVariants, fanSpray, bias);
            var stain = hit.collider.gameObject.layer == BattleSession.EnemyLayer ? null : PickMesh(stainVariants, streakStain, bias);
            float extent = Mathf.Clamp(radius * 4.4f, .29f, .78f) * sizeMultiplier;
            session.ImpactSplashes.Get().Burst(session, hit.point, hit.normal, tangent, bias, extent, pigment, spray, stain);
        }

        static Mesh PickMesh(Mesh[] radial, Mesh directional, float bias)
        {
            if (directional && Random.value < bias / (radial.Length + 1f)) return directional;
            return radial[Random.Range(0, radial.Length)];
        }
    }
}

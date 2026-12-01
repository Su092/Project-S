using UnityEngine;
using UnityEngine.Pool;

namespace S.Battle
{
    public sealed class InstrumentImpact : MonoBehaviour
    {
        MeshFilter mesh;
        MeshRenderer halo, flashRenderer;
        bool hornEcho;
        MaterialPropertyBlock echoProperties;
        MaterialPropertyBlock haloProperties;
        BattleEnemy receiver;
        Vector3 localPoint;
        Quaternion localRotation;
        static readonly int Phase = Shader.PropertyToID("_Phase");
        BattleSession session;
        float elapsed, duration, extent;

        internal static ObjectPool<InstrumentImpact> CreatePool(Material material)
        {
            InstrumentImpact Create()
            {
                var go = new GameObject("Instrument impact");
                var flash = new GameObject("Impact mesh", typeof(MeshFilter), typeof(MeshRenderer));
                flash.transform.SetParent(go.transform, false);
                flash.GetComponent<MeshRenderer>().sharedMaterial = material;
                var fx = go.AddComponent<InstrumentImpact>();
                fx.flashRenderer = flash.GetComponent<MeshRenderer>();
                fx.mesh = flash.GetComponent<MeshFilter>();
                return fx;
            }
            return new ObjectPool<InstrumentImpact>(Create, fx => fx.gameObject.SetActive(true),
                fx => fx.gameObject.SetActive(false), fx => Destroy(fx.gameObject));
        }

        internal void Play(BattleSession owner, InstrumentRound round, Vector3 point, Vector3 normal, float scale, BattleEnemy follow = null)
        {
            session = owner;
            elapsed = 0;
            mesh.sharedMesh = round.impact;
            extent = round.impactSize * scale;
            var horn = round as HornRound;
            hornEcho = horn && horn.contactMaterial;
            flashRenderer.sharedMaterial = hornEcho ? horn.contactMaterial : owner.white;
            if (hornEcho)
            {
                if (echoProperties == null) echoProperties = new MaterialPropertyBlock();
                echoProperties.SetFloat(Phase, 0f);
            }
            flashRenderer.SetPropertyBlock(hornEcho ? echoProperties : null);
            var focus = round as FocusRound;
            bool resonance = focus && focus.impactHaloMaterial;
            if (resonance)
            {
                if (!halo)
                {
                    var wave = new GameObject("Resonance rings", typeof(MeshFilter), typeof(MeshRenderer));
                    wave.transform.SetParent(transform, false);
                    wave.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    wave.transform.localScale = Vector3.one * 4.4f;
                    wave.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
                    halo = wave.GetComponent<MeshRenderer>();
                    halo.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    haloProperties = new MaterialPropertyBlock();
                }
                halo.sharedMaterial = focus.impactHaloMaterial;
                haloProperties.SetFloat(Phase, 0f);
                halo.SetPropertyBlock(haloProperties);
            }
            if (halo) halo.enabled = resonance;
            duration = hornEcho ? .32f : resonance ? .23f : .19f;
            transform.SetPositionAndRotation(point + normal * .012f, Quaternion.FromToRotation(Vector3.up, normal)
                * Quaternion.Euler(0, Random.Range(0, 360), 0));
            receiver = (resonance || hornEcho) && follow && follow.Hp > 0f ? follow : null;
            if (receiver)
            {
                localPoint = receiver.transform.InverseTransformPoint(transform.position);
                localRotation = Quaternion.Inverse(receiver.transform.rotation) * transform.rotation;
            }
            transform.localScale = Vector3.one * extent;
            mesh.transform.localScale = Vector3.one * (hornEcho ? 1f : .12f);
        }

        void Update()
        {
            if (!session) { Destroy(gameObject); return; }
            if (receiver)
            {
                if (receiver.gameObject.activeInHierarchy && receiver.Hp > 0f)
                    transform.SetPositionAndRotation(receiver.transform.TransformPoint(localPoint), receiver.transform.rotation * localRotation);
                else receiver = null;
            }
            elapsed += session.EffectDeltaTime;
            float t = elapsed / duration;
            if (t >= 1) { session.InstrumentImpacts.Release(this); return; }
            float radius = Mathf.Lerp(.12f, 1, Mathf.Sin(Mathf.PI * Mathf.Sqrt(t)));
            if (hornEcho)
            {
                echoProperties.SetFloat(Phase, t);
                flashRenderer.SetPropertyBlock(echoProperties);
            }
            else mesh.transform.localScale = Vector3.one * radius;
            if (halo && halo.enabled)
            {
                haloProperties.SetFloat(Phase, t);
                halo.SetPropertyBlock(haloProperties);
            }
        }
    }
}

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Pool;
using S.Core;

namespace S.Battle
{
    public sealed class BattleProjectile : MonoBehaviour
    {
        BattleSession session;
        Shot shot;
        bool friendly;
        float remaining;
        WaterDropRound payload;
        public static void Launch(BattleSession session, Vector3 start, Vector3 direction, Shot shot, bool friendly, WaterDropRound payload = null)
        {
#if UNITY_EDITOR || BATTLE_FRAME_TRACE
            using var trace = new BattleFrameTrace.Span(FrameTask.Shot);
#endif
            var pool = friendly ? session.FriendlyShots : session.EnemyShots;
            var p = pool.Get();
            p.transform.SetPositionAndRotation(start, Quaternion.LookRotation(direction));
            p.transform.localScale = Vector3.one * (shot.Radius * 2f);
            p.session = session;
            p.shot = shot;
            p.payload = payload ? payload : session.WaterDrop;
            p.GetComponent<MeshFilter>().sharedMesh = p.payload.flight;
            p.friendly = friendly;
            p.remaining = shot.Range;
        }

        internal static ObjectPool<T> CreatePool<T>(string name, Material material, Mesh mesh = null) where T : Component
        {
            T Create()
            {
#if UNITY_EDITOR || BATTLE_FRAME_TRACE
                using var trace = new BattleFrameTrace.Span(FrameTask.OrbCreate);
#endif
                GameObject go;
                MeshRenderer renderer;
                if (mesh)
                {
                    go = new GameObject(name);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    renderer = go.AddComponent<MeshRenderer>();
                }
                else
                {
                    go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    go.name = name;
                    var collider = go.GetComponent<Collider>();
                    collider.enabled = false;
                    Destroy(collider);
                    renderer = go.GetComponent<MeshRenderer>();
                }
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                return go.AddComponent<T>();
            }
            return new ObjectPool<T>(Create, item => item.gameObject.SetActive(true),
                item => item.gameObject.SetActive(false), item => Destroy(item.gameObject), maxSize: 64);
        }

        void Retire() => (friendly ? session.FriendlyShots : session.EnemyShots).Release(this);

        void Update()
        {
            if (!session.Playing) return;
#if UNITY_EDITOR || BATTLE_FRAME_TRACE
            using var trace = new S.Battle.BattleFrameTrace.Span(S.Battle.FrameTask.ProjectileStep);
#endif
            float travel = Mathf.Min(remaining,shot.Speed*Time.deltaTime);
            int mask = BattleSession.MapMask | (1 << (friendly ? BattleSession.EnemyLayer : BattleSession.PlayerLayer));
            if (Physics.SphereCast(transform.position,shot.Radius,transform.forward,out var hit,travel,mask,QueryTriggerInteraction.Ignore))
            {
                payload.Splash(session, hit, transform.forward, shot.Radius, friendly ? session.white : session.black);
                if (friendly && hit.collider.TryGetComponent<BattleEnemy>(out var enemy) && enemy.Hit(shot.Damage))
                    session.Hud.ConfirmHit(enemy.Hp <= 0f);
                else if (!friendly && hit.collider.gameObject.layer == BattleSession.PlayerLayer) session.DamagePlayer(shot.Damage);
                Retire(); return;
            }
            transform.position += transform.forward*travel;
            remaining -= travel;
            if (remaining <= 0) Retire();
        }
    }
}

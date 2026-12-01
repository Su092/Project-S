using System;
using S.Core;
using UnityEngine;

namespace S.Battle
{
    public sealed class FocusBeam : MonoBehaviour
    {
        const int HitMask = BattleSession.MapMask | (1 << BattleSession.EnemyLayer);
        Collider[] nearby = new Collider[32];
        MeshFilter mesh;
        MeshRenderer surface;
        BattleEnemy locked, focused;
        int hits;
        float lastHit, lockStarted, driftRadius;

        internal void StopBeam()
        {
            locked = focused = null;
            hits = 0;
            gameObject.SetActive(false);
        }

        bool InWindow(BattleSession session, BattleEnemy enemy, Vector3 origin, float range,
            Vector2 halfWindow, out float score)
        {
            score = float.PositiveInfinity;
            if (!enemy || !enemy.gameObject.activeInHierarchy || enemy.Hp <= 0f) return false;
            var camera = session.eyes;
            Vector3 offset = enemy.Aim - origin;
            if (offset.sqrMagnitude > range * range || Vector3.Dot(offset, camera.transform.forward) <= 0f) return false;
            Vector3 screen = camera.WorldToViewportPoint(enemy.Aim);
            float x = screen.x - .5f, y = screen.y - .5f;
            if (screen.z < camera.nearClipPlane || Mathf.Abs(x) > halfWindow.x || Mathf.Abs(y) > halfWindow.y) return false;
            score = x * x * camera.aspect * camera.aspect + y * y;
            return true;
        }

        static bool Visible(BattleSession session, Vector3 origin, BattleEnemy enemy, Vector3 aim)
        {
            if (Physics.Linecast(session.eyes.transform.position, aim, out var sight, HitMask, QueryTriggerInteraction.Ignore)
                && sight.collider.gameObject != enemy.gameObject) return false;
            return Physics.Linecast(origin, aim, out var hit, HitMask, QueryTriggerInteraction.Ignore)
                && hit.collider.gameObject == enemy.gameObject;
        }

        BattleEnemy FindLock(BattleSession session, Vector3 origin, float range, Vector2 halfWindow)
        {
            if (InWindow(session, locked, origin, range, halfWindow, out _) && Visible(session, origin, locked, locked.Aim))
                return locked;
            int count;
            while ((count = Physics.OverlapSphereNonAlloc(origin, range, nearby, 1 << BattleSession.EnemyLayer,
                       QueryTriggerInteraction.Ignore)) == nearby.Length)
                Array.Resize(ref nearby, nearby.Length * 2);

            BattleEnemy best = null;
            float bestScore = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                if (!nearby[i].TryGetComponent<BattleEnemy>(out var enemy)
                    || !InWindow(session, enemy, origin, range, halfWindow, out float score)
                    || score >= bestScore || !Visible(session, origin, enemy, enemy.Aim)) continue;
                best = enemy;
                bestScore = score;
            }
            return best;
        }

        Vector3 TrackingPoint(BattleSession session, Vector3 origin, float range)
        {
            float t = Time.time - lockStarted;
            float x = .68f * Mathf.Sin(4.1f * t) + .32f * Mathf.Sin(7.3f * t);
            float y = .61f * Mathf.Sin(3.2f * t) - .39f * Mathf.Sin(6.1f * t);
            Vector2 offset = Vector2.ClampMagnitude(new Vector2(x, y), 1f) * driftRadius;
            Transform view = session.eyes.transform;
            Vector3 center = locked.Aim;
            Vector3 point = center + view.right * offset.x + view.up * offset.y;
            if ((point - origin).sqrMagnitude <= range * range && Visible(session, origin, locked, point))
                return point;
            return center;
        }

        internal void Trace(BattleSession session, InstrumentRound round, Shot shot, Vector3 origin, Vector3 dir,
            bool pulse, bool assist)
        {
            if (!mesh)
            {
                mesh = gameObject.AddComponent<MeshFilter>();
                surface = gameObject.AddComponent<MeshRenderer>();
                surface.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var settings = round as FocusRound;
            gameObject.SetActive(true);
            mesh.sharedMesh = round.flight;
            surface.sharedMaterial = settings && settings.beamMaterial ? settings.beamMaterial : session.white;
            float length = shot.Range * round.range;
            var target = assist && settings ? FindLock(session, origin, length, settings.lockWindow * .5f) : null;
            if (target && target != locked)
            {
                lockStarted = Time.time;
                Vector3 extents = target.GetComponent<BoxCollider>().bounds.extents;
                driftRadius = Mathf.Min(.18f, .35f * Mathf.Min(extents.x, Mathf.Min(extents.y, extents.z)));
            }
            locked = target;
            if (locked) dir = (TrackingPoint(session, origin, length) - origin).normalized;
            bool contact = Physics.Raycast(origin, dir, out var hit, length, HitMask, QueryTriggerInteraction.Ignore);
            BattleEnemy actor = null;
            if (contact)
            {
                length = hit.distance;
                hit.collider.TryGetComponent(out actor);
            }
            if (focused != actor || Time.time - lastHit > .35f) hits = 0;
            focused = actor;
            if (pulse && contact)
            {
                if (actor)
                {
                    hits++;
                    lastHit = Time.time;
                    InstrumentProjectile.Hit(session, actor, shot.Damage * round.damage * (hits >= 3 ? 1.75f : 1f));
                }
                session.InstrumentImpacts.Get().Play(session, round, hit.point, hit.normal, hits >= 3 ? 1.4f : 1f, actor);
            }
            float width = round.size * shot.Radius / .085f * (hits >= 3 ? .72f : 1f);
            transform.SetPositionAndRotation(origin, Quaternion.LookRotation(dir));
            transform.localScale = new Vector3(width, width, length);
        }
    }
}

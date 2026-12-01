using UnityEngine;
using S.Core;
using S.World;

namespace S.Battle
{
    [DefaultExecutionOrder(-50)]
    public sealed class BattleEnemy : MonoBehaviour
    {
        internal const float BoxScale = .90f;
        const float LocomotionPace = .85f;
        const float KnockbackDeceleration = 28f;
        const float HitInterval = .2f;
        const float LootDropPhase = .8f;
        BattleSession session;
        EnemySpec spec;
        Rigidbody motor;
        BoxCollider box;
        readonly BattleCrowd.Agent crowdAgent = new BattleCrowd.Agent();
        Vector3 desiredVelocity, facing, knockbackVelocity;
        float floorOffset, supportedY, flightPhase;
        Vector2 supportXZ;
        GameObject visual;
        AnimationClip clip;
        float clipAge, cooldown, speed, damage, reach, radius, strafeLeft;
        SkinnedMeshRenderer body;
        Vector3 inkSize, obstacleNormal;
        float nextPose, probeLeft;
        float interruptedClipAge, nextHitTime;
        bool dropHeart;
        bool attacking, resolved, dead, splashPending, lootPending;
        Vector3 strafe;
        public bool IsBoss { get; private set; }
        public float Hp { get; private set; }
        public float MaxHp { get; private set; }
        public Vector3 Aim => transform.TransformPoint(box.center);

        public void Init(BattleSession owner, EnemySpec definition, bool asBoss)
        {
#if UNITY_EDITOR || BATTLE_FRAME_TRACE
            using var trace = new BattleFrameTrace.Span(FrameTask.Spawn);
            BattleFrameSimulation.Registered(this);
#endif
            session = owner; spec = definition; IsBoss = asBoss;
            if (!motor) BuildModel();
            desiredVelocity = facing = knockbackVelocity = Vector3.zero;
            motor.isKinematic = false;
            motor.linearVelocity = motor.angularVelocity = Vector3.zero;
            var spawn = SnapToTerrain(transform.position);
            supportXZ = new Vector2(spawn.x, spawn.z);
            supportedY = spawn.y;
            flightPhase = (spawn.x + spawn.z) * 1.7f;
            transform.position = spawn;
            motor.position = spawn;
            motor.rotation = transform.rotation;
            box.enabled = true;
            session.Crowd.Add(crowdAgent);
            attacking = resolved = dead = splashPending = false;
            cooldown = strafeLeft = 0f;
            nextHitTime = slowUntil = 0f;
            obstacleNormal = Vector3.zero;
            probeLeft = Random.value * .12f;
            float threat = owner.Director.Pressure;
            bool bomber = spec.role == EnemyRole.Bomber;
            MaxHp = owner.Director.SpawnHealth(IsBoss, spec.elite, bomber);
            Hp = MaxHp;
            damage = (IsBoss ? 22 : spec.elite ? 13 : bomber ? 18 : 8) * (1 + .4f * threat);
            speed = (IsBoss ? 2.8f : bomber ? 3.3f : spec.elite ? 2.4f : 2.75f) * LocomotionPace;
            reach = spec.role == EnemyRole.Ranged ? 15f : bomber ? 2.1f : radius + 1.05f;
            Play(spec.walk);
        }
        void BuildModel()
        {
            gameObject.layer = BattleSession.EnemyLayer;
            visual = Instantiate(spec.model, transform);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.Euler(0, spec.meshYaw, 0);
            visual.transform.localScale = Vector3.one * spec.size;
            body = visual.transform.Find("Body").GetComponent<SkinnedMeshRenderer>();
            if (!visual.TryGetComponent<Animator>(out _)) visual.AddComponent<Animator>();
#if UNITY_EDITOR || BATTLE_FRAME_TRACE
            if (BattleFrameTrace.Mode == "noFragments")
                visual.transform.Find("Rig/InkBurst").GetComponent<SkinnedMeshRenderer>().forceRenderingOff = true;
#endif
            inkSize = EnemyInkSplash.MeasureBody(visual.transform, body);
            // Bake the intact skinned body once per roster entry; the burst renderer
            // and the animated renderer's conservative culling bounds are both excluded.
            if (spec.restBounds.size == Vector3.zero)
            {
                spec.walk.SampleAnimation(visual, 0f);
                var baked = new Mesh();
                body.BakeMesh(baked, false);
                var vertices = baked.vertices;
                var toRoot = transform.worldToLocalMatrix * body.transform.localToWorldMatrix;
                var bounds = new Bounds(toRoot.MultiplyPoint3x4(vertices[0]), Vector3.zero);
                foreach (var v in vertices) bounds.Encapsulate(toRoot.MultiplyPoint3x4(v));
                spec.restBounds = bounds;
                Destroy(baked);
            }
            var rest = spec.restBounds;
            box = gameObject.AddComponent<BoxCollider>();
            box.size = rest.size * BoxScale;
            box.center = rest.center;
            radius = Mathf.Max(.2f, Mathf.Min(box.size.x, box.size.z) * .5f);
            floorOffset = spec.hoverHeight - rest.min.y + .015f;
            motor = gameObject.AddComponent<Rigidbody>();
            crowdAgent.body = motor;
            crowdAgent.box = box;
            motor.useGravity = false;
            motor.centerOfMass = Vector3.zero;
            motor.maxDepenetrationVelocity = 3f;
            motor.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
            motor.interpolation = RigidbodyInterpolation.Interpolate;
            motor.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        }

        Vector3 SnapToTerrain(Vector3 position)
        {
            var ray = new Ray(position + Vector3.up * 12f, Vector3.down);
            if (session.ground.Raycast(ray, out var ground, 32f))
                position.y = ground.point.y + floorOffset;
            return position;
        }

        void FixedUpdate()
        {
            if (dead || !session.Playing) return;
            Vector3 p = motor.position;
            float dt = Time.fixedDeltaTime;
            Vector3 velocity = desiredVelocity;
            if (knockbackVelocity.sqrMagnitude > 0f)
            {
                float brakingTime = Mathf.Min(dt, knockbackVelocity.magnitude / KnockbackDeceleration);
                var endVelocity = Vector3.MoveTowards(knockbackVelocity, Vector3.zero, KnockbackDeceleration * dt);
                velocity = (knockbackVelocity + endVelocity) * (.5f * brakingTime / dt);
                knockbackVelocity = endVelocity;
            }
            Vector2 target = session.ClampToMap(new Vector2(p.x + velocity.x*dt, p.z + velocity.z*dt), radius);
            motor.linearVelocity = new Vector3((target.x-p.x)/dt, 0, (target.y-p.z)/dt);
            if (facing.sqrMagnitude > .001f)
                motor.MoveRotation(Quaternion.RotateTowards(motor.rotation, Quaternion.LookRotation(facing), 420f * dt));
        }

        void OnDisable()
        {
            if (session && session.Crowd) session.Crowd.Remove(crowdAgent);
        }

        void Play(AnimationClip action, float age = 0f)
        {
            clip = action; clipAge = age;
            nextPose = age + Random.value / 24f;
            clip.SampleAnimation(visual, action == spec.walk ? Mathf.Repeat(age, action.length) : age);
        }

        void SamplePose(float time, float interval)
        {
            if (clipAge < nextPose && time < clip.length) return;
#if UNITY_EDITOR || BATTLE_FRAME_TRACE
            using var trace = new BattleFrameTrace.Span(dead ? FrameTask.DeathPose : FrameTask.LivePose);
#endif
            clip.SampleAnimation(visual, time);
            nextPose += (1f + Mathf.Floor((clipAge - nextPose) / interval)) * interval;
        }
        void Update()
        {
            if (dead)
            {
                UpdateDeath();
                return;
            }
            if (!session.Playing) return;
#if UNITY_EDITOR || BATTLE_FRAME_TRACE
            using var trace = new S.Battle.BattleFrameTrace.Span(S.Battle.FrameTask.EnemyAI);
#endif
            // Contacts can change XZ during the solver step. Sample the actual solved
            // position, especially when a dense group pushes sideways across a slope.
            Vector3 p = motor.position;
            Vector2 xz = new Vector2(p.x, p.z);
            if ((supportXZ - xz).sqrMagnitude > .000001f)
            {
                supportXZ = xz;
                supportedY = SnapToTerrain(p).y;
            }
            float height = supportedY;
            if (spec.hoverHeight > 0f)
                height += Mathf.Sin(Time.fixedTime * 4.2f + flightPhase) * Mathf.Min(.15f, spec.hoverHeight * .1f);
            if (Mathf.Abs(p.y - height) > .0005f)
                motor.position = new Vector3(p.x, height, p.z);
            float dt = Time.deltaTime;
            desiredVelocity = Vector3.zero;
            clipAge += clip == spec.walk ? dt * LocomotionPace : dt;
            if (clip == spec.hit)
            {
                SamplePose(Mathf.Min(clipAge, clip.length), 1f / 24f);
                if (clipAge >= clip.length)
                {
                    nextHitTime = Time.time + HitInterval;
                    Play(attacking ? spec.attack : spec.walk, interruptedClipAge);
                }
                return;
            }
            if (session.RewardPreview)
            {
                SamplePose(Mathf.Repeat(clipAge, clip.length), 1f / 24f);
                return;
            }
            cooldown -= dt;
            Vector3 delta = session.transform.position - transform.position;
            delta.y = 0;
            float distance = delta.magnitude;
            Vector3 forward = delta.normalized;
            if (attacking)
            {
                SamplePose(Mathf.Min(clipAge, clip.length), 1f / 24f);
                if (!resolved && clipAge >= clip.length * spec.impactTime)
                {
                    resolved = true;
                    Impact(distance);
                    if (dead || !session.Playing) return;
                }
                if (clipAge >= clip.length)
                {
                    attacking = false; cooldown = spec.role == EnemyRole.Ranged ? 1.55f : .55f;
                    if (spec.role == EnemyRole.Ranged)
                    {
                        strafe = Quaternion.Euler(0, Random.Range(65f,125f) * (Random.value < .5f ? -1 : 1), 0) * forward;
                        strafeLeft = Random.Range(.7f, 1.35f);
                    }
                    Play(spec.walk);
                }
                return;
            }
            float walkInterval = body.isVisible ? (distance < 10f ? 1f / 24f : 1f / 16f) : .125f;
            SamplePose(Mathf.Repeat(clipAge, clip.length), walkInterval);
            if (strafeLeft > 0)
            {
                strafeLeft -= dt;
                Move(strafe,dt); Face(forward); return;
            }
            if (distance <= reach && !Physics.Linecast(Aim, session.PlayerAimPosition, BattleSession.MapMask))
            {
                Face(forward);
                if (cooldown <= 0)
                {
                    attacking = true; resolved = false; Play(spec.attack);
                }
            }
            else { Move(forward,dt); Face(forward); }
        }
        void Face(Vector3 dir)
        {
            facing = dir;
        }
        float slowUntil;
        internal void SlowFor(float seconds) => slowUntil = Mathf.Max(slowUntil, Time.time + seconds);

        internal void PushOutward(Vector3 direction, float distance)
        {
            if (!dead) knockbackVelocity = direction * Mathf.Sqrt(2f * KnockbackDeceleration * distance);
        }

        void Move(Vector3 dir,float dt)
        {
#if UNITY_EDITOR || BATTLE_FRAME_TRACE
            using var trace = new S.Battle.BattleFrameTrace.Span(S.Battle.FrameTask.MoveEnemy);
#endif
            probeLeft -= dt;
            if (probeLeft <= 0f)
            {
                probeLeft = .12f;
                obstacleNormal = Physics.SphereCast(Aim, radius * .7f, dir, out var block, radius + .75f, BattleSession.MapMask)
                    ? block.normal : Vector3.zero;
            }
            if (obstacleNormal.sqrMagnitude > 0f && Vector3.Dot(dir, obstacleNormal) < 0f)
            {
                var side = Vector3.Cross(Vector3.up,obstacleNormal).normalized;
                if (Vector3.Dot(side,dir) < 0) side = -side;
                dir = (dir * .16f + side).normalized;
            }
            desiredVelocity = dir * speed * (Time.time < slowUntil ? .5f : 1f);
        }
        void Impact(float distance)
        {
            bool clear = !Physics.Linecast(Aim,session.PlayerAimPosition,BattleSession.MapMask);
            if (spec.role == EnemyRole.Ranged)
            {
                Vector3 dir = (session.PlayerAimPosition - Aim).normalized;
                BattleProjectile.Launch(session,Aim,dir,new Shot { Damage=damage, Speed=9, Radius=.12f, Range=25 },false);
            }
            else if (spec.role == EnemyRole.Bomber)
            {
                if (clear && distance <= 3.2f) session.DamagePlayer(damage);
                Die(false);
            }
            else if (clear && distance <= reach + .3f) session.DamagePlayer(damage);
        }
        public bool Hit(float amount)
        {
            if (dead || !session.Playing || amount <= 0f) return false;
#if UNITY_EDITOR || BATTLE_FRAME_TRACE
            using var trace = new BattleFrameTrace.Span(FrameTask.Hit);
#endif
            Hp = Mathf.Max(0,Hp-amount);
            if (Hp == 0) Die(true);
            else if (amount > 0f && spec.hit && clip != spec.hit && Time.time >= nextHitTime)
            {
                interruptedClipAge = clipAge;
                desiredVelocity = facing = Vector3.zero;
                motor.linearVelocity = Vector3.zero;
                Play(spec.hit);
            }
            return true;
        }
        void Die(bool playerKill)
        {
            if (dead) return;
#if UNITY_EDITOR || BATTLE_FRAME_TRACE
            using var trace = new BattleFrameTrace.Span(FrameTask.Death);
#endif
            dead = true;
            Hp = 0f;
            box.enabled = false;
            session.Crowd.Remove(crowdAgent);
            motor.linearVelocity = Vector3.zero;
            motor.isKinematic = true;
            dropHeart = playerKill && session.RollHeartDrop(spec);
            session.EnemyDied(this, spec, playerKill);
            bool playBurst = spec.death;
#if UNITY_EDITOR || BATTLE_FRAME_TRACE
            playBurst &= BattleFrameTrace.Mode != "noDeathFx";
#endif
            if (!playBurst)
            {
                session.DropLoot(this, spec, dropHeart);
                session.Retire(this, spec);
                return;
            }
            lootPending = true;
            splashPending = true;
            Play(spec.death);
        }

        void UpdateDeath()
        {
            float dt = session.EffectDeltaTime;
            if (dt <= 0f) return;
            clipAge += dt;
            SamplePose(Mathf.Min(clipAge, clip.length), 1f / 24f);
            if (splashPending && !body.enabled)
            {
                splashPending = false;
                EnemyInkSplash.Spawn(transform, Vector3.Scale(inkSize, visual.transform.lossyScale),
                    session.inkSplashMaterial, session);
            }
            if (lootPending && clipAge >= clip.length * LootDropPhase)
            {
                lootPending = false;
                session.DropLoot(this, spec, dropHeart);
            }
            if (clipAge >= clip.length) session.Retire(this, spec);
        }
    }
}

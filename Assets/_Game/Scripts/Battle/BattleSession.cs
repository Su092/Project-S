using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Pool;
using S.Core;
using S.Player;
using S.World;
using S.Battle.UI;
using UnityEngine.EventSystems;
using Random = UnityEngine.Random;

namespace S.Battle
{
    public enum EnemyRole { Melee, Ranged, Bomber }
    public enum ScreenState { Playing, Bag, Upgrade, Pause, Victory, Defeat }

    internal enum RewardSource { Level, UpgradeStation, EliteChest }

    [Serializable]
    public sealed class EnemySpec
    {
        public GameObject model;
        public AnimationClip walk, attack, hit, death;
        public EnemyRole role;
        public bool elite, boss;
        [Min(0)] public float hoverHeight;
        [NonSerialized] internal Bounds restBounds;
        public float size = 1.3f, meshYaw, impactTime = .5f;
    }

    [DefaultExecutionOrder(-100)]
    public sealed class BattleSession : MonoBehaviour
    {
        public SpawnRules waves = new SpawnRules();
        [Min(.1f)] public float pickupRadius = 1.65f;
        public EnemySpec[] roster;
        public MeshCollider ground;
        public Camera eyes;
        public BattleHudView hudPrefab;
        internal BattleHudView Hud { get; private set; }
        BattleMenus menus;
        internal bool UIPointer => Playing && Input.GetKey(KeyCode.LeftAlt);
        public Material white, black, crystal, inkSplashMaterial;
        [SerializeField] Mesh dewPearlMesh;
        [SerializeField] Mesh heartCandyMesh;
        [SerializeField] Material heartCandyMaterial;
        [SerializeField, Range(0f, 1f)] float normalHeartDropChance = .005f;
        [SerializeField] WaterDropRound waterDrop;
        internal WaterDropRound WaterDrop => waterDrop;
        public const int PlayerLayer = 8, EnemyLayer = 9;
        public const int MapMask = 1 << 0;
        public RunDirector Director { get; private set; }
        public RunState Run { get; private set; }
        public GunRuntime Gun { get; private set; }
        public ScreenState Screen { get; private set; }
        public bool Playing => Screen == ScreenState.Playing;
        internal float EffectDeltaTime => Screen == ScreenState.Victory || Screen == ScreenState.Defeat
            ? Time.unscaledDeltaTime : Time.deltaTime;
        public float Hp { get; private set; }
        public BattleEnemy Boss { get; private set; }
        public Part[] Offers { get; private set; }
        [SerializeField] BattleWorldRewards worldRewards = new BattleWorldRewards();
        internal WalkTestRewardPreview RewardPreview { get; private set; }
        internal string InteractionPrompt => worldRewards.Prompt;
        internal RewardSource Reward { get; private set; }
        internal int FirstChestPick { get; private set; } = -1;
        public int Kills { get; private set; }
        readonly List<EnemySpec> normalPool = new List<EnemySpec>(), elitePool = new List<EnemySpec>();
        internal ObjectPool<BattleProjectile> FriendlyShots { get; private set; }
        internal ObjectPool<BattleProjectile> EnemyShots { get; private set; }
        internal ObjectPool<InstrumentProjectile> InstrumentShots { get; private set; }
        internal ObjectPool<InstrumentImpact> InstrumentImpacts { get; private set; }
        internal ObjectPool<WaterGrenade> Grenades { get; private set; }
        internal ObjectPool<WaterGrenadeSplash> GrenadeSplashes { get; private set; }
        FocusBeam beam;
        Shot beamShot;
        internal ObjectPool<BattleImpactSplash> ImpactSplashes { get; private set; }
        internal ObjectPool<BattleHeartPickup> Hearts { get; private set; }
        internal ObjectPool<BattlePickup> Crystals { get; private set; }
        EnemySpec bossSpec;
        readonly Collider[] spawnContacts = new Collider[16];
        const int MaxIdleModels = 20;
        readonly Dictionary<EnemySpec, Stack<BattleEnemy>> idleModels = new Dictionary<EnemySpec, Stack<BattleEnemy>>();
        int regularAlive, pendingRegular, pendingElites, idleCount;
        bool pendingBoss;
        float grace;
        LandscapePlayArea area;
        LandscapeDayNight palette;
        readonly HashSet<BattleEnemy> nightEnemies = new HashSet<BattleEnemy>();
        BattlePlayerView playerView;
        internal Vector3 MuzzlePosition => playerView.MuzzlePosition;
        internal Vector3 PlayerAimPosition => playerView.EyePosition;

        internal BattleCrowd Crowd { get; private set; }

        void Awake()
        {
            gameObject.layer = PlayerLayer;
            RewardPreview = GetComponent<WalkTestRewardPreview>();
            playerView = GetComponent<BattlePlayerView>();
            Crowd = gameObject.AddComponent<BattleCrowd>();
            Time.timeScale = 1;
            Hp = PlayerDef.MaxHp;
            FriendlyShots = BattleProjectile.CreatePool<BattleProjectile>("White shot", white, waterDrop.flight);
            EnemyShots = BattleProjectile.CreatePool<BattleProjectile>("Black shot", black, waterDrop.flight);
            Grenades = WaterGrenade.CreatePool(white);
            GrenadeSplashes = WaterGrenadeSplash.CreatePool();
            InstrumentShots = InstrumentProjectile.CreatePool(white);
            InstrumentImpacts = InstrumentImpact.CreatePool(white);
            ImpactSplashes = BattleImpactSplash.CreatePool();
            Hearts = BattleProjectile.CreatePool<BattleHeartPickup>("Heart Candy", heartCandyMaterial, heartCandyMesh);
            Crystals = BattleProjectile.CreatePool<BattlePickup>("Experience", crystal, dewPearlMesh);
            Director = new RunDirector(waves);
            Run = new RunState(Environment.TickCount);
            Gun = new GunRuntime(Run.Equipment);
            area = ground.GetComponent<LandscapePlayArea>();
            foreach (var spec in roster)
            {
                idleModels.Add(spec, new Stack<BattleEnemy>());
                if (spec.boss) bossSpec = spec;
                var pool = spec.elite ? elitePool : normalPool;
                // One draw entry for ranged enemies, two for each other model.
                pool.Add(spec);
                if (spec.role != EnemyRole.Ranged) pool.Add(spec);
            }
            if (ground.TryGetComponent(out palette)) palette.WarmInk(transform.position, inkSplashMaterial);
            else EnemyInkSplash.Prewarm(ground, transform.position, inkSplashMaterial);
            Hud = Instantiate(hudPrefab);
            menus = Hud.GetComponent<BattleMenus>();
            menus.Bind(this);
            Hud.Bind(this);
            worldRewards.Bind(this, area);
            Hud.PauseRequested += Pause;
            if (!EventSystem.current)
                new GameObject("Battle EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            GetComponent<LandscapeWalkTest>().BindBattle(this);
            Show(ScreenState.Playing);
        }

        void Start()
        {
            if (RewardPreview) RewardPreview.SetUp(this, worldRewards);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (Playing) Show(ScreenState.Pause);
                else if (Screen == ScreenState.Bag || Screen == ScreenState.Pause) Resume();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Tab) && (Playing || Screen == ScreenState.Bag))
            {
                if (Playing) Show(ScreenState.Bag); else Resume();
                return;
            }
            if (!Playing) return;
            if (Input.GetKeyDown(KeyCode.LeftAlt) || Input.GetKeyUp(KeyCode.LeftAlt))
                SetPointer(UIPointer);
            float dt = Time.deltaTime;
            worldRewards.Tick(dt, Input.GetKeyDown(KeyCode.F));
            if (!Playing) return;
            menus.enabled = InteractionPrompt != null;
            grace -= dt;
            Gun.Tick(dt);
            if (Input.GetKeyDown(KeyCode.R)) Gun.StartReload();

            if (RewardPreview) return;
            Director.Tick(dt, regularAlive + pendingRegular, out int wave, out int elites, out bool boss);
            pendingElites += elites;
            pendingBoss |= boss;
            pendingRegular += wave;
            if (pendingBoss && TrySpawn(bossSpec, true)) { pendingBoss = false; return; }
            if (pendingElites > 0 && TrySpawn(Pick(elitePool))) { pendingElites--; return; }
            if (pendingRegular > 0)
            {
                pendingRegular--;
                TrySpawn(Pick(normalPool));
            }
        }
        internal void CycleWeapon(int step)
        {
            if (beam) beam.StopBeam();
            playerView.CycleWeapon(step);
        }

        void LateUpdate()
        {
            if (Playing && !UIPointer && Input.GetMouseButton(0)) TryFireWeapon();
            else if (beam && beam.gameObject.activeSelf) beam.StopBeam();
        }

        internal void TryFireWeapon(Vector3? aimPoint = null)
        {
            if (!Playing) return;
            var round = playerView.Round;
            bool pulse = Gun.TryFire(out var shot, round ? round.cadence : 1f);
            bool laser = round && round.pattern == InstrumentPattern.Focus;
            if (!pulse)
            {
                if (!laser || !beam || !beam.gameObject.activeSelf) return;
                if (Gun.ReloadLeft > 0f) { beam.StopBeam(); return; }
                shot = beamShot;
            }
            else playerView.PlayShot();
            Vector3 origin = MuzzlePosition;
            if (round is WaterGrenadeRound grenade)
            {
                Vector3 aim = aimPoint.HasValue ? (aimPoint.Value - origin).normalized : playerView.ShotDirection(origin, shot.Range);
                Grenades.Get().Launch(this, grenade, shot, origin, aim);
                return;
            }
            // A muzzle against or beyond cover must not spawn a projectile through the surface.
            if (Physics.Linecast(PlayerAimPosition, origin, out var cover, MapMask, QueryTriggerInteraction.Ignore))
            {
                if (beam && beam.gameObject.activeSelf) beam.StopBeam();
                if (pulse)
                {
                    if (round is WaterDropRound drop) drop.Splash(this, cover, origin - PlayerAimPosition, shot.Radius, white);
                    else if (round) round.ImpactAt(this, shot, cover, origin - PlayerAimPosition);
                    else SplashAt(cover, origin - PlayerAimPosition, shot.Radius, true);
                }
                return;
            }
            if (Physics.CheckSphere(origin, round && round.pattern == InstrumentPattern.Horn ? .0001f : shot.Radius, MapMask, QueryTriggerInteraction.Ignore))
            {
                if (beam && beam.gameObject.activeSelf) beam.StopBeam();
                return;
            }

            Vector3 direction = aimPoint.HasValue ? (aimPoint.Value - origin).normalized : playerView.ShotDirection(origin, shot.Range);
            if (laser)
            {
                if (!beam)
                {
                    beam = new GameObject("Focused beam").AddComponent<FocusBeam>();
                    beam.transform.SetParent(transform, true);
                }
                beamShot = shot;
                beam.Trace(this, round, shot, origin, direction, pulse, !aimPoint.HasValue);
            }
            else if (round is WaterDropRound drop) BattleProjectile.Launch(this, origin, direction, shot, true, drop);
            else if (round) InstrumentShots.Get().Launch(this, round, shot, origin, direction);
            else BattleProjectile.Launch(this, origin, direction, shot, true);
        }

        internal void SplashAt(RaycastHit hit, Vector3 incoming, float radius, bool friendly)
        {
            waterDrop.Splash(this, hit, incoming, radius, friendly ? white : black);
        }

        static EnemySpec Pick(List<EnemySpec> pool) => pool[Random.Range(0, pool.Count)];

        internal bool TrySpawn(EnemySpec spec, bool asBoss = false)
        {
            for (int attempt = 0; attempt < 10; attempt++)
            {
                float angle = Random.value * 2 * Mathf.PI;
                float r = Random.Range(waves.nearRadius, Mathf.Max(waves.nearRadius, waves.farRadius));
                Vector2 centre = new Vector2(transform.position.x, transform.position.z);
                Vector2 p = area.ClampPosition(centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r, 1.5f);
                if ((p - centre).sqrMagnitude < waves.nearRadius * waves.nearRadius * .7f) continue;
                if (!ground.Raycast(new Ray(new Vector3(p.x, transform.position.y + 40, p.y), Vector3.down), out var hit, 100)) continue;
                bool measured = spec.restBounds.size != Vector3.zero;
                if (measured && SpawnBlocked(spec, hit.point)) continue;
                var actor = SpawnAt(spec, asBoss, hit.point);
                if (!measured && SpawnBlocked(spec, hit.point, actor))
                {
                    if (asBoss) Boss = null;
                    else if (!spec.elite) regularAlive--;
                    Retire(actor, spec);
                    continue;
                }
                if (palette && (asBoss || spec.elite))
                {
                    nightEnemies.Add(actor);
                    palette.SetNight(true);
                }
                return true;
            }
            return false;
        }

        bool SpawnBlocked(EnemySpec spec, Vector3 point, BattleEnemy ignore = null)
        {
            var rest = spec.restBounds;
            Vector3 centre = point + rest.center + Vector3.up * (spec.hoverHeight - rest.min.y + .015f);
            int mask = MapMask | (1 << EnemyLayer) | (1 << PlayerLayer);
            int count = Physics.OverlapBoxNonAlloc(centre, rest.extents * BattleEnemy.BoxScale, spawnContacts,
                Quaternion.identity, mask, QueryTriggerInteraction.Ignore);
            if (count == spawnContacts.Length) return true;
            for (int i = 0; i < count; ++i)
            {
                var c = spawnContacts[i];
                if (c != ground && (!ignore || c.gameObject != ignore.gameObject)) return true;
            }
            return false;
        }

        internal BattleEnemy SpawnAt(EnemySpec spec, bool asBoss, Vector3 point)
        {
            var pool = idleModels[spec];
            BattleEnemy actor;
            if (pool.Count > 0)
            {
                actor = pool.Pop();
                idleCount--;
            }
            else actor = new GameObject(spec.model.name).AddComponent<BattleEnemy>();
            actor.transform.SetPositionAndRotation(point + Vector3.up * .05f, Quaternion.identity);
            actor.gameObject.SetActive(true);
            actor.Init(this, spec, asBoss);
            Hud.AddMarker(actor.transform, BattleHudView.Marker.Enemy);
            if (asBoss) Boss = actor;
            else if (!spec.elite) regularAlive++;
            return actor;
        }

        internal void Retire(BattleEnemy actor, EnemySpec spec)
        {
#if UNITY_EDITOR || BATTLE_FRAME_TRACE
            using var trace = new BattleFrameTrace.Span(FrameTask.Retire);
            BattleFrameSimulation.Retired(actor);
#endif
            Hud.RemoveMarker(actor.transform);
            if (idleCount >= MaxIdleModels)
            {
                Destroy(actor.gameObject);
                return;
            }
            actor.gameObject.SetActive(false);
            idleModels[spec].Push(actor);
            idleCount++;
        }

        public Vector2 ClampToMap(Vector2 point, float inset) => area.ClampPosition(point, inset);
        public void DamagePlayer(float damage)
        {
#if UNITY_EDITOR || BATTLE_FRAME_TRACE
            if (BattleFrameTrace.Mode == "crowd" || BattleFrameTrace.Mode == "crowdMiss") return;
#endif
            if (!Playing || grace > 0 || damage <= 0) return;
            Hp = Mathf.Max(0, Hp - damage);
            grace = PlayerDef.HitGrace;
            if (Hp <= 0) Show(ScreenState.Defeat);
        }
        public void EnemyDied(BattleEnemy actor, EnemySpec spec, bool killedByPlayer)
        {
            Hud.RemoveMarker(actor.transform);
            if (!actor.IsBoss && !spec.elite) regularAlive--;
            if (nightEnemies.Remove(actor) && (actor.IsBoss || nightEnemies.Count == 0))
                palette.SetNight(false, duringVictory: actor.IsBoss);
            if (killedByPlayer) Kills++;
            if (spec.elite && !actor.IsBoss && killedByPlayer) worldRewards.DropChest(GroundBelow(actor.transform.position));
            if (actor.IsBoss && Playing) Show(ScreenState.Victory);
        }
        Vector3 GroundBelow(Vector3 at)
        {
            return ground.Raycast(new Ray(at + Vector3.up * 3, Vector3.down), out var hit, 12) ? hit.point : at;
        }

        internal bool RollHeartDrop(EnemySpec spec)
        {
            return spec.elite || normalHeartDropChance >= 1f || Random.value < normalHeartDropChance;
        }

        internal void DropLoot(BattleEnemy actor, EnemySpec spec, bool dropHeart)
        {
            Vector3 at = GroundBelow(actor.transform.position);
            if (dropHeart)
            {
                Vector3 side = eyes.transform.right;
                side.y = 0f;
                float spacing = spec.elite && !actor.IsBoss ? 1.15f : .4f;
                var besideOrb = GroundBelow(at + side.normalized * spacing);
                BattleHeartPickup.Drop(this, besideOrb + Vector3.up * .25f);
            }
#if UNITY_EDITOR || BATTLE_FRAME_TRACE
            if (BattleFrameTrace.Mode == "noXP") return;
#endif
            int amount = actor.IsBoss ? 80 : spec.elite ? 48 : 8;
            BattlePickup.Drop(this, at + Vector3.up * .24f, amount);
        }

        internal void CollectHeart() => Hp = Mathf.Min(PlayerDef.MaxHp, Hp + PlayerDef.MaxHp * .5f);

        public void Collect(int amount)
        {
#if UNITY_EDITOR || BATTLE_FRAME_TRACE
            using var trace = new BattleFrameTrace.Span(FrameTask.Collect);
#endif
            Run.AddXp(amount);
            if (Run.Pending > 0 && Playing) NextReward();
        }
        void NextReward()
        {
            BeginReward(RewardSource.Level);
        }

        internal void OpenChestReward(int xp, Part[] preferred)
        {
            Run.AddXp(xp);
            BeginReward(RewardSource.EliteChest, preferred);
        }

        internal void OpenStationReward() => BeginReward(RewardSource.UpgradeStation);

        void BeginReward(RewardSource source, Part[] preferred = null)
        {
            Reward = source;
            FirstChestPick = -1;
            Offers = Run.Roll(source == RewardSource.EliteChest ? 5 : 3, preferred);
            Show(ScreenState.Upgrade);
        }
        public void Choose(int index)
        {
            if (Screen != ScreenState.Upgrade) return;
            if (index < 0)
            {
                if (Reward == RewardSource.EliteChest) return;
                if (Reward == RewardSource.Level) Run.SkipReward();
            }
            else
            {
                if (index >= Offers.Length || index == FirstChestPick) return;
                bool stored = Reward == RewardSource.Level ? Run.TakeReward(Offers[index]) : Run.StoreReward(Offers[index]);
                if (!stored) return;
                if (Reward == RewardSource.EliteChest && FirstChestPick < 0)
                {
                    FirstChestPick = index;
                    return;
                }
            }
            if (Reward == RewardSource.UpgradeStation) worldRewards.ReleaseStationWave();
            Offers = null;
            if (Run.Pending > 0) NextReward(); else Show(ScreenState.Playing);
        }
        void Pause() { if (Playing) Show(ScreenState.Pause); }
        public void OpenBag() => Show(ScreenState.Bag);
        public void Resume() => Show(Offers != null ? ScreenState.Upgrade : ScreenState.Playing);
        void Show(ScreenState state)
        {
            Screen = state;
            Time.timeScale = Playing ? 1 : 0;
            menus.enabled = !Playing;
            Hud.SetPlaying(Playing);
            SetPointer(!Playing || UIPointer);
        }
        static void SetPointer(bool visible)
        {
            Cursor.lockState = visible ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = visible;
        }
        public void Restart()
        {
            Time.timeScale = 1;
#if UNITY_EDITOR
            if (gameObject.scene.buildIndex < 0)
            {
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(gameObject.scene.path,
                    new LoadSceneParameters(LoadSceneMode.Single));
                return;
            }
#endif
            SceneManager.LoadScene(gameObject.scene.buildIndex);
        }
        void OnDestroy()
        {
            if (Hud) Hud.PauseRequested -= Pause;
            Time.timeScale = 1;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}

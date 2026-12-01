using System;
using System.Collections.Generic;
using UnityEngine;
using S.Battle.UI;
using S.World;
using Random = UnityEngine.Random;

namespace S.Battle
{
    [Serializable]
    internal sealed class BattleWorldRewards
    {
        [SerializeField] Animator stationPrefab, chestPrefab;
        [SerializeField] Material stationGuideMaterial;
        [SerializeField, Min(1)] int chestExperience = 120;
        [SerializeField, Tooltip("Optional higher-rarity pool for elite chests. Empty slots use the normal pool.")]
        S.Core.Part[] eliteChestPool = Array.Empty<S.Core.Part>();

        readonly List<Animator> stations = new List<Animator>(), chests = new List<Animator>();
        static readonly int Open = Animator.StringToHash("Open");
        static readonly int SpecialIdle = Animator.StringToHash("SpecialIdle");
        BattleSession game;
        LandscapePlayArea area;
        Animator nearby, opening;
        bool nearChest;
        float elapsed, nextCheck;

        internal string Prompt => !nearby ? null : nearChest ? "F  打开宝箱" : "F  使用升级台";

        internal void Bind(BattleSession owner, LandscapePlayArea arena)
        {
            game = owner;
            area = arena;
            nextCheck = Random.Range(8f, 12f);
        }

        internal static float SpawnChance(float seconds)
        {
            // The last check starts at or after 108 seconds, at most one 12-second interval later.
            return seconds >= 108f ? 1f : 1f - Mathf.Exp(-Mathf.Pow(seconds / 84f, 5f));
        }

        internal void Tick(float dt, bool interact)
        {
            if (stationPrefab && !game.RewardPreview) AdvanceStations(dt);
            if (opening)
            {
                var state = opening.GetCurrentAnimatorStateInfo(0);
                if (state.IsName("Open") && state.normalizedTime >= 1f)
                {
                    UnityEngine.Object.Destroy(opening.gameObject);
                    opening = null;
                    game.OpenChestReward(chestExperience, eliteChestPool);
                }
                return;
            }

            nearby = null;
            float nearest = 2.5f * 2.5f;
            FindNearby(stations, false, ref nearest);
            FindNearby(chests, true, ref nearest);
            if (!interact || !nearby) return;
            var item = nearby;
            nearby = null;
            game.Hud.RemoveMarker(item.transform);
            if (nearChest)
            {
                chests.Remove(item);
                opening = item;
                opening.SetTrigger(Open);
            }
            else
            {
                stations.Remove(item);
                UnityEngine.Object.Destroy(item.gameObject);
                game.OpenStationReward();
            }
        }

        void FindNearby(List<Animator> items, bool chest, ref float nearest)
        {
            foreach (var item in items)
            {
                Vector3 at = item.transform.position;
                float distance = (at - game.transform.position).sqrMagnitude;
                if (!chest) item.SetBool(SpecialIdle, distance <= 25f);
                if (distance > nearest || Physics.Linecast(game.PlayerAimPosition, at + Vector3.up * .6f,
                    BattleSession.MapMask, QueryTriggerInteraction.Ignore)) continue;
                nearby = item;
                nearChest = chest;
                nearest = distance;
            }
        }

        void AdvanceStations(float dt)
        {
            elapsed += dt;
            while (elapsed >= nextCheck)
            {
                float due = nextCheck;
                if (Random.value <= SpawnChance(due) && TryPlaceStation())
                {
                    elapsed -= due;
                    nextCheck = Random.Range(8f, 12f);
                }
                else nextCheck += Random.Range(8f, 12f);
            }
        }

        bool TryPlaceStation()
        {
            Vector3 player = game.transform.position;
            Vector2 center = new Vector2(player.x, player.z);
            for (int i = 0; i < 32; i++)
            {
                Vector2 direction = Random.insideUnitCircle.normalized;
                Vector2 p = area.ClampPosition(center + direction * Random.Range(12f, 28f), 2f);
                if ((p - center).sqrMagnitude >= 36f && PlaceStationAt(p)) return true;
            }
            // Dense cover near the player must not postpone a successful roll.
            float radius = area.Radius - 2f;
            for (float x = -radius; x <= radius; x += 4f)
                for (float z = -radius; z <= radius; z += 4f)
                {
                    var offset = new Vector2(x, z);
                    if (offset.sqrMagnitude < radius * radius && PlaceStationAt(area.Centre + offset)) return true;
                }
            return false;
        }

        bool PlaceStationAt(Vector2 p)
        {
            Bounds bounds = game.ground.bounds;
            var ray = new Ray(new Vector3(p.x, bounds.max.y + 1f, p.y), Vector3.down);
            if (!game.ground.Raycast(ray, out var hit, bounds.size.y + 2f) || hit.normal.y < .8f) return false;
            var obstacles = Physics.OverlapSphere(hit.point + Vector3.up, 1.15f,
                BattleSession.MapMask | (1 << BattleSession.PlayerLayer), QueryTriggerInteraction.Ignore);
            foreach (var obstacle in obstacles)
                if (obstacle != game.ground) return false;
            foreach (var station in stations)
                if ((hit.point - station.transform.position).sqrMagnitude < 9f) return false;
            foreach (var chest in chests)
                if ((hit.point - chest.transform.position).sqrMagnitude < 9f) return false;
            RegisterStation(Place(stationPrefab, hit.point));
            return true;
        }

        internal void RegisterStation(Animator item)
        {
            game.Hud.AddMarker(item.transform, BattleHudView.Marker.Upgrade);
            stations.Add(item);
            if (stationGuideMaterial)
            {
                var guide = new GameObject("Station guide");
                guide.transform.SetParent(item.transform, false);
                guide.AddComponent<StationGuide>().Bind(game, stationGuideMaterial);
            }
        }

        Animator Place(Animator prefab, Vector3 ground)
        {
            var yaw = Quaternion.AngleAxis(Random.Range(0f, 360f), Vector3.up);
            return UnityEngine.Object.Instantiate(prefab, ground, yaw * prefab.transform.rotation);
        }

        internal void ReleaseStationWave() => StationShockwave.Emit(game, stationGuideMaterial);

        internal void RegisterChest(Animator item)
        {
            chests.Add(item);
            game.Hud.AddMarker(item.transform, BattleHudView.Marker.Chest);
        }

        internal void DropChest(Vector3 ground)
        {
            if (chestPrefab) RegisterChest(Place(chestPrefab, ground));
        }
    }
}

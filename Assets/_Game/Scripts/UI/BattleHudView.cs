using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using S.Core;

namespace S.Battle.UI
{
    public sealed class BattleHudView : MonoBehaviour
    {
        public enum Marker { Enemy, Chest, Upgrade }
        [SerializeField] BattleHudBar boss, health, experience;
        [SerializeField] Text timerText, healthText, levelText, ammoText;
        [SerializeField] Image reticle, playerArrow;
        [SerializeField] BattleHitMarker hitMarker;
        [SerializeField] RectTransform map;
        [SerializeField] Image[] markerTemplates, slotSelection, slotIcons;
        [SerializeField] Button pauseButton;
        [SerializeField, Min(1)] float mapRange = 32f;
        public Button PauseButton => pauseButton;
        public BattleHudBar BossBar => boss;
        public event Action PauseRequested;
        readonly Dictionary<Transform, Image> markers = new Dictionary<Transform, Image>();
        readonly List<Transform> expired = new List<Transform>();
        [SerializeField] Sprite bulletIcon, modifierIcon;
        readonly Stack<Image> unusedEnemyMarkers = new Stack<Image>();
        readonly ChainItem[] shownItems = new ChainItem[3];
        BattleSession game;
        int shownHp = -1, shownSeconds = -1, selectedSlot = -1;
        (int xp, int need, int level) shownExperience;
        (int ammo, int capacity, bool reloading) shownWeapon;
        float shownBossHp = -1f, shownBossMax = -1f;
        Transform player;

        void OnEnable()
        {
            pauseButton.onClick.AddListener(RequestPause);
            hitMarker.enabled = reticle.enabled;
        }
        void OnDisable()
        {
            pauseButton.onClick.RemoveListener(RequestPause);
            hitMarker.enabled = false;
        }
        internal void Bind(BattleSession session)
        {
            game = session;
            SetMapPlayer(session.transform);
            SyncValues();
        }

        internal void SetPlaying(bool value)
        {
            pauseButton.interactable = value;
            reticle.enabled = value;
            hitMarker.enabled = value;
        }

        void SyncValues()
        {
            int hp = Mathf.CeilToInt(game.Hp);
            if (hp != shownHp)
            {
                SetHealth(hp, (int)PlayerDef.MaxHp);
                shownHp = hp;
            }
            var run = game.Run;
            var xp = (run.Xp, run.Need, run.Level);
            if (xp != shownExperience)
            {
                SetExperience(xp.Xp, xp.Need, xp.Level);
                shownExperience = xp;
            }
            int seconds = Mathf.Max(0, Mathf.CeilToInt(game.waves.bossAt - game.Director.Elapsed));
            if (seconds != shownSeconds)
            {
                SetTime(seconds);
                shownSeconds = seconds;
            }
            var gun = game.Gun;
            var weapon = (gun.Ammo, gun.Capacity, reloading: gun.ReloadLeft > 0f);
            if (weapon != shownWeapon)
            {
                if (weapon.reloading) SetText(ammoText, "装填中");
                else SetAmmo(weapon.Ammo, weapon.Capacity);
                shownWeapon = weapon;
            }
            var target = game.Boss;
            float hpNow = target ? target.Hp : 0f;
            float hpMax = target ? target.MaxHp : 0f;
            if (hpNow != shownBossHp || hpMax != shownBossMax)
            {
                SetBoss(hpNow, hpMax);
                shownBossHp = hpNow;
                shownBossMax = hpMax;
            }
            for (int i = 0; i < shownItems.Length; i++)
            {
                var item = run.Equipment[i];
                if (item == shownItems[i] && selectedSlot == gun.LastFiredSlot) continue;
                Sprite icon = item == null ? null : Parts.IsBullet(item.Kind) ? bulletIcon : modifierIcon;
                SetSlot(i, icon, item != null && Parts.IsBullet(item.Kind) && i == gun.LastFiredSlot);
                shownItems[i] = item;
            }
            selectedSlot = gun.LastFiredSlot;
        }

        void RequestPause() => PauseRequested?.Invoke();
        static float Fraction(float current, float max) => max > 0 ? Mathf.Clamp01(current / max) : 0;
        static void SetText(Text label, string value) { if (label.text != value) label.text = value; }
        public void SetBoss(float current, float max)
        {
            boss.SetValue(Fraction(current, max));
            boss.gameObject.SetActive(current > 0 && max > 0);
        }
        public void SetHealth(int current, int max)
        {
            health.SetValue(Fraction(current, max));
            SetText(healthText, $"{current} / {max}");
        }
        public void SetExperience(int current, int max, int level)
        {
            experience.SetValue(Fraction(current, max));
            SetText(levelText, $"Lv. {level}");
        }
        public void SetTime(int seconds) => SetText(timerText, $"{seconds/60:00}:{seconds%60:00}");
        public void SetAmmo(int current, int max) => SetText(ammoText, $"{current} / {max}");
        public void SetSlot(int index, Sprite icon, bool selected)
        {
            slotSelection[index].enabled = selected;
            slotIcons[index].sprite = icon;
            slotIcons[index].enabled = icon;
        }
        public void ConfirmHit(bool lethal = false) => hitMarker.Show(lethal);
        public void SetMapPlayer(Transform target) => player = target;
        public void AddMarker(Transform target, Marker kind)
        {
            if (!target) return;
            RemoveMarker(target);
            var icon = kind == Marker.Enemy && unusedEnemyMarkers.Count > 0
                ? unusedEnemyMarkers.Pop() : Instantiate(markerTemplates[(int)kind], map, false);
            icon.enabled = false;
            icon.transform.SetSiblingIndex(playerArrow.transform.GetSiblingIndex());
            markers.Add(target, icon);
            icon.gameObject.SetActive(true);
        }
        public void RemoveMarker(Transform target)
        {
            if (!markers.TryGetValue(target, out var icon)) return;
            markers.Remove(target);
            icon.gameObject.SetActive(false);
            if (icon.sprite == markerTemplates[(int)Marker.Enemy].sprite) unusedEnemyMarkers.Push(icon);
            else Destroy(icon.gameObject);
        }
        internal Vector2 MapOffset(Vector3 worldPosition)
        {
            Vector3 delta = worldPosition - player.position;
            return new Vector2(delta.x, delta.z) / mapRange;
        }

        void LateUpdate()
        {
            if (game) SyncValues();
            if (player) playerArrow.rectTransform.localRotation = Quaternion.Euler(0, 0, -player.eulerAngles.y);
            foreach (var pair in markers)
            {
                if (!pair.Key) { expired.Add(pair.Key); continue; }
                bool visible = player && pair.Key.gameObject.activeInHierarchy;
                if (visible)
                {
                    var position = MapOffset(pair.Key.position);
                    visible = position.sqrMagnitude <= 1;
                    float limit = (Mathf.Min(map.rect.width,map.rect.height) - pair.Value.rectTransform.rect.width) * .5f;
                    if (visible) pair.Value.rectTransform.anchoredPosition = position * limit;
                }
                if (pair.Value.enabled != visible) pair.Value.enabled = visible;
            }
            foreach (var target in expired) RemoveMarker(target);
            expired.Clear();
        }
    }
}

using System;
using System.Collections;
using System.IO;
using S.Battle;
using S.Battle.UI;
using S.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class BattleHudPlayCheck
{
    const string Armed = "BattleHudPlayCheck.Running";
    static IEnumerator steps;
    static double deadline;

    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Use workspace/tools/test.ps1 -Suite ArenaHudPlay");
        EditorSceneManager.OpenScene("Assets/_Game/Res/Scene/Arena/Arena_Scene_Map01.unity");
        SessionState.SetBool(Armed, true);
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Register() => EditorApplication.update += Tick;

    static void Tick()
    {
        if (!SessionState.GetBool(Armed,false) || !Application.isPlaying) return;
        try
        {
            if (steps == null)
            {
                deadline = EditorApplication.timeSinceStartup + 40;
                steps = Exercise();
            }
            Require(EditorApplication.timeSinceStartup < deadline, "Timed out waiting for gameplay");
            if (steps.MoveNext()) return;
            Debug.Log("BATTLE HUD PLAY PASS");
            SessionState.SetBool(Armed,false);
            EditorApplication.Exit(0);
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            SessionState.SetBool(Armed,false);
            EditorApplication.Exit(1);
        }
    }

    static IEnumerator Exercise()
    {
        var game = Object.FindAnyObjectByType<BattleSession>();
        var views = Object.FindObjectsByType<BattleHudView>(FindObjectsSortMode.None);
        Require(game && views.Length == 1 && EventSystem.current, "Expected one live HUD and event system");
        var hud = views[0];
        var reticle = hud.transform.Find("Reticle").GetComponent<Image>();
        var idle = reticle.sprite;
        var ne = reticle.transform.Find("Hit NE").GetComponent<Image>();
        var se = reticle.transform.Find("Hit SE").GetComponent<Image>();
        Require(!ne.enabled && !se.enabled, "Hit overlay should start hidden");
        Require(reticle.rectTransform.rect.height <= 50f && reticle.rectTransform.rect.width >= 70f,
                "Idle arcs should leave room for the hit marks");
        var menus = hud.GetComponent<BattleMenus>();
        var map = hud.transform.Find("Minimap");
        var health = hud.transform.Find("Battle_Prefab_HPBar/Health Value").GetComponent<Text>();
        var ammo = hud.transform.Find("Ammo").GetComponent<Text>();
        Require(menus && !menus.enabled && idle && health.text=="100 / 100", "Initial HUD setup");
        var enemy = Object.FindAnyObjectByType<BattleEnemy>();
        while (!enemy) { yield return null; enemy = Object.FindAnyObjectByType<BattleEnemy>(); }
        game.enabled = false; // Hold the director steady while checking individual marker lifetimes.
        int marked = ActiveEnemyMarkers(map);
        Require(marked > 0, "Spawned enemies are not on the map");
        var miss = new Shot { Damage=5, Speed=80, Radius=.04f, Range=1 };
        BattleProjectile.Launch(game, game.transform.position + Vector3.up*40, Vector3.up, miss,true);
        float until = Time.realtimeSinceStartup + .2f;
        while (Time.realtimeSinceStartup < until) { Require(reticle.sprite==idle && !ne.enabled && !se.enabled,"Miss confirmed as hit"); yield return null; }

        // Fixed frame steps keep successive projectiles inside the same burst on any test machine.
        Time.captureDeltaTime = 1f / 60f;
        float hp = enemy.Hp;
        ShootAt(game,enemy,5);
        while (enemy.Hp == hp) yield return null;
        Require(enemy.Hp==hp-5 && reticle.sprite==idle && ne.enabled && se.enabled &&
                ne.color.g > .9f, "First hit must add light strokes over the original reticle");
        foreach (Transform arm in reticle.transform)
        {
            var image = arm.GetComponent<Image>();
            var rt = image.rectTransform;
            Require(image.enabled && image.GetComponent<Outline>() && rt.rect.width >= 21f && rt.rect.height >= 6f,
                    "Confirmed hits require four broad, outlined strokes");
            float innerTip = rt.anchoredPosition.magnitude - rt.rect.width * .5f;
            Require(innerTip >= 8.5f && innerTip <= 13.5f,
                    "The normal hit tips should gather close to the open aiming center");
        }
        for (int shot = 0; shot < 4; shot++)
        {
            hp = enemy.Hp;
            ShootAt(game, enemy, 1);
            while (enemy.Hp == hp) yield return null;
            bool neEmphasized = ne.rectTransform.sizeDelta.x > se.rectTransform.sizeDelta.x;
            Require(ne.enabled && se.enabled && neEmphasized == (shot % 2 == 1) && reticle.sprite == idle,
                    "Rapid shots should alternate diagonal emphasis over the fixed aim");
        }
        while (ne.enabled) yield return null;
        Require(!se.enabled && reticle.enabled && reticle.sprite==idle, "Burst did not return to idle");
        int kills = game.Kills;
        marked = ActiveEnemyMarkers(map);
        ShootAt(game,enemy,enemy.Hp+1);
        while (game.Kills==kills) yield return null;
        Require(reticle.sprite==idle && ne.enabled && ne.color.g < .5f,
                "Lethal shot should show coral strokes over the original aim");
        float killTip = ne.rectTransform.anchoredPosition.magnitude - ne.rectTransform.rect.width * .5f;
        Require(killTip >= 10.5f && killTip <= 15.5f, "Kill strokes should also contract toward the center");
        hud.ConfirmHit(true);
        hud.ConfirmHit();
        Require(ne.color.g < .5f, "A same-frame hit masked the kill confirmation");
        Time.captureDeltaTime = 0f;
        Require(ActiveEnemyMarkers(map)==marked-1,$"Enemy still marked after death: {marked} -> {ActiveEnemyMarkers(map)}");
        game.DamagePlayer(5);
        Require(game.Gun.TryFire(out _), "Unable to spend ammunition");
        while (health.text!="95 / 100" || ammo.text!="29 / 30") yield return null;
        game.Gun.StartReload();
        while (ammo.text!="装填中") yield return null;
        var pointer = new PointerEventData(EventSystem.current) { button=PointerEventData.InputButton.Left };
        ExecuteEvents.Execute(hud.PauseButton.gameObject,pointer,ExecuteEvents.pointerClickHandler);
        Require(game.Screen==ScreenState.Pause && menus.enabled && Time.timeScale==0,"Pause action");
        Require(!ne.enabled && !se.enabled && !reticle.enabled, "Pause left aiming graphics on screen");
        game.Resume();
        Require(reticle.enabled && reticle.sprite == idle && !ne.enabled, "Resume left stale hit feedback");
        game.Collect(game.Run.Need);
        Require(game.Screen==ScreenState.Upgrade && menus.enabled,"Upgrade menu");
        game.OpenBag();Require(game.Screen==ScreenState.Bag && menus.enabled,"Bag menu");
        game.Resume();game.Choose(-1);
        Require(game.Playing && !menus.enabled && Time.timeScale==1,"Return to gameplay");
        while(hud.transform.Find("Battle_Prefab_XPBar/Level").GetComponent<Text>().text!="Lv. 2") yield return null;
        game.waves.bossAt = 0;
        game.enabled = true;
        while (!game.Boss || !hud.BossBar.gameObject.activeSelf) yield return null;
        Require(hud.BossBar.Value == 1f,"Boss health bar did not initialize");
        ShootAt(game,game.Boss,game.Boss.MaxHp+1);
        while (game.Screen!=ScreenState.Victory) yield return null;
        while (hud.BossBar.gameObject.activeSelf) yield return null;
        Require(menus.enabled, "Victory menu missing");
    }

    static int ActiveEnemyMarkers(Transform map)
    {
        int count=0;
        foreach (Transform child in map)
            if (child.gameObject.activeSelf && child.name.StartsWith("Enemy",StringComparison.Ordinal)) count++;
        return count;
    }

    static void ShootAt(BattleSession game,BattleEnemy enemy,float damage)
    {
        Physics.SyncTransforms();
        var bounds=enemy.GetComponent<BoxCollider>().bounds;
        var start=bounds.center+Vector3.up*(bounds.extents.y+.3f);
        var shot=new Shot { Damage=damage, Speed=100, Radius=.1f, Range=5 };
        BattleProjectile.Launch(game,start,Vector3.down,shot,true);
    }
    static void Require(bool condition,string message)
    {
        if(!condition) throw new InvalidDataException(message);
    }
}

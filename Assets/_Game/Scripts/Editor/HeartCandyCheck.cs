using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using S.Battle;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class HeartCandyCheck
{
    // Used by the Map01 pickup Play test. Spawn at a known, reachable point and let the actual
    // enemy death, burst, pickup magnet and HUD run normally.
    public static IEnumerator Exercise(BattleSession game)
    {
        Time.captureDeltaTime = 1f / 30f;
        UnityEngine.Random.InitState(785);
        var rateField = typeof(BattleSession).GetField("normalHeartDropChance", BindingFlags.Instance | BindingFlags.NonPublic);
        var settings = new SerializedObject(game);
        var chance = settings.FindProperty("normalHeartDropChance");
        Check(Mathf.Approximately(chance.floatValue, .005f), "Map01 normal drop rate");
        var regular = game.roster.First(s => !s.elite);
        var elite = game.roster.First(s => s.elite && !s.boss);
        var spawn = typeof(BattleSession).GetMethod("SpawnAt", BindingFlags.Instance | BindingFlags.NonPublic);
        var die = typeof(BattleEnemy).GetMethod("Die", BindingFlags.Instance | BindingFlags.NonPublic);
        Vector3 at = game.transform.position + game.transform.forward * 4f;
        BattleEnemy NewEnemy(EnemySpec spec) => (BattleEnemy)spawn.Invoke(game, new object[]{spec,false,at});
        BattleHeartPickup[] Hearts() => Object.FindObjectsByType<BattleHeartPickup>(FindObjectsSortMode.None);
        void SetChance(float v) { rateField.SetValue(game, v); }
        void SetMagnetOnHeart()
        {
            // Isolate HP from the level-up modal, which the XP suite tests separately.
            foreach (var dew in Object.FindObjectsByType<BattlePickup>(FindObjectsSortMode.None)) dew.gameObject.SetActive(false);
            game.pickupRadius=100f;
        }
        void ClearReward() { if(game.Screen==ScreenState.Upgrade) game.Choose(-1); }
        game.GetComponent<S.Player.LandscapeWalkTest>().enabled = false;
        game.enabled=false;
        game.pickupRadius=.1f;
        SetChance(0);
        var enemy=NewEnemy(regular);
        Check(enemy.Hit(enemy.MaxHp),"Test kill failed: "+game.Screen);
        while(enemy.gameObject.activeSelf) yield return null;
        Check(Hearts().Length==0,"Zero-rate normal kill dropped health");

        game.DamagePlayer(74f);
        float before=game.Hp;
        Check(before==26f,"Test player injury failed");
        enemy=NewEnemy(elite);
        Check(enemy.Hit(enemy.MaxHp),"Test kill failed: "+game.Screen);
        Check(game.Hp==before && Hearts().Length==0,"Elite kill healed or dropped immediately");
        while(Hearts().Length==0) yield return null;
        Check(enemy.gameObject.activeSelf && Object.FindObjectsByType<BattlePickup>(FindObjectsSortMode.None).Length>=2,
              "Elite candy must accompany experience during burst");
        var heart=Hearts().Single();
        var mesh=heart.GetComponent<MeshFilter>().sharedMesh;
        Check(AssetDatabase.GetAssetPath(mesh).EndsWith("Battle_Model_HeartCandy.obj"),"Heart mesh missing");
        int start=Time.frameCount;
        while(Time.frameCount<start+65) yield return null;
        Check(Hearts().Length==1 && game.Hp==before,$"Resting candy count={Hearts().Length} hp={game.Hp} expected={before} radius={game.pickupRadius} distance={Vector3.Distance(game.transform.position, heart.transform.position)}");
        SetMagnetOnHeart();
        while(heart.gameObject.activeSelf) { ClearReward(); yield return null; }
        Check(game.Hp==before+50f,"Heart did not heal half maximum HP");
        ClearReward();
        game.pickupRadius=.1f;
        SetChance(1f);
        enemy=NewEnemy(regular);
        die.Invoke(enemy,new object[]{false});
        while(enemy.gameObject.activeSelf) yield return null;
        Check(Hearts().Length==0,"Non-player death rolled a heart");
        enemy=NewEnemy(regular);
        Check(enemy.Hit(enemy.MaxHp),"Test kill failed: "+game.Screen);
        while(enemy.gameObject.activeSelf) yield return null;
        Check(Hearts().Single()==heart,"Forced regular drop or pool reuse failed");
        SetMagnetOnHeart();
        while(heart.gameObject.activeSelf) { ClearReward(); yield return null; }
        Check(game.Hp==100f,"Heart overhealed");
        ClearReward();
        game.pickupRadius=.1f;
        enemy=NewEnemy(elite);
        Check(enemy.Hit(enemy.MaxHp),"Test kill failed: "+game.Screen);
        while(enemy.gameObject.activeSelf) { ClearReward(); yield return null; }
        Check(Hearts().Length == 1, "Expected one elite drop at full health before entering pickup range");
        SetMagnetOnHeart();
        start=Time.frameCount;
        while(Time.frameCount<start+18) { ClearReward(); yield return null; }
        Check(Hearts().Length==1 && game.Hp==100f,$"Full health check: count={Hearts().Length} hp={game.Hp} screen={game.Screen} frame={Time.frameCount}");
        game.enabled=true;
        float until=Time.time+.35f;
        while(Time.time < until) { ClearReward(); yield return null; }
        game.DamagePlayer(10f);
        while(heart.gameObject.activeSelf) { ClearReward(); yield return null; }
        Check(game.Hp==100f,"Saved candy could not be collected");
        SetChance(.005f);
        Debug.Log("HEART CANDY PLAY PASS");
    }

    static void Check(bool ok, string message)
    {
        if(!ok) throw new InvalidOperationException(message);
    }
}

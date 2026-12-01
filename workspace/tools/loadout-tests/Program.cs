using System;
using System.Linq;
using S.Core;

static class Program
{
    static int passed;
    static void Check(bool ok, string name)
    {
        if (!ok) throw new Exception(name);
        passed++;
    }
    static void Main(string[] args)
    {
        if (args.SequenceEqual(new[] { "EnemyHealth" }))
        {
            EnemyHealth();
            Console.WriteLine($"{passed} enemy health checks passed");
            return;
        }
        EnemyHealth();
        Waves();
        Inventory();
        Shooting();
        Console.WriteLine($"{passed} battle rule checks passed");
    }
    static void EnemyHealth()
    {
        var director = new RunDirector(new SpawnRules());
        var gun = new GunRuntime(new[] { new ChainItem(Part.Standard) });
        Check(gun.TryFire(out var shot), "opening standard shot");
        float normal = director.SpawnHealth(false, false, false);
        float bomber = director.SpawnHealth(false, false, true);
        Check(Math.Ceiling(normal / shot.Damage) == 5, "five standard hits to kill an ordinary enemy");
        Check(Math.Ceiling(bomber / shot.Damage) == 4, "four standard hits to kill a bomber");
        Check(director.SpawnHealth(false, true, false) == 145, "elite base health");
        Check(director.SpawnHealth(true, true, false) == 1250, "boss health overrides elite");
        director.Tick(480f, 0, out _, out _, out _);
        Check(Math.Abs(director.SpawnHealth(false, false, false) - normal * 1.8f) < .001f, "health follows threat");
    }
    static void Waves()
    {
        var d = new RunDirector(new SpawnRules());
        d.Tick(0,0,out int batch,out int elite,out bool boss);
        Check(batch==0 && elite==0 && !boss,"paused");
        d.Tick(.01f,0,out batch,out _,out _);
        Check(batch==2 && d.Cap==14,"opening group");
        d.Tick(239.99f,200,out batch,out elite,out boss);
        Check(batch==0 && elite==1 && !boss,"elite even at ordinary cap");
        Check(d.Cap==43 && Math.Abs(d.Interval-1.7)<.001,"4 minute pressure");
        d.Tick(240,70,out batch,out elite,out boss);
        Check(batch==2 && elite==2 && boss,"crossed deadlines and cap");
        d.Tick(300,0,out batch,out elite,out boss);
        Check(batch==9 && d.Cap==72 && d.Pressure==1 && elite==0 && !boss,"endless regular waves");
    }
    static void Inventory()
    {
        var run=new RunState(7);
        Check(!run.Move(0,8),"cannot lose only equipped bullet");
        run.AddXp(14); Check(run.Pending==0,"below level");
        run.AddXp(1); Check(run.Pending==1 && run.Level==2 && run.Xp==0,"level up");
        var choices=run.Roll();
        Check(choices.Length==3 && choices.Distinct().Count()==3,"unique choices");
        Check(run.TakeReward(Part.Standard) && run.Pending==0,"reward consumed once");
        Check(run.Move(8,0) && run.Equipment[0].Level==2 && run.Bag[0]==null,"bag to equipped fusion");
        run.Bag[0]=new ChainItem(Part.Standard); run.Bag[1]=new ChainItem(Part.Standard);
        Check(run.Move(8,9) && run.Move(9,0) && run.Equipment[0].Level==3,"max fusion");
        run.Bag[0]=new ChainItem(Part.Standard){Level=3};
        Check(!ItemFusion.CanMerge(run.Bag[0],run.Equipment[0]),"cap");
        run.AddXp(1000000);
        Check(run.Level==20 && run.Pending==18 && run.Xp==0,"multiple levels and cap");
        Array.Fill(run.Bag,new ChainItem(Part.Heavy));
        Check(!run.TakeReward(Part.Light) && run.Pending==18,"full bag preserves reward");
        run.SkipReward(); Check(run.Pending==17,"skip one choice");
    }
    static void Shooting()
    {
        var slots=new ChainItem[8];
        for(int i=0;i<4;i++) slots[i]=new ChainItem((Part)i);
        var gun=new GunRuntime(slots);
        foreach(float damage in new[]{18f,12f,37f,23f})
        {
            Check(gun.TryFire(out var shot) && shot.Damage==damage,"single shot rotation");
            Check(!gun.TryFire(out _),"interval");
            gun.Tick(1);
        }
        Check(gun.Ammo==26,"ammo");
        foreach(var part in new[]{Part.Amplifier,Part.Accelerator,Part.Caliber,Part.LongRange,Part.Magazine,Part.QuickReload})
        {
            var a=new[]{new ChainItem(Part.Standard),new ChainItem(part)};
            var g=new GunRuntime(a);
            Check(g.TryFire(out var s),"mod shot "+part);
            g.StartReload();
            bool effective=part switch {
                Part.Amplifier=>s.Damage>18, Part.Accelerator=>s.Speed>64,
                Part.Caliber=>s.Radius>.085f, Part.LongRange=>s.Range>48,
                Part.Magazine=>g.Capacity==40, _=>g.ReloadLeft<1.5f };
            Check(effective,"modifier "+part);
            g.Tick(2);Check(g.Ammo==g.Capacity,"reload fills");
        }
    }
}

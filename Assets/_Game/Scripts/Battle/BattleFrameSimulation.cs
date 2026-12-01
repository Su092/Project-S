#if UNITY_EDITOR || BATTLE_FRAME_TRACE
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace S.Battle
{
    [DefaultExecutionOrder(-31000)]
    public sealed class BattleFrameSimulation : MonoBehaviour
    {
        const float Warmup = 3f, RoundSeconds = 4.5f;
        const int Rounds = 4;
        static BattleFrameSimulation current;
        readonly List<BattleEnemy> actors = new List<BattleEnemy>(100);
        readonly BattleEnemy[] cohort = new BattleEnemy[4];
        EnemySpec[] models;
        BattleSession game;
        string mode, output;
        int previousRound = -1;
        double started;
        Vector3 origin, heading;
        Quaternion view;
        bool manual, crowd, useDirector;
        EnemySpec[] normal;
        int seeded;
#if UNITY_EDITOR || (DEVELOPMENT_BUILD && BATTLE_FRAME_TRACE)
        string profileFile;
        bool profiling;
#endif
        internal static bool Auto => current && !current.manual;
        internal static Vector2 Movement { get; private set; }
        internal static void Registered(BattleEnemy actor) { if (current) current.actors.Add(actor); }
        internal static void Retired(BattleEnemy actor) { if (current) current.actors.Remove(actor); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            var args = Environment.GetCommandLineArgs();
            int which = Array.IndexOf(args,"-battleTrace"), where = Array.IndexOf(args,"-traceDir");
            if (which < 0) return;
            if (where < 0 || where+1 >= args.Length || which+1 >= args.Length) throw new ArgumentException("Missing trace mode or directory");
            Begin(args[which+1],args[where+1]);
        }

        public static void Begin(string mode, string directory)
        {
            if (current) throw new InvalidOperationException("A frame capture is already running");
            var g = FindAnyObjectByType<BattleSession>();
            if (!g) throw new InvalidOperationException("Open Map01 and enter Play mode first.");
            var runner = g.gameObject.AddComponent<BattleFrameSimulation>();
            runner.game = g;
            runner.mode = mode;
            runner.manual = mode == "manual";
            runner.output = Path.GetFullPath(directory);
            runner.actors.AddRange(FindObjectsByType<BattleEnemy>());
            runner.origin = g.transform.position;
            runner.heading = g.transform.forward;
            runner.view = g.transform.rotation;
            runner.models = Array.FindAll(g.roster,s => !s.elite && s.role == EnemyRole.Melee);
            runner.crowd = mode == "crowd" || mode == "crowdMiss";
            runner.useDirector = mode == "live" || runner.crowd;
            if (!runner.manual)
            {
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-traceHideHud") >= 0)
                    g.Hud.gameObject.SetActive(false);
                Application.runInBackground = true;
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                UnityEngine.Random.InitState(37219);
                g.enabled = runner.useDirector;
                if (runner.crowd)
                {
                    g.Director.Tick(400f,0,out _,out _,out _);
                    runner.normal = Array.FindAll(g.roster,s => !s.elite);
                }
            }
            current = runner;
            BattleFrameTrace.Start(mode,runner.output);
            runner.started = Time.realtimeSinceStartupAsDouble;
#if UNITY_EDITOR || (DEVELOPMENT_BUILD && BATTLE_FRAME_TRACE)
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-traceProfile") >= 0)
                runner.profileFile = Path.Combine(runner.output,"main-thread.raw");
#endif
        }

        void Update()
        {
            double elapsed = Time.realtimeSinceStartupAsDouble - started;
#if UNITY_EDITOR || (DEVELOPMENT_BUILD && BATTLE_FRAME_TRACE)
            if (profileFile != null)
            {
                if (!profiling && elapsed >= Warmup)
                {
                    UnityEngine.Profiling.Profiler.logFile = profileFile;
                    UnityEngine.Profiling.Profiler.enableBinaryLog = true;
                    UnityEngine.Profiling.Profiler.enabled = true;
                    profiling = true;
                }
                if (profiling && (Time.frameCount & 31) == 0)
                {
                    UnityEngine.Profiling.Profiler.BeginSample("BattleTrace.Frame_" + Time.frameCount);
                    UnityEngine.Profiling.Profiler.EndSample();
                }
                if (profiling && elapsed >= Warmup + 8) StopProfiler();
            }
#endif
            int round = manual ? 0 : elapsed < Warmup ? -1 : (int)((elapsed-Warmup)/RoundSeconds);
            int live = 0;
            foreach (var actor in actors) if (actor.Hp > 0) live++;
            if (!BattleFrameTrace.BeginFrame(round,game,live,actors.Count-live))
            {
                Finish("frame buffer full"); return;
            }
            if (elapsed >= (manual ? 30 : mode == "live" ? 35 : Warmup + Rounds*RoundSeconds))
            {
                Finish("complete"); return;
            }
            if (manual) return;
            if (game.Screen == ScreenState.Upgrade) game.Choose(-1);
            if (!game.Playing)
            {
                if (game.Screen == ScreenState.Defeat) Finish("player defeated");
                return;
            }
            game.transform.rotation = view;
            Movement = new Vector2(.65f * Mathf.Cos((float)elapsed * 2f),0);
            if (!useDirector) game.Gun.Tick(Time.deltaTime);
            if (crowd && seeded < 48 && game.TrySpawn(normal[seeded % normal.Length])) seeded++;
            if (round < 0) return;
            if (round != previousRound)
            {
                if (mode != "move" && !useDirector) Populate(round);
                previousRound = round;
            }
            double within = elapsed - Warmup - RoundSeconds*round;
            if (mode == "move" || (!useDirector && (within < .6 || within > 2.6))) return;
            Vector3 muzzle = game.MuzzlePosition;
            Vector3 aimPoint = muzzle + Vector3.up * 48f;
            if (mode != "miss" && mode != "crowdMiss")
            {
                var target = Nearest(muzzle);
                if (!target) return;
                aimPoint = target.Aim;
            }
            game.TryFireWeapon(aimPoint);
        }

        BattleEnemy Nearest(Vector3 muzzle)
        {
            BattleEnemy nearest = null;
            float best = float.PositiveInfinity;
            foreach (var a in actors)
            {
                if (a.Hp <= 0) continue;
                float d = (a.Aim-muzzle).sqrMagnitude;
                if (d < best) { best = d; nearest = a; }
            }
            return nearest;
        }

        void Populate(int round)
        {
            UnityEngine.Random.InitState(37219+round);
            for (int i=0;i<cohort.Length;i++)
            {
                var model = models[i % models.Length];
                if (cohort[i] && cohort[i].gameObject.activeSelf && cohort[i].Hp > 0)
                    game.Retire(cohort[i],model);
            }
            for (int i=0;i<cohort.Length;i++)
            {
                var model = models[i % models.Length];
                var p = origin + heading * (7 + i%2) + view * Vector3.right * ((i-1.5f)*1.25f);
                if (!game.ground.Raycast(new Ray(p+Vector3.up*20,Vector3.down),out var hit,60))
                    throw new InvalidOperationException("Diagnostic formation outside map");
                cohort[i] = game.SpawnAt(model,false,hit.point);
            }
        }

#if UNITY_EDITOR || (DEVELOPMENT_BUILD && BATTLE_FRAME_TRACE)
        void StopProfiler()
        {
            if (!profiling) return;
            UnityEngine.Profiling.Profiler.enabled = false;
            UnityEngine.Profiling.Profiler.enableBinaryLog = false;
            UnityEngine.Profiling.Profiler.logFile = "";
            profiling = false;
            profileFile = null;
        }
#endif

        void Finish(string outcome)
        {
#if UNITY_EDITOR || (DEVELOPMENT_BUILD && BATTLE_FRAME_TRACE)
            StopProfiler();
#endif
            BattleFrameTrace.Save(outcome);
            Debug.Log("Frame trace " + outcome + " " + output);
            current = null;
            if (!manual)
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.Exit(outcome == "complete" ? 0 : 2);
#else
                Application.Quit(outcome == "complete" ? 0 : 2);
#endif
            }
            enabled = false;
            Destroy(this);
        }

        void OnDestroy()
        {
            if (current != this) return;
            if (BattleFrameTrace.Active) BattleFrameTrace.Save("interrupted");
            current = null;
        }
    }
}
#endif

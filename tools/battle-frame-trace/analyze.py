"""Summarize adjacent-Update wall times and independently timestamped engine samples."""
import argparse
from bisect import bisect_left
import csv
import math
from pathlib import Path
from statistics import mean

TASKS = "Spawn Shot Hit Death Drop OrbCreate DeathPose InkBuild InkDeform Retire Collect InkFootprints InkMesh InkSurface EnemyAI MoveEnemy LivePose ProjectileStep GrassSubmit HudGUI".split()


def percentile(values, fraction):
    ordered = sorted(values)
    return ordered[max(0, math.ceil(len(ordered) * fraction) - 1)]


def write_rows(path, rows):
    if not rows:
        return
    with path.open("w", newline="", encoding="utf-8-sig") as stream:
        writer = csv.DictWriter(stream, fieldnames=dict.fromkeys(key for row in rows for key in row))
        writer.writeheader()
        writer.writerows(rows)


def load(path):
    with path.open(encoding="utf-8-sig", newline="") as stream:
        return [{k: float(v) for k, v in row.items()} for row in csv.DictReader(stream)]


def describe(rows):
    ms = [r["wall_ms"] for r in rows]
    return dict(frames=len(ms), seconds=round(sum(ms)/1000,3), fps=round(1000/mean(ms),1),
                p50_ms=percentile(ms,.5), p95_ms=percentile(ms,.95), p99_ms=percentile(ms,.99),
                max_ms=max(ms), frames_10ms=sum(t >= 10 for t in ms),
                pct_10ms=round(100*sum(t >= 10 for t in ms)/len(ms),2),
                deaths=int(sum(r["Death_n"] for r in rows)), inks=int(sum(r["InkBuild_n"] for r in rows)),
                gc0=int(sum(r["gc0"] for r in rows)))


def slowest_window(frames, duration_ms):
    """Find the lowest FPS over contiguous completed frames spanning the requested time."""
    left = 0
    elapsed = 0.0
    lowest = float("inf")
    bounds = None
    for right, frame in enumerate(frames):
        if right and frame["frame"] != frames[right-1]["frame"] + 1:
            left, elapsed = right, 0.0
        elapsed += frame["wall_ms"]
        while left < right and elapsed - frames[left]["wall_ms"] >= duration_ms:
            elapsed -= frames[left]["wall_ms"]
            left += 1
        if elapsed >= duration_ms:
            fps = (right-left+1)*1000/elapsed
            if fps < lowest:
                lowest, bounds = fps, (left, right+1)
    if bounds is None:
        return None
    rows = frames[bounds[0]:bounds[1]]
    return dict(window_ms=duration_ms, min_fps=round(lowest,1), first_frame=int(rows[0]["frame"]),
                last_frame=int(rows[-1]["frame"]), start_s=rows[0]["t_s"],
                seconds=round(sum(r["wall_ms"] for r in rows)/1000,4),
                deaths=int(sum(r["Death_n"] for r in rows)), inks=int(sum(r["InkBuild_n"] for r in rows)),
                max_alive=int(max(r["alive"] for r in rows)))


def main(root):
    summaries, events, slow, engine, checks = [], [], [], [], []
    windows = []
    files = sorted(root.glob("*/frames.csv")) or sorted(root.glob("frames.csv"))
    if not files:
        raise SystemExit("No frames.csv in " + str(root))
    for path in files:
        directory = path.parent
        if not (directory/"run.txt").is_file():
            print("Skipping unfinished capture:", directory.name)
            continue
        run = directory.name
        settings = dict(line.split("=",1) for line in (directory/"run.txt").read_text().splitlines() if "=" in line)
        if settings["outcome"] != "complete":
            print("Partial capture:",run,settings["outcome"])
        frames = load(path)
        measured = [r for r in frames if r["cycle"] >= 0]
        if not measured:
            print("No measured frames:",run)
            continue
        for duration in (250,1000):
            window = slowest_window(measured, duration)
            if window:
                windows.append(dict(run=run, **window))
        deaths = sum(r["Death_n"] for r in measured)
        ink = sum(r["InkBuild_n"] for r in measured)
        deforms = sum(r["InkDeform_n"] for r in measured)
        if settings["mode"] in ("full","noFragments","noXP") and (deaths == 0 or ink != deaths or deforms < ink):
            print("WARNING: incomplete death/ink path in",run)
        player_log = directory/"player.log"
        messages = player_log.read_text(encoding="utf-8", errors="replace") if player_log.exists() else ""
        checks.append(dict(run=run,mode=settings["mode"],outcome=settings["outcome"],deaths=int(deaths),
                           ink_starts=int(ink),ink_mesh_updates=int(deforms),
                           missing_animator_messages=messages.count("Non-Legacy animations cannot be sampled"),
                           engine_timing=settings.get("engine_timing"),resolution=settings.get("resolution")))
        groups = {"all":measured, "warmup":[r for r in frames if r["cycle"] < 0],
                  "first_round":[r for r in measured if r["cycle"] == 0],
                  "later_rounds":[r for r in measured if r["cycle"] > 0]}
        last_death = -100
        for row in measured:
            if row["Death_n"]:
                last_death = row["t_s"]
            if row["t_s"] - last_death < .100:
                groups.setdefault("within_100ms_of_death", []).append(row)
            if not any(row[t+"_n"] for t in ("Spawn","Shot","Hit","DeathPose","InkBuild","InkDeform","Collect","Retire")):
                groups.setdefault("quiet_frame",[]).append(row)
        builds = [r for r in measured if r["InkBuild_n"]]
        if builds:
            groups["first_splash"] = builds[:1]
            groups["later_splashes"] = builds[1:]
        for task in (name for name in TASKS if name+"_n" in measured[0]):
            selected = [r for r in measured if r[task+"_n"]]
            if not selected:
                continue
            groups[task] = selected
            costs = [r[task+"_ms"] for r in selected]
            alloc = [r["main_alloc_B"] for r in selected if r["main_alloc_B"] >= 0]
            if not any(r["main_alloc_B"] > 0 for r in frames) and settings.get("allocation_counter") != "True":
                alloc = []
            events.append(dict(run=run, task=task, frames=len(costs), calls=int(sum(r[task+"_n"] for r in selected)),
                               inclusive_p50_ms=percentile(costs,.50), inclusive_p95_ms=percentile(costs,.95),
                               inclusive_max_ms=max(costs), frame_alloc_p50_B=int(percentile(alloc,.5)) if alloc else "",
                               frame_alloc_max_B=int(max(alloc)) if alloc else ""))
        for phase, rows in groups.items():
            if rows:
                summaries.append(dict(run=run, phase=phase, **describe(rows)))
        for row in sorted(measured,key=lambda r:r["wall_ms"],reverse=True)[:20]:
            slow.append(dict(run=run,**row))
        timings = [r for r in load(directory/"engine.csv") if r["observed_at_frame"] >= measured[0]["frame"]]
        # On Windows Unity's GPU/CPU result is returned several frames late. Match
        # its start timestamp to the first Update after it, in the same QPC domain.
        clock = [r.get("windows_qpc",0) for r in frames]
        paired = {}
        hz = float(settings.get("engine_cpu_timer_hz",0))
        if hz and clock and clock[0] > 0:
            for result in timings:
                start = result["engine_start_timestamp"]
                j = bisect_left(clock,start)
                if 0 < j < len(clock) and 0 <= result["observed_at_frame"]-frames[j]["frame"] <= 16:
                    paired[int(frames[j]["frame"])] = result
        engine_groups = {"all":timings}
        if len(paired) > .9 * len(timings) and paired:
            for label in ("Death","InkBuild","DeathPose","Spawn","Shot"):
                tests = [int(r["frame"]) for r in groups.get(label, [])]
                engine_groups[label] = [paired[f] for f in tests if f in paired]
        for phase, timing_group in engine_groups.items():
            for metric in ("cpu_frame_ms","main_ms","render_thread_ms","gpu_ms","present_wait_ms"):
                vals = [r[metric] for r in timing_group if r[metric] > 0]
                if vals:
                    engine.append(dict(run=run,phase=phase,metric=metric,samples=len(vals),p50=percentile(vals,.5),
                                       p95=percentile(vals,.95),p99=percentile(vals,.99)))
    write_rows(root/"summary.csv",summaries)
    write_rows(root/"windows.csv",windows)
    write_rows(root/"events.csv",events)
    write_rows(root/"checks.csv",checks)
    write_rows(root/"slowest.csv",slow)
    write_rows(root/"engine-summary.csv",engine)
    for s in summaries:
        if s["phase"]=="all":
            print("{run:18} {frames:6} frames  {fps:6.1f} FPS  p95 {p95_ms:7.3f} ms  p99 {p99_ms:7.3f} ms  deaths {deaths}  inks {inks}".format(**s))


if __name__ == "__main__":
    args = argparse.ArgumentParser()
    args.add_argument("directory",type=Path)
    main(args.parse_args().directory.resolve())

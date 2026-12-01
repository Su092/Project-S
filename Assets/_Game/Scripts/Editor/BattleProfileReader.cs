using System;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;

public static class BattleProfileReader
{
    [MenuItem("Tools/Battle Diagnostics/Export slow CPU samples from raw capture")]
    static void Choose()
    {
        var file = EditorUtility.OpenFilePanel("CPU capture","workspace/Logs/BattleFrameTrace","raw");
        if (!string.IsNullOrEmpty(file)) Export(file);
    }

    public static void ExportFromCommandLine()
    {
        var args = Environment.GetCommandLineArgs();
        int pos = Array.IndexOf(args,"-traceRaw");
        if (pos < 0 || pos+1 == args.Length) throw new ArgumentException("Missing -traceRaw");
        Export(args[pos+1]);
    }

    static void Export(string file)
    {
        if (!ProfilerDriver.LoadProfile(file,false)) throw new IOException("Unable to load " + file);
        int first = ProfilerDriver.firstFrameIndex, last = ProfilerDriver.lastFrameIndex;
        int offset = FindOffset(first,last);
        string csv = Path.ChangeExtension(file,"csv");
        using var output = new StreamWriter(csv);
        output.WriteLine("game_frame,profiler_frame,main_frame_ms,sample_ms,sample");
        var culture = CultureInfo.InvariantCulture;
        for (int f = first; f <= last; f++)
        {
            using var data = ProfilerDriver.GetRawFrameDataView(f,0);
            if (!data.valid || data.frameTimeMs < 8) continue;
            for (int i = 0; i < data.sampleCount; i++)
            {
                double ms = data.GetSampleTimeMs(i);
                if (ms < .30) continue;
                string name = data.GetSampleName(i).Replace("\"","\"\"");
                output.WriteLine(string.Format(culture,"{0},{1},{2:F4},{3:F4},\"{4}\"",
                    f+offset, f,data.frameTimeMs,ms,name));
            }
        }
        Debug.Log("FRAME PROFILE EXPORT " + csv + " frames " + first + ".." + last);
    }

    static int FindOffset(int first,int last)
    {
        const string prefix = "BattleTrace.Frame_";
        int? offset = null;
        for (int f = first; f <= last; f++)
        {
            using var data = ProfilerDriver.GetRawFrameDataView(f,0);
            if (!data.valid) continue;
            for (int i = 0; i < data.sampleCount; i++)
            {
                string name = data.GetSampleName(i);
                if (!name.StartsWith(prefix,StringComparison.Ordinal)) continue;
                int candidate = int.Parse(name.Substring(prefix.Length),CultureInfo.InvariantCulture)-f;
                if (offset.HasValue && offset.Value != candidate) throw new InvalidDataException("Capture has missing frames");
                offset = candidate;
                break;
            }
        }
        return offset ?? throw new InvalidDataException("Missing clock anchors");
    }
}

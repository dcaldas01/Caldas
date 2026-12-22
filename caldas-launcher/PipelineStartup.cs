// Caldas launcher, GPL-3.0-or-later
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Caldas;

// Admission only. The runtime validates each shader, description and driver
// blob, and remains the sole writer and owner of the cache and its manifests.
internal static class PipelineStartup {
    // Don't treat a handful of menu draws as a useful play history.
    internal const int MinDraws=128;
    const int SampleBytes=32*1024;

    static bool HasRecord(string path,ReadOnlySpan<byte> tag) {
        using var file=File.OpenRead(path);
        Span<byte> header=stackalloc byte[12];
        file.ReadExactly(header);
        var size=BinaryPrimitives.ReadUInt32LittleEndian(header[8..]);
        return header[..8].SequenceEqual(tag)&&size>0&&size<=file.Length-header.Length;
    }

    static bool HasDraws(string path) {
        using var file=File.OpenRead(path);
        var buffer=new byte[SampleBytes];
        int n=file.ReadAtLeast(buffer,buffer.Length,throwOnEndOfStream:false);
        var unique=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int start=buffer.AsSpan(0,n).StartsWith("\uFEFF"u8)?3:0;
        foreach(var raw in Encoding.ASCII.GetString(buffer,start,n-start).Split('\n')) {
            var key=raw.TrimEnd('\r');
            if(key.Length==32 && key.All(Uri.IsHexDigit) && unique.Add(key) && unique.Count>=MinDraws)
                return true;
        }
        return false;
    }

    internal static bool HasHistory(string cache) {
        var dir=Path.Combine(cache,"pipelines");
        try {
            return HasRecord(Path.Combine(dir,"created-pipelines.bin"),"VICPSOS1"u8)
                && HasRecord(Path.Combine(dir,"created-shaders.bin"),"VICPSHD1"u8)
                && HasDraws(Path.Combine(dir,"drawn-pipelines.txt"))
                && Directory.EnumerateDirectories(Path.Combine(dir,"blobs"),"??")
                    .Where(x=>Path.GetFileName(x).Length==2&&Path.GetFileName(x).All(Uri.IsHexDigit))
                    .Any(x=>Directory.EnumerateFiles(x).Any(y=>Path.GetFileName(y).Length==30&&Path.GetFileName(y).All(Uri.IsHexDigit)));
        } catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) {
            return false;
        }
    }

    internal static void Configure(IDictionary<string,string?> env,string mode,string cache) {
        bool selective=mode=="adaptive"&&HasHistory(cache);
        env["LARP_LAZY_PIPELINES"]=selective||mode=="demand"?"1":"0";
        if(!selective)return;
        // Compute remains eager. Replay previously drawn bases and exact quad
        // variants, plus bounded cutscene and sibling predictions if RAM permits.
        env["LARP_LAZY_DRAWN_REPLAY"]="1";
        env["LARP_CUT_PSO_PRELOAD"]="1";
        env["LARP_WARM_SIBLINGS"]="1";
    }

    internal static string Describe(IDictionary<string,string?> env) =>
        env.ContainsKey("LARP_LAZY_DRAWN_REPLAY")?"history":env["LARP_LAZY_PIPELINES"]=="1"?"demand":"full";

    internal static long? QueueTime(string log) {
        try {
            using var stream=File.Open(log,FileMode.Open,FileAccess.Read,FileShare.ReadWrite);
            stream.Position=Math.Max(0,stream.Length-512);
            using var reader=new StreamReader(stream);
            var match=Regex.Match(reader.ReadToEnd(),@"(?m)^Caldas startup_queue_ms=(\d+)\r?$");
            return long.TryParse(match.Groups[1].Value,out long ms)?ms:null;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException){return null;}
    }
}

// Caldas launcher, GPL-3.0-or-later
using System;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Security.Cryptography;

namespace Caldas;
internal sealed record LibraryFile(string Name,string Source,string Sha256);
internal sealed record LibraryPack(string Label,LibraryFile[] Files,string? Folder,string? Base,string? Archive,string? ArchiveSha256) {
    internal string Location(string root,LibraryFile file)=>Path.Combine(root,Folder??"",file.Name);
    internal bool Present(string root)=>Files.Where(f=>f.Name.EndsWith(".dll")).All(f=>File.Exists(Location(root,f)));
}

internal static class Libraries {
    static readonly HttpClient Client=new(){Timeout=TimeSpan.FromMinutes(8)};
    internal static readonly Dictionary<string,LibraryPack> Packs;
    static Libraries() {
        using var input=typeof(Libraries).Assembly.GetManifestResourceStream("Caldas.Components.json")!;
        Packs=JsonSerializer.Deserialize<Dictionary<string,LibraryPack>>(input)!;
        Client.DefaultRequestHeaders.UserAgent.ParseAdd("CaldasLauncher/"+Updates.Current);
    }
    internal static IEnumerable<string> Required(Profile p) {
        yield return "D3D12";yield return "SDL3";
        string up=p.Pic("upscaler"),gen=p.Pic("frame_generator");
        bool fg=p.Pic("frame_generation") is "2x" or "3x" or "4x";
        bool rr=p.Pic("ray_reconstruction")=="on",warp=p.Pic("frame_warp")=="on";
        if(up=="dlss"||rr||warp)yield return "DLSS";
        if(fg&&gen=="dlss"||p.Pic("reflex") is "on" or "boost")yield return "Streamline";
        if(up=="fsr"||fg&&gen=="fsr")yield return "FSR";
        if(up=="xess"||fg&&gen=="xess")yield return "XeSS";
        if(rr)yield return "DLSSRR";
        if(warp)yield return "DLSSLATEWARP";
    }
    internal static bool Matches(string path,string expected) {
        if(!File.Exists(path))return false;
        using var stream=File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).Equals(expected,StringComparison.OrdinalIgnoreCase);
    }
    static void CheckFolder(string path) {
        Directory.CreateDirectory(path);
        if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException("Unexpected folder link");
    }
    internal static bool HasVisualCpp()=>new[]{"msvcp140.dll","vcruntime140.dll","vcruntime140_1.dll"}
        .All(file=>File.Exists(Path.Combine(Environment.SystemDirectory,file)));

    // This immutable Microsoft download was checked against the publisher's
    // Authenticode signature and the SHA-256 in the download URL.
    internal static async Task InstallVisualCpp(CancellationToken token) {
        if(HasVisualCpp())return;
        const string sha="7ACA0477C32519E54D888102ECF02495C8C05F83D61858A73BF75958DDC29835";
        const string url="https://download.visualstudio.microsoft.com/download/pr/c5d455ba-0384-409f-a5c4-c8faba4b0205/"+sha+"/VC_redist.x64.exe";
        var temp=Directory.CreateTempSubdirectory("CaldasVC-");
        try {
            string path=Path.Combine(temp.FullName,"VC_redist.x64.exe");
            await Fetch(url,path,sha,token);
            token.ThrowIfCancellationRequested();
            using var installer=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path){
                WorkingDirectory=temp.FullName,UseShellExecute=true,Arguments="/install /norestart"
            })??throw new IOException("Visual C++");
            await installer.WaitForExitAsync();
            if(installer.ExitCode is not (0 or 3010 or 1638)||!HasVisualCpp())
                throw new IOException("Microsoft Visual C++ x64 · "+installer.ExitCode);
        } finally {
            try{temp.Delete(true);}catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }

    static async Task Fetch(string url,string path,string sha,CancellationToken cancel) {
        using var deadline=CancellationTokenSource.CreateLinkedTokenSource(cancel);
        deadline.CancelAfter(TimeSpan.FromMinutes(8));
        var token=deadline.Token;
        if(!url.StartsWith("https://",StringComparison.Ordinal))throw new InvalidDataException("HTTPS");
        using var response=await Client.GetAsync(url,HttpCompletionOption.ResponseHeadersRead,token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        if(response.RequestMessage?.RequestUri?.Scheme!="https")throw new InvalidDataException("HTTPS");
        await using(var network=await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false))
        await using(var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None,131072,true)) {
            var bytes=new byte[131072];int n;
            while((n=await network.ReadAsync(bytes,token).ConfigureAwait(false))>0) {
                if(file.Position+n>1024L*1024*1024)throw new InvalidDataException("Size limit");
                await file.WriteAsync(bytes.AsMemory(0,n),token).ConfigureAwait(false);
            }
        }
        if(!Matches(path,sha))throw new InvalidDataException("SHA-256 · "+Path.GetFileName(path));
    }

    // Only hashes, filenames and URLs embedded at build time are used. Existing
    // external libraries are a read-only source, never an installation target.
    internal static async Task Install(string root,string source,IEnumerable<string> names,
            IProgress<string>? progress,CancellationToken cancel) {
        CheckFolder(root);
        foreach(var name in names.Distinct()) {
            cancel.ThrowIfCancellationRequested();
            var pack=Packs[name];
            progress?.Report(pack.Label);
            CheckFolder(Path.Combine(root,pack.Folder??""));
            var missing=pack.Files.Where(f=>!Matches(pack.Location(root,f),f.Sha256)).ToArray();
            if(missing.Length==0)continue;
            string temp=Path.Combine(root,"install-"+Guid.NewGuid().ToString("N"));
            CheckFolder(temp);
            try {
                var wanted=new List<LibraryFile>();
                foreach(var f in missing) {
                    var existing=pack.Location(source,f);
                    if(Path.IsPathFullyQualified(source)&&Matches(existing,f.Sha256))
                        File.Copy(existing,Path.Combine(temp,f.Name));
                    else wanted.Add(f);
                }
                if(wanted.Count>0&&pack.Archive!=null) {
                    string archive=Path.Combine(temp,"download.zip");
                    await Fetch(pack.Archive,archive,pack.ArchiveSha256!,cancel).ConfigureAwait(false);
                    using var zip=ZipFile.OpenRead(archive);
                    foreach(var f in wanted) {
                        cancel.ThrowIfCancellationRequested();
                        var member=zip.GetEntry(f.Source)??throw new InvalidDataException(f.Source);
                        member.ExtractToFile(Path.Combine(temp,f.Name));
                    }
                } else foreach(var f in wanted) {
                    await Fetch(pack.Base+"/"+f.Source,Path.Combine(temp,f.Name),f.Sha256,cancel).ConfigureAwait(false);
                }
                foreach(var f in missing)
                    if(!Matches(Path.Combine(temp,f.Name),f.Sha256))throw new InvalidDataException("SHA-256 · "+f.Name);
                cancel.ThrowIfCancellationRequested();
                foreach(var f in missing)File.Move(Path.Combine(temp,f.Name),pack.Location(root,f),true);
            } finally {
                try{Directory.Delete(temp,true);}catch(IOException){}catch(UnauthorizedAccessException){}
            }
        }
    }
}

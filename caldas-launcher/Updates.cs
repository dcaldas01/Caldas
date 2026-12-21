// Caldas launcher, GPL-3.0-or-later
using System;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Caldas;

internal sealed record Release(Version Version,long Bytes,string Hash) {
    internal string Folder=>"Caldas-"+Version;
    internal string Link=>$"https://github.com/dcaldas01/Caldas/releases/tag/v{Version}";
    internal string Download=>$"https://github.com/dcaldas01/Caldas/releases/download/v{Version}/{Folder}-win64.zip";
}

internal static class Updates {
    internal static readonly Version Current=Version.Parse(Assembly.GetExecutingAssembly().GetName().Version!.ToString(3));
    const string Feed="https://api.github.com/repos/dcaldas01/Caldas/releases?per_page=30";
    const long MaxArchive=256L*1024*1024;
    static readonly HttpClient Client=new(){Timeout=TimeSpan.FromMinutes(3),MaxResponseContentBufferSize=MaxArchive};

    static Updates() {
        Client.DefaultRequestHeaders.UserAgent.ParseAdd("CaldasLauncher/"+Current);
    }

    // GitHub's "latest" endpoint excludes preview releases. Only consider
    // published numeric tags with a matching Windows package and SHA-256.
    internal static Release? Select(string json,Version installed) {
        using var doc=JsonDocument.Parse(json);
        Release? newest=null;
        foreach(var row in doc.RootElement.EnumerateArray()) {
            if(!row.TryGetProperty("draft",out var draft)||draft.ValueKind!=JsonValueKind.False
                ||!row.TryGetProperty("tag_name",out var tag)||tag.GetString() is not string name
                ||!Regex.IsMatch(name,@"^v\d+\.\d+\.\d+\z")||!Version.TryParse(name[1..],out var v)
                ||name!="v"+v||v<=installed||(newest!=null&&v<=newest.Version)
                ||!row.TryGetProperty("assets",out var assets))continue;
            foreach(var asset in assets.EnumerateArray()) {
                if(!asset.TryGetProperty("name",out var filename)||filename.GetString()!=$"Caldas-{v}-win64.zip"
                    ||!asset.TryGetProperty("size",out var size)||!size.TryGetInt64(out long bytes)||bytes<=0||bytes>MaxArchive
                    ||!asset.TryGetProperty("digest",out var hash)||hash.GetString() is not string digest
                    ||!Regex.IsMatch(digest,@"^sha256:[0-9a-fA-F]{64}\z"))continue;
                var candidate=new Release(v,bytes,digest[7..]);
                if(asset.TryGetProperty("browser_download_url",out var url)&&url.GetString()==candidate.Download)
                    newest=candidate;
            }
        }
        return newest;
    }

    internal static async Task<Release?> Check(Version installed,CancellationToken cancel) {
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancel);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        using var response=await Client.GetAsync(Feed,HttpCompletionOption.ResponseHeadersRead,timeout.Token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        await response.Content.LoadIntoBufferAsync(4*1024*1024).WaitAsync(timeout.Token).ConfigureAwait(false);
        return Select(await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false),installed);
    }

    internal static async Task<string> Download(Release release,string root,CancellationToken cancel) {
        using var limit=CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(TimeSpan.FromMinutes(3));
        var token=limit.Token;
        Directory.CreateDirectory(root);
        var temp=Directory.CreateTempSubdirectory("Caldas-");
        try {
            var path=Path.Combine(temp.FullName,"update.zip");
            using var response=await Client.GetAsync(release.Download,HttpCompletionOption.ResponseHeadersRead,token).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            if(response.RequestMessage?.RequestUri?.Scheme!="https")throw new InvalidDataException();
            await using(var network=await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false))
            await using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None,65536,true)) {
                var chunk=new byte[65536];
                int n;
                while((n=await network.ReadAsync(chunk,token).ConfigureAwait(false))>0) {
                    if(output.Position+n>release.Bytes)throw new InvalidDataException();
                    await output.WriteAsync(chunk.AsMemory(0,n),token).ConfigureAwait(false);
                }
            }
            return await Task.Run(()=>Unpack(path,release,root,token),token).ConfigureAwait(false);
        } finally {
            try{temp.Delete(true);}catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }

    // Install alongside the running version. Never overwrite or execute a download.
    internal static string Unpack(string path,Release release,string root,CancellationToken token) {
        using var stream=File.OpenRead(path);
        if(stream.Length!=release.Bytes||!Convert.ToHexString(SHA256.HashData(stream)).Equals(release.Hash,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("SHA-256");
        stream.Position=0;
        using var zip=new ZipArchive(stream,ZipArchiveMode.Read);
        if(zip.Entries.Count>4096)throw new InvalidDataException();
        var staging=Path.Combine(root,"staging-"+Guid.NewGuid().ToString("N"));
        var dest=Path.Combine(root,release.Folder);
        long remaining=512L*1024*1024;
        bool published=false;
        Directory.CreateDirectory(staging);
        try {
            foreach(var entry in zip.Entries) {
                token.ThrowIfCancellationRequested();
                if(!entry.FullName.StartsWith(release.Folder+"/",StringComparison.Ordinal)
                    ||entry.FullName.Contains('\\')||entry.FullName.Contains(':')
                    ||(remaining-=entry.Length)<0)throw new InvalidDataException();
                var relative=entry.FullName[(release.Folder.Length+1)..];
                if(relative.Length==0)continue;
                if(relative.StartsWith('/')||Array.Exists(relative.TrimEnd('/').Split('/'),s=>s is "" or "." or ".."||s.EndsWith('.')||s.EndsWith(' ')))
                    throw new InvalidDataException();
                if(entry.Name.Length==0)continue;
                var full=Path.GetFullPath(Path.Combine(staging,relative));
                if(!full.StartsWith(staging+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException();
                Directory.CreateDirectory(Path.GetDirectoryName(full)!);
                entry.ExtractToFile(full,false);
            }
            if(!File.Exists(Path.Combine(staging,"Caldas.exe"))||!File.Exists(Path.Combine(staging,"runtime","vodka.exe"))
                ||!Directory.Exists(Path.Combine(staging,"runtime","shader-replace")))throw new InvalidDataException();
            token.ThrowIfCancellationRequested();
            Directory.Move(staging,dest);
            published=true;
            return dest;
        } finally {
            if(!published) {
                try{Directory.Delete(staging,true);}catch(IOException){}catch(UnauthorizedAccessException){}
            }
        }
    }
}

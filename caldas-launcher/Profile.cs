// Caldas launcher, GPL-3.0-or-later
using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Security.Cryptography;

namespace Caldas;
internal sealed class Profile {
    public readonly string Root, Data, Mods, Snapshots, Logs, Cache, Original, Engine, Shaders;
    public string Title => Path.Combine(Data,"7952987A");
    public string Ini => Path.Combine(Title,"settings.ini");
    public string Prefs => Path.Combine(Root,"launcher.json");
    public string Game => Get("game");
    public string ManagedLib=>Path.Combine(Root,"libraries");
    public string Lib=>Get("lib",ManagedLib);
    public bool GameFound=>Path.IsPathFullyQualified(Game)&&File.Exists(Path.Combine(Game,"game_scarlett_master.exe"));
    public bool NeedsSetup=>!GameFound||(!testing&&!Libraries.HasVisualCpp())||Libraries.Required(this).Any(k=>!Libraries.Packs[k].Present(Lib));
    public void SelectGame(string folder) {
        if(!Path.IsPathFullyQualified(folder)||!File.Exists(Path.Combine(folder,"game_scarlett_master.exe")))
            throw new IOException(T("Choose the folder containing game_scarlett_master.exe.","Seleciona a pasta que contém game_scarlett_master.exe."));
        Set("game",Path.GetFullPath(folder));
    }
    public bool PT => Get("lang")=="pt";
    public string T(string en,string pt) => PT?pt:en;
    public string Get(string key,string fallback="") => values.GetValueOrDefault(key,fallback);
    public bool On(string key) => Get(key)=="1";
    Dictionary<string,string> values = new();
    public void Set(string key,string value) {
        var next = new Dictionary<string,string>(values) {[key]=value};
        Write(Prefs, JsonSerializer.Serialize(next,new JsonSerializerOptions{WriteIndented=true}));
        values=next;
    }
    static void Write(string file,string text) {
        var tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        File.WriteAllText(tmp,text,new UTF8Encoding(false));
        File.Move(tmp,file,true);
    }
    static void Plain(string p) {
        if ((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("Link / ligação: "+p);
    }
    public static void CopyTree(string from,string dest) {
        Plain(from);
        Directory.CreateDirectory(dest);
        Plain(dest);
        foreach (var f in Directory.EnumerateFiles(from)) {
            Plain(f);
            File.Copy(f,Path.Combine(dest,Path.GetFileName(f)));
        }
        foreach(var d in Directory.EnumerateDirectories(from)) CopyTree(d,Path.Combine(dest,Path.GetFileName(d)));
    }
    public static DateTime? LastSave(string title) {
        try {
            string path=Path.Combine(title,"saves");
            if(!Directory.Exists(path))return null;
            Plain(title);Plain(path);
            var options=new EnumerationOptions{RecurseSubdirectories=true,AttributesToSkip=FileAttributes.ReparsePoint,MaxRecursionDepth=8};
            return Directory.EnumerateFiles(path,"manifest",options)
                .Where(x=>Path.GetRelativePath(path,x).Split(Path.DirectorySeparatorChar)
                    .Any(segment=>segment.StartsWith("SARC",StringComparison.OrdinalIgnoreCase)))
                .Select(x=>(DateTime?)File.GetLastWriteTime(x)).Max();
        } catch(Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) {return null;}
    }
    public static string? FindProfile(params string[] locations) {
        foreach(var raw in locations) {
            if(string.IsNullOrWhiteSpace(raw))continue;
            var folder=Environment.ExpandEnvironmentVariables(raw);
            if(!Path.IsPathFullyQualified(folder))continue;
            foreach(var path in new[]{Path.Combine(folder,"7952987A"),folder,Path.Combine(folder,"data","7952987A")})
                if(LastSave(path)!=null)return path;
            if(Path.GetFileName(Path.TrimEndingDirectorySeparator(folder)).Equals("saves",StringComparison.OrdinalIgnoreCase)
                &&Directory.GetParent(folder) is { } parent && LastSave(parent.FullName)!=null)return parent.FullName;
        }
        return null;
    }
    public static bool Playing() {
        var running=Process.GetProcessesByName("vodka");
        foreach(var process in running)process.Dispose();
        return running.Length!=0;
    }
    public void ImportProgress(string source) {
        if(LastSave(source)==null)throw new IOException(T("No GTA VI save found in this folder.","Não foi encontrado um save do GTA VI nesta pasta."));
        if(Path.GetFullPath(source).TrimEnd('\\').Equals(Path.GetFullPath(Title).TrimEnd('\\'),StringComparison.OrdinalIgnoreCase))
            throw new IOException(T("This is already your active profile.","Este já é o teu perfil ativo."));
        Restore(source,true);
    }
    readonly bool testing;
    public readonly bool SharedCache;

    // Resolve the launcher's absolute cache path once per session, including for
    // existing 0.9 profiles. Never merge cache indexes from two different builds.
    internal static string? VodkaCache(string configured,string standard) {
        try {
            var path=string.IsNullOrWhiteSpace(configured)?standard:Environment.ExpandEnvironmentVariables(configured);
            if(!Path.IsPathFullyQualified(path)||path.StartsWith(@"\\")||path.StartsWith("//"))return null;
            path=Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
            if(Path.GetDirectoryName(path)==null||File.Exists(path))return null;
            if(Directory.Exists(path))return path;
            if(configured.Length>0 && Directory.Exists(Path.GetDirectoryName(path)))return path;
        }catch(Exception e) when(e is IOException or ArgumentException or NotSupportedException or UnauthorizedAccessException){}
        return null;
    }
    public Profile(string? test=null,bool empty=false) {
        testing=test!=null;
        var local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var original=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"app.skuza.vodka");
        string config=Path.Combine(original,"launcher-config.json");
        Root=test??Path.Combine(local,"CaldasLauncher","0.9");
        Data=Path.Combine(Root,"data");
        Mods=Path.Combine(Root,"mods");
        Logs=Path.Combine(Root,"logs");
        Snapshots=Path.Combine(Root,"backups");
        Engine=Path.Combine(AppContext.BaseDirectory,"runtime","vodka.exe");
        Shaders=Path.Combine(AppContext.BaseDirectory,"runtime","shader-replace");
        foreach(var d in new[]{Root,Data,Mods,Logs,Snapshots}){Directory.CreateDirectory(d);Plain(d);}
        JsonElement configRoot=default;
        if(testing)config=Path.Combine(Root,"fixture-config.json");
        if(File.Exists(config))try {configRoot=JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(config));}catch(Exception e) when(e is JsonException or IOException or UnauthorizedAccessException){}
        string Read(string section,string name,string def) {
            if(configRoot.ValueKind==JsonValueKind.Object && configRoot.TryGetProperty(section,out var sect)
                && sect.ValueKind==JsonValueKind.Object && sect.TryGetProperty(name,out var val)
                && !string.IsNullOrWhiteSpace(val.ToString())) return val.ToString();
            return def;
        }
        var shared=VodkaCache(Read("paths","cacheDir",""),Path.Combine(testing?Root:original,"cache"));
        Cache=shared??Path.Combine(Root,"cache-0.9");
        SharedCache=shared!=null;
        var normal=Path.Combine(original,"data");
        var configured=Read("paths","dataDir",normal);
        var installed=Path.GetDirectoryName(Read("paths","larpExe",Path.Combine(local,"VODKA","vodka.exe")))??"";
        Original=testing ? Path.Combine(Root,"fixture-profile") : FindProfile(configured,normal,Path.Combine(installed,"data"),Path.Combine(local,"VODKA","data"))
            ??Path.Combine(Path.IsPathFullyQualified(configured)?configured:normal,"7952987A");
        if(File.Exists(Prefs)) values=JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(Prefs))??new();
        else {
            values["game"]=Read("paths","gameDir","");
            values["lib"]=testing||!File.Exists(Path.Combine(installed,"SDL3.dll"))?ManagedLib:installed;
            if(testing&&!empty) {
                values["game"]=Path.Combine(Root,"fixture-game");
                values["lib"]=Path.Combine(Root,"fixture-lib");
                foreach(var f in new[]{Path.Combine(Game,"game_scarlett_master.exe"),Path.Combine(Lib,"D3D12","D3D12Core.dll"),Path.Combine(Lib,"SDL3.dll")}) {
                    Directory.CreateDirectory(Path.GetDirectoryName(f)!);
                    File.WriteAllText(f,"test fixture");
                }
            }
            foreach(var pair in new[]{("console","series-s"),("resolution","default"),("dlssPreset","default"),("prepareMode","full"),("subrenderWorkers","0"),("gameLanguage","auto"),("dsTriggerStrength","strong")})
                values[pair.Item1]=Read("launch",pair.Item1,pair.Item2);
            foreach(var key in new[]{"skipIntro","autoMinimize","perfOverlay","vsync","asyncCompute","lazyPipelines","allowTearing","ultrawide","hidePipelineBanner","weatherFix","rainFix"})
                values[key]=Read("launch",key,key is "autoMinimize" or "skipIntro" or "asyncCompute" or "allowTearing"?"true":"false").ToLowerInvariant()=="true"?"1":"0";
            values["showPipelines"]=On("hidePipelineBanner")?"0":"1";
            values["autoBackup"]="1";
            values["lang"]="en";
            values["hudMode"]="mini";
            Set("mods","0");
        }
        // Only the stock rendering options are exported from this profile.
        values.TryAdd("hudMode", On("perfOverlay")?"mini":"off");
        values.TryAdd("showPipelines","1");
        values.TryAdd("checkUpdates","1");
        if(Get("pipelineStartup") is not ("adaptive" or "eager" or "demand"))
            values["pipelineStartup"]=On("lazyPipelines")?"demand":"adaptive";
        values.TryAdd("hudScale","default");
        if(Get("prepareMode") is not ("fast" or "balanced" or "full"))values["prepareMode"]="full";
        if(!Directory.Exists(Title)) {
            string temp=Path.Combine(Data,"initial-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            if(Directory.Exists(Original)) {
                if(test==null&&Playing())throw new IOException(T("Close the game before importing your first profile.","Fecha o jogo antes de importar o primeiro perfil."));
                Plain(Original);
                foreach(var key in new[]{"saves","storage"}) {
                    string p=Path.Combine(Original,key);
                    if(Directory.Exists(p)) CopyTree(p,Path.Combine(temp,key));
                }
                var cfg=Path.Combine(Original,"settings.ini");
                if(File.Exists(cfg)){Plain(cfg);File.Copy(cfg,Path.Combine(temp,"settings.ini"));}
            }
            Directory.Move(temp,Title);
        }
        Plain(Title);
        if(!File.Exists(Ini)) Write(Ini,"[picture]\n");
        Plain(Ini);
    }
    public string Pic(string key) {
        var match=Regex.Match(File.ReadAllText(Ini),@"(?im)^[ \t]*"+Regex.Escape(key)+@"[ \t]*=[ \t]*([^;\r\n#]*)");
        return match.Success?match.Groups[1].Value.Trim().ToLowerInvariant():"default";
    }
    public void Picture(string key,string value) {
        var lines=File.ReadAllLines(Ini).ToList();
        var pattern=new Regex(@"^\s*"+Regex.Escape(key)+@"\s*=",RegexOptions.IgnoreCase);
        int i=lines.FindIndex(x=>pattern.IsMatch(x));
        if(value=="default")lines.RemoveAll(x=>pattern.IsMatch(x));
        else if(i>=0) lines[i]=key+" = "+value;
        else {
            i=lines.FindIndex(x=>x.Trim().Equals("[picture]",StringComparison.OrdinalIgnoreCase));
            if(i<0){lines.Add("[picture]");i=lines.Count-1;}
            lines.Insert(i+1,key+" = "+value);
        }
        Write(Ini,string.Join("\n",lines)+"\n");
    }
    public string[] Backups()=>Directory.GetDirectories(Snapshots,"20*").OrderByDescending(x=>x).ToArray();
    public string Backup(string kind) {
        string stamp=DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff")+"_"+kind;
        var dest=Path.Combine(Snapshots,stamp);
        var temp=Path.Combine(Snapshots,"new-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        foreach(var name in new[]{"saves","storage"}) {
            var from=Path.Combine(Title,name);
            if(Directory.Exists(from)) CopyTree(from,Path.Combine(temp,name));
        }
        File.Copy(Ini,Path.Combine(temp,"settings.ini"));
        Directory.Move(temp,dest);
        return dest;
    }
    public void Restore(string src,bool progressOnly=false) {
        if(!testing&&Playing())throw new IOException(T("Close the game before restoring saves.","Fecha o jogo antes de repor saves."));
        if(!Directory.Exists(Path.Combine(src,"saves")) && !Directory.Exists(Path.Combine(src,"storage")))
            throw new IOException(T("This snapshot has no save data.","Esta cópia não contém progresso."));
        Plain(src);Plain(Title);
        var staged=Path.Combine(Data,"staged-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(staged);
        foreach(var name in new[]{"saves","storage"}) {
            var from=Path.Combine(progressOnly&&name=="storage"?Title:src,name);
            if(Directory.Exists(from)) CopyTree(from,Path.Combine(staged,name));
        }
        File.Copy(Ini,Path.Combine(staged,"settings.ini"));
        var old=Path.Combine(Snapshots,DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff")+"_previous");
        Directory.Move(Title,old);
        try{Directory.Move(staged,Title);}catch{Directory.Move(old,Title);throw;}
    }
    public static bool Plugin(string f)=>Path.GetExtension(f).ToLowerInvariant() is ".asi" or ".dll";
    public static bool Disabled(string f)=>f.EndsWith(".off",StringComparison.OrdinalIgnoreCase);
    public string[] Plugins()=>Directory.GetFiles(Mods).Where(f=>Plugin(Disabled(f)?f[..^4]:f)).OrderBy(x=>x).ToArray();
    public void Install(string source) {
        Plain(source);
        var dst=Path.Combine(Mods,Path.GetFileName(source));
        if(!Plugin(source)||File.Exists(dst)||File.Exists(dst+".off"))throw new IOException(T("Choose a new DLL or ASI file.","Seleciona um ficheiro DLL ou ASI novo."));
        File.Copy(source,dst+".off");
    }
    public void ToggleMod(string file) {
        Plain(file);File.Move(file,Disabled(file)?file[..^4]:file+".off");
    }
    public string[] Problems() {
        var items=new List<string>();
        void Need(string path,string label){if(!File.Exists(path))items.Add(label);}
        Need(Engine,"runtime\\vodka.exe");
        if(!Directory.Exists(Shaders)||!Directory.EnumerateFiles(Shaders,"*.dxil").Any())items.Add("shader-replace");
        if(!testing&&!Libraries.HasVisualCpp())items.Add("Microsoft Visual C++ x64");
        if(!GameFound)items.Add(T("Game folder","Pasta do jogo"));
        foreach(var key in Libraries.Required(this))
            if(!Libraries.Packs[key].Present(Lib))items.Add(Libraries.Packs[key].Label);
        var up=Pic("upscaler");var fg=Pic("frame_generation");var gen=Pic("frame_generator");
        if(fg is "2x" or "3x" or "4x") {
            if(up=="off")items.Add(T("Turn off frame generation or choose an upscaler.","Desliga a geração de fotogramas ou escolhe um método de ampliação."));
            if(gen=="fsr" && fg!="2x")items.Add(T("Use 2× with this frame generator.","Usa 2× com este gerador de fotogramas."));
        }
        return items.ToArray();
    }
    static byte[] Hash(string path) {using var stream=File.OpenRead(path);return SHA256.HashData(stream);}
    static void Stage(string from,string to) {
        if(File.Exists(to)&&Hash(from).SequenceEqual(Hash(to)))return;
        var part=to+"."+Guid.NewGuid().ToString("N");
        File.Copy(from,part);
        if(!Hash(from).SequenceEqual(Hash(part)))throw new IOException(Path.GetFileName(from));
        File.Move(part,to,true);
    }
    // Match the exact Windows release set, including the NVIDIA fallback.
    internal static bool CompatibleShaders(string root) {
        const string expected="03e8773e743584e3a0e762ad6f9ba4a841188eb80fc4dfc84c0a62004b7a8744";
        Plain(root);
        var names=new List<string>();
        foreach(var folder in new[]{root,Path.Combine(root,"nvidia-od")}) {
            if(!Directory.Exists(folder))return false;
            Plain(folder);
            foreach(var path in Directory.EnumerateFiles(folder)) {
                if(names.Count>=183)return false;
                names.Add(Path.GetRelativePath(root,path).Replace('\\','/'));
            }
        }
        if(names.Count!=183)return false;
        names.Sort(StringComparer.Ordinal);
        using var pack=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach(var name in names) {
            var path=Path.Combine(root,name);
            Plain(path);
            if(new FileInfo(path).Length is <1 or >16*1024*1024)return false;
            pack.AppendData(Encoding.UTF8.GetBytes(name+"\0"));
            pack.AppendData(Hash(path));
        }
        return Convert.ToHexString(pack.GetHashAndReset()).Equals(expected,StringComparison.OrdinalIgnoreCase);
    }
    bool MatchingEngine() {
        var id=Encoding.ASCII.GetBytes($"VODKA-BUILD-ID:caldas-{Updates.Current};");
        using var exe=File.OpenRead(Engine);
        var bytes=new byte[65536];
        int keep=0,read;
        while((read=exe.Read(bytes,keep,bytes.Length-keep))!=0) {
            var data=bytes.AsSpan(0,keep+read);
            if(data.IndexOf(id)>=0)return true;
            keep=Math.Min(id.Length-1,data.Length);
            data[^keep..].CopyTo(bytes);
        }
        return false;
    }
    public ProcessStartInfo Command(bool verify,bool prepare=false) {
        var missing=Problems();
        if(missing.Length>0)throw new IOException(string.Join("\n",missing));
        if(!CompatibleShaders(Shaders)||!MatchingEngine())
            throw new IOException(T("The engine and shaders must match this launcher. Extract the full ZIP into a new folder.",
                "O motor e os shaders têm de corresponder a este launcher. Extrai o ZIP completo para uma pasta nova."));
        Directory.CreateDirectory(Cache);
        if(!SharedCache)Plain(Cache);
        var bins=Path.Combine(Root,"bin");
        Directory.CreateDirectory(bins);Plain(bins);
        var bin=Path.Combine(bins,Updates.Current.ToString());
        Directory.CreateDirectory(Path.Combine(bin,"D3D12"));Plain(bin);Plain(Path.Combine(bin,"D3D12"));
        var exe=Path.Combine(bin,"vodka.exe");
        Stage(Engine,exe);
        foreach(var f in new[]{@"D3D12\D3D12Core.dll","SDL3.dll"})Stage(Path.Combine(Lib,f),Path.Combine(bin,f));
        if(Directory.Exists(Path.Combine(bin,"mods")) && Directory.EnumerateFiles(Path.Combine(bin,"mods")).Any(Plugin))
            throw new IOException(T("Move unmanaged plugins out of ","Remove os plugins não geridos da pasta ")+Path.Combine(bin,"mods"));
        var p=new ProcessStartInfo(exe){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=bin,
            RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
        var env=p.Environment;
        foreach(var k in env.Keys.Where(k=>k.StartsWith("LARP_",StringComparison.OrdinalIgnoreCase)||k.StartsWith("CALDAS_",StringComparison.OrdinalIgnoreCase)).ToArray())env.Remove(k);
        void E(string k,string v)=>env["LARP_"+k]=v;
        E("GAME_DIR",Game);E("DATA_DIR",Data);E("CACHE_DIR",Cache);E("SHADER_REPLACE",Shaders);E("LOG","info");env["NO_COLOR"]="1";
        foreach(var dir in new[]{"dlss","fsr","xess","streamline"})E(dir.ToUpperInvariant()+(dir=="streamline"?"_DIR":"_PATH"),Path.Combine(Lib,dir));
        var resolution=Get("resolution","default");
        if(resolution is not ("default" or "auto" or ""))E("RESOLUTION",resolution);
        E("RT","hardware");
        E("ULTRAWIDE",On("ultrawide")?"1":"0");
        if(Get("subrenderWorkers") is "5" or "6" or "7" or "8")
            E("SUBRENDER_WORKERS",Get("subrenderWorkers"));
        if(Get("gameLanguage") is not ("" or "auto"))E("GAME_LANGUAGE",Get("gameLanguage"));
        if(Get("dsTriggerStrength") is "strong" or "medium" or "weak" or "off")
            E("DS_TRIGGER_STRENGTH",Get("dsTriggerStrength"));
        if(On("weatherFix"))E("WEATHER_FIX","1");
        if(!prepare&&!verify&&On("rainFix"))E("RAIN_FIX","1");
        env["CALDAS_LANGUAGE"]=PT?"pt":"en";
        E("OVERLAY_THEME","caldas");
        E("PERF_OVERLAY",Get("hudMode") switch{"mini"=>"mini","full"=>"1",_=>"0"});
        if(Get("hudScale")!="default")E("PANEL_SCALE",Get("hudScale"));
        if(!On("showPipelines"))E("HIDE_PIPELINE_BANNER","1");
        if(prepare||verify)E("LAZY_PIPELINES",Get("lazyPipelines"));
        else PipelineStartup.Configure(env,Get("pipelineStartup"),Cache);
        if(!On("asyncCompute"))E("ASYNC_COMPUTE","0");
        if(!On("allowTearing"))E("NO_TEARING","1");
        if(On("vsync"))E("VSYNC","1");
        if(Get("dlssPreset")!="default")E("DLSS_PRESET",Get("dlssPreset"));
        if(prepare) {
            E("NO_MODS","1");
            foreach(var x in new[]{"prepare-shaders",Game,"--prepare-mode",Get("prepareMode")})p.ArgumentList.Add(x);
            return p;
        }
        if(verify||!On("mods"))E("NO_MODS","1");else E("MODS_DIR",Mods);
        if(!verify && Pic("frame_generator")=="xess" && Pic("frame_generation")=="2x")E("XESS_FG","2");
        var bindings=Path.Combine(Root,"bindings.ini");
        if(!File.Exists(bindings)&&File.Exists(Path.Combine(Game,"bindings.ini")))File.Copy(Path.Combine(Game,"bindings.ini"),bindings);
        if(File.Exists(bindings))E("MNK_BINDINGS",bindings);
        foreach(var x in new[]{"run",Path.Combine(Game,"game_scarlett_master.exe"),"--console",Get("console")})p.ArgumentList.Add(x);
        if(!verify) {
            p.ArgumentList.Add("--execute");
            if(On("skipIntro")){p.ArgumentList.Add("--");p.ArgumentList.Add("-skipToIIS");}
        }
        return p;
    }
    public async Task<string> Run(bool verify,bool prepare=false,IProgress<string>? progress=null) {
        if(testing)throw new InvalidOperationException("Self-test cannot start the runtime.");
        var info=Command(verify,prepare);
        if(!verify && !prepare && On("autoBackup"))Backup("auto");
        var log=Path.Combine(Logs,DateTime.Now.ToString("yyyyMMdd-HHmmssfff")+(prepare?"-shaders":verify?"-check":"-play")+".log");
        using var output=new StreamWriter(log,false,Encoding.UTF8,16384);
        output.WriteLine($"Caldas {Updates.Current} / Runtime {Updates.Current} / VODKA 0.9.0");
        output.WriteLine(SharedCache?"Cache shared with VODKA":"Local Caldas cache");
        if(!verify&&!prepare)output.WriteLine("Caldas pipeline_startup="+PipelineStartup.Describe(info.Environment));
        long? startupMs=null;
        var flush=Stopwatch.StartNew();
        using var process=new Process{StartInfo=info};
        bool verified=false,missing=false,partial=false;
        string counts="";
        long lastUpdate=-1000;
        var timer=Stopwatch.StartNew();
        void Record(object sender,DataReceivedEventArgs e) {
            if(e.Data==null)return;
            lock(output) {
                output.WriteLine(e.Data);
                if(!verify&&!prepare&&startupMs==null&&e.Data.Contains("pipelines: startup queue drained"))
                    startupMs=timer.ElapsedMilliseconds;
                if(flush.ElapsedMilliseconds>=1000||e.Data.Contains("ERROR")){output.Flush();flush.Restart();}
                if(prepare) {
                    if(e.Data.StartsWith("PROGRESS ") && (timer.ElapsedMilliseconds-lastUpdate>=300
                        ||Regex.IsMatch(e.Data,@"^PROGRESS (\d+)/\1$"))) {
                        lastUpdate=timer.ElapsedMilliseconds;
                        progress?.Report(e.Data.Substring(9));
                    }
                    var result=Regex.Match(e.Data,@"^prepared\s+(\d+)/([1-9]\d*) shaders");
                    if(result.Success) {
                        counts=result.Groups[1].Value+"/"+result.Groups[2].Value;
                        partial|=result.Groups[1].Value!=result.Groups[2].Value;
                    }
                    partial|=e.Data.Contains("pipeline checks failed");
                } else if(verify) {
                    if(e.Data.Contains("not executing"))verified=true;
                    if(Regex.IsMatch(e.Data,@"\b[1-9]\d* missing"))missing=true;
                }
            }
        }
        process.OutputDataReceived+=Record;process.ErrorDataReceived+=Record;
        timer.Restart();process.Start();process.BeginOutputReadLine();process.BeginErrorReadLine();
        await process.WaitForExitAsync().ConfigureAwait(false);
        if(startupMs.HasValue)output.WriteLine("Caldas startup_queue_ms="+startupMs.Value);
        if(process.ExitCode!=0||(prepare?counts.Length==0:verify&&(!verified||missing)))
            throw new IOException(T("Check the session log","Consulta o registo da sessão")+" ("+process.ExitCode +")\n"+log);
        return partial?counts+T(" · Incomplete, check logs"," · Incompleto, consulta os registos"):counts;
    }
}

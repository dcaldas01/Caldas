using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Threading;
using System.Linq;
using System.Windows.Controls.Primitives;
using System.Windows.Automation;
using System.Collections.Generic;

namespace Caldas;
internal sealed partial class Launcher {
    [STAThread] public static int Main(string[] args) {
        bool online=args.Length==1&&args[0]=="--selftest-online";
        bool setup=args.Length==1&&args[0]=="--selftest-setup";
        bool verify=online||setup||(args.Length==1&&args[0]=="--selftest");
        string testPath=Path.Combine(AppContext.BaseDirectory,"check-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff"));
        using var mutex=new Mutex(true,verify?Guid.NewGuid().ToString():"Local\\CaldasLauncher1",out var first);
        if(!first) {
            MessageBox.Show("Close the other Caldas window first.\nFecha primeiro a outra janela do Caldas.","Caldas",MessageBoxButton.OK,MessageBoxImage.Information);
            return 1;
        }
        try {
            var app=new Application();
            var model=new Profile(verify?testPath:null);
            var view=new Launcher(model,verify);
            if(verify) {
                view.Check(testPath);
                CheckCleanInstall(testPath,setup);
                if(online) {
                    var found=Updates.Check(new Version(0,8,1),CancellationToken.None).GetAwaiter().GetResult()
                        ??throw new InvalidOperationException("No public Windows preview");
                    var installed=Updates.Download(found,Path.Combine(testPath,"verified"),CancellationToken.None).GetAwaiter().GetResult();
                    File.WriteAllText(Path.Combine(testPath,"online.txt"),"Verified GitHub package "+found.Version+" "+Path.GetFileName(installed));
                }
                File.WriteAllText(Path.Combine(testPath,"passed.txt"),"PASS");
                return 0;
            }
            return app.Run(view);
        } catch(Exception e) {
            if(verify){Directory.CreateDirectory(testPath);File.WriteAllText(Path.Combine(testPath,"failed.txt"),e.ToString());}
            else MessageBox.Show(e.Message,"Caldas",MessageBoxButton.OK,MessageBoxImage.Error);
            return 2;
        }
    }
    static IEnumerable<T> Walk<T>(DependencyObject root) where T:DependencyObject {
        if(root is T value)yield return value;
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
            foreach(var item in Walk<T>(VisualTreeHelper.GetChild(root,i)))yield return item;
    }
    void Capture(string dir,string name,int w=1150,int h=785) {
        var size=new Size(w,h);
        shell.Measure(size);shell.Arrange(new Rect(size));shell.UpdateLayout();
        var bitmap=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        var visual=new DrawingVisual();
        using(var dc=visual.RenderOpen())dc.DrawRectangle(Paint(BackgroundInk),null,new Rect(size));
        bitmap.Render(visual);bitmap.Render(shell);
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var dest=File.Create(Path.Combine(dir,name+".png"));encoder.Save(dest);
    }
    static void CheckCleanInstall(string dir,bool download) {
        static void Assert(bool ok,string key){if(!ok)throw new InvalidOperationException(key);}
        var empty=Path.Combine(dir,"clean");
        var profile=new Profile(empty,true);
        var setup=new Launcher(profile,true);
        Assert(setup.current==SetupPage&&profile.Lib==profile.ManagedLib&&!profile.SharedCache&&profile.NeedsSetup,"fresh setup");
        Assert(Libraries.Required(profile).SequenceEqual(new[]{"D3D12","SDL3"}),"minimum install");
        Assert(new GraphicsCard("RTX",0x10de,0).Recommended=="DLSS"&&new GraphicsCard("",0x1002,0).Recommended=="FSR"
            &&new GraphicsCard("",0x8086,0).Recommended=="XeSS"&&new GraphicsCard("",0,0).Recommended==null,"recommendations");
        setup.Capture(dir,"setup-en");
        profile.Set("lang","pt");setup.Go(SetupPage);
        setup.Capture(dir,"setup-pt",910,645);
        try{profile.SelectGame(empty);throw new InvalidOperationException("bad folder");}catch(IOException){}
        string game=Path.Combine(empty,"Game");
        Directory.CreateDirectory(game);File.WriteAllText(Path.Combine(game,"game_scarlett_master.exe"),"fixture");
        profile.SelectGame(game);
        setup.Go(SetupPage);setup.Capture(dir,"setup-folder-pt");
        Assert(profile.GameFound&&profile.NeedsSetup,"libraries missing");
        var choices=setup.SelectedLibraries();
        Assert(choices.Contains("SDL3")&&choices.Contains("D3D12")&&!choices.Contains("MFG"),"safe choices");
        Assert(!Libraries.Matches(Path.Combine(game,"game_scarlett_master.exe"),new string('0',64)),"wrong hash");
        File.WriteAllText(Path.Combine(dir,"device.txt"),setup.DeviceName+" / "+string.Join(", ",choices));
        if(!download)return;
        void Install(string[] keys)=>Libraries.Install(profile.ManagedLib,profile.ManagedLib,keys,null,CancellationToken.None)
            .GetAwaiter().GetResult();
        Install(new[]{"D3D12","SDL3"});
        Assert(!profile.NeedsSetup&&profile.Problems().Length==0,"base libraries");
        var plan=profile.Command(true);
        Assert(!plan.ArgumentList.Contains("--execute")&&plan.Environment["LARP_CACHE_DIR"]==profile.Cache
            &&plan.Environment["LARP_DLSS_PATH"]==Path.Combine(profile.ManagedLib,"dlss"),"local verification");
        var sdl=Path.Combine(profile.ManagedLib,"SDL3.dll");
        var original=File.GetLastWriteTimeUtc(sdl);
        Install(Libraries.Packs.Keys.ToArray());
        Assert(File.GetLastWriteTimeUtc(sdl)==original,"reuse installed library");
        foreach(var entry in Libraries.Packs.Values)
            foreach(var file in entry.Files)
                Assert(Libraries.Matches(entry.Location(profile.ManagedLib,file),file.Sha256),file.Name);
        var reopened=new Profile(empty,true);
        Assert(!reopened.NeedsSetup&&reopened.Game==game&&reopened.Lib==profile.ManagedLib,"fresh setup persisted");
        File.WriteAllText(Path.Combine(dir,"setup.txt"),"Verified "+Libraries.Packs.Count+" packages");
    }
    void Check(string dir) {
        static void Assert(bool ok,string key){if(!ok)throw new InvalidOperationException(key);}
        Assert(!p.PT,"English default");
        Assert(Resolutions.Split('|').Length==25,"24 display modes plus default");
        var shadowCopy=Path.Combine(dir,"shader-check");
        Profile.CopyTree(p.Shaders,shadowCopy);
        Assert(Profile.CompatibleShaders(shadowCopy),"release fingerprint");
        var variant=Directory.GetFiles(Path.Combine(shadowCopy,"nvidia-od"),"*.dxil").Single();
        File.AppendAllText(variant,"test");
        Assert(!Profile.CompatibleShaders(shadowCopy),"reject mismatched NVIDIA replacement");
        Assert(p.On("checkUpdates")&&!p.SharedCache,"offline fallback with startup checks enabled");
        Go(4);Capture(dir,"updates");
        var toggleUpdate=Walk<CheckBox>(page).Single(x=>AutomationProperties.GetName(x)=="Check for updates at startup");
        toggleUpdate.IsChecked=false;
        toggleUpdate.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Assert(!new Profile(dir).On("checkUpdates"),"remember update checks off");
        p.Set("checkUpdates","1");
        Go(5);Capture(dir,"en-logs");
        for(int n=0;n<5;n++){Go(n);Capture(dir,"en-"+n);}
        Walk<ComboBox>(page).First().SelectedIndex=1;
        Assert(p.PT&&new Profile(dir).PT,"Portuguese persistence");
        Go(5);Capture(dir,"pt-logs");
        for(int n=0;n<5;n++){Go(n);Capture(dir,"pt-"+n);}
        Go(0);working=true;Footer("A preparar shaders",true);
        shaderProgress!("64/129");
        Capture(dir,"pt-progress",910,645);
        Assert(Walk<TextBlock>(status).Any(x=>x.Text.EndsWith("49%")),"shader counter");
        shaderProgress("0/0");
        Assert(Walk<TextBlock>(status).Any(x=>x.Text.EndsWith("49%")),"ignore invalid count");
        shaderProgress("129/129");
        Assert(Walk<TextBlock>(status).Any(x=>x.Text.EndsWith("100%")),"shader completion");
        working=false;
        Go(1);Capture(dir,"pt-gfx",910,645);
        ((ScrollViewer)page.Content).ScrollToVerticalOffset(595);Capture(dir,"pt-warp",910,645);
        ((ScrollViewer)page.Content).ScrollToBottom();Capture(dir,"pt-performance",910,645);
        if(Environment.GetEnvironmentVariable("CALDAS_PREVIEW_GAME") is {Length:>0} folder) {
            Go(0);page.Content=Home(folder);
            Capture(dir,"pt-game");
            Assert(Walk<Border>(page).Any(x=>x.Background is ImageBrush),"read local cover");
            Capture(dir,"pt-game-small",910,645);
        }
        // The test game directory is private to this self-test.
        Assert(Path.GetFullPath(p.Game)==Path.GetFullPath(Path.Combine(dir,"fixture-game")),"isolated artwork");
        foreach(var file in new[]{"xbs_splash.png","xbs_logo_150.png"}) {
            var fixture=new PngBitmapEncoder();
            fixture.Frames.Add(logo);
            using var stream=File.Create(Path.Combine(p.Game,file));
            fixture.Save(stream);
        }
        Go(0);Capture(dir,"pt-local-art");
        Assert(Walk<Border>(page).Any(x=>x.Background is ImageBrush),"prefer game cover");
        Go(4);Capture(dir,"pt-settings");
        var night=Walk<CheckBox>(page).Single(x=>AutomationProperties.GetName(x)=="Capa noturna do Caldas");
        night.IsChecked=true;
        night.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Assert(new Profile(dir).On("nightCover"),"remember night cover");
        Go(0);Capture(dir,"pt-cover",910,645);
        Assert(Walk<Border>(page).Any(x=>x.Background==Coast.Value),"use night cover");
        Go(4);Capture(dir,"pt-night-settings");
        Walk<ComboBox>(page).First().SelectedIndex=0;
        Assert(!p.PT&& !new Profile(dir).PT,"English persistence");
        ComboBox Pick(string label)=>Walk<ComboBox>(page).Single(x=>AutomationProperties.GetName(x)==label);
        Go(0);Capture(dir,"en-home",910,645);
        Pick("FPS limit").SelectedIndex=5;
        Go(1);Capture(dir,"small-graphics",910,645);
        Assert(Pick("Frame rate limit").SelectedIndex==5&&p.Pic("frame_rate")=="120","quick settings to graphics");
        Pick("Frame rate limit").SelectedIndex=0;
        Pick("DLSS preset").SelectedIndex=1;
        Assert(p.Command(true).Environment["LARP_DLSS_PRESET"]=="M","DLSS model");
        Pick("DLSS preset").SelectedIndex=0;
        Go(4);Capture(dir,"en-system");
        Pick("HUD shortcut").SelectedIndex=10;
        Assert(p.Pic("panel_key")=="f11","HUD shortcut");
        Pick("HUD shortcut").SelectedIndex=0;
        Pick("Language").SelectedIndex=1;
        Go(0);Capture(dir,"pt-quick");
        Assert(Pick("Limite de FPS").SelectedIndex==0&&p.Pic("frame_rate")=="default","graphics to quick settings");
        Go(4);Capture(dir,"pt-system");Walk<ComboBox>(page).First().SelectedIndex=0;
        Go(1);Capture(dir,"en-graphics");
        var original=File.ReadAllText(p.Ini);
        var fps=Walk<ComboBox>(page).First(x=>AutomationProperties.GetName(x)=="Frame rate limit");
        fps.SelectedIndex=4;Assert(p.Pic("frame_rate")=="60","fps 60");
        fps.SelectedIndex=0;Assert(p.Pic("frame_rate")=="default","fps default");
        foreach(var (label,key,expected) in new[]{
            ("Reflex 2 Frame Warp","frame_warp","on"),
            ("Frame Warp reach (°)","frame_warp_reach","1.5"),
            ("Smooth frame pacing","frame_pacing","on"),
            ("Texture sharpness","texture_sharpness","soft"),
            ("16× anisotropic filtering","anisotropic_filtering","on"),
            ("Full-detail reflections","full_reflections","on"),
            ("Colour filter","color_filter","25%"),
            ("Passes","neural_rendering_passes","2x"),
            ("Model preset","neural_rendering_preset","a"),
            ("Rain correction","rain_fix","on")}) {
            var choice=Walk<ComboBox>(page).Single(x=>AutomationProperties.GetName(x)==label);
            Assert(choice.SelectedIndex==0,"default "+key);
            choice.SelectedIndex=2;
            Assert(p.Pic(key)==expected,"set "+key);
            choice.SelectedIndex=0;
            Assert(p.Pic(key)=="default","clear "+key);
        }
        File.WriteAllText(p.Ini,original);
        string save=Path.Combine(p.Title,"saves");Directory.CreateDirectory(save);
        var marker=Path.Combine(save,"caldas-fixture");
        File.WriteAllText(marker,"A");
        var backup=p.Backup("manual");
        File.WriteAllText(marker,"B");p.Restore(backup);
        Assert(File.ReadAllText(marker)=="A"&&p.Backups().Length==2,"restore and rollback");
        var portable=Path.Combine(dir,"Other computer","data","7952987A");
        var slot=Path.Combine(portable,"saves","user","id","SARC0015~example","v1");
        Directory.CreateDirectory(slot);File.WriteAllText(Path.Combine(slot,"manifest"),"fixture");
        Assert(Profile.FindProfile(Path.Combine(dir,"missing"),Path.Combine(dir,"Other computer"))==portable,"fallback profile");
        Assert(Profile.FindProfile(Path.Combine(portable,"saves"))==portable,"saves subfolder");
        Assert(Profile.FindProfile(Path.Combine(dir,"missing"))==null,"missing profile");
        var keep=Path.Combine(p.Title,"storage","caldas-fixture");
        Directory.CreateDirectory(Path.GetDirectoryName(keep)!);File.WriteAllText(keep,"local");
        p.ImportProgress(portable);
        Assert(File.ReadAllText(keep)=="local" && File.ReadAllText(p.Ini)==original && p.Backups().Length==3,"preserve settings");
        Assert(File.Exists(Path.Combine(slot,"manifest")) && Profile.LastSave(p.Title)!=null,"import from another PC");
        p.Restore(p.Backups().First());Assert(File.ReadAllText(marker)=="A","revert import");
        var dummy=Path.Combine(dir,"fixture.asi");File.WriteAllText(dummy,"not executable");
        p.Install(dummy);Assert(p.Plugins().Single().EndsWith(".off"),"disabled");
        p.ToggleMod(p.Plugins().Single());Assert(p.Plugins().Single().EndsWith(".asi"),"enabled");
        p.ToggleMod(p.Plugins().Single());Assert(!p.On("mods"),"master");
        Go(0);Capture(dir,"small",910,645);
        var launch=p.Command(false);
        Assert(Path.GetFileName(Path.GetDirectoryName(launch.FileName))=="0.9.4","isolated engine path");
        Assert(launch.Environment["LARP_OVERLAY_THEME"]=="caldas" && p.Cache==Path.Combine(dir,"cache-0.9"),"new HUD and cache");
        Assert(!launch.Environment.ContainsKey("LARP_RESOLUTION"),"native automatic resolution");
        Assert(launch.ArgumentList.Contains("--execute")&&launch.Environment["LARP_DATA_DIR"]==p.Data&&launch.Environment["LARP_NO_MODS"]=="1","plan");
        var check=p.Command(true);Assert(!check.ArgumentList.Contains("--execute"),"preflight only");
        foreach(var mode in new[]{"balanced","fast","full"}) {
            p.Set("prepareMode",mode);
            var prep=p.Command(true,true);
            Assert(prep.ArgumentList.SequenceEqual(new[]{"prepare-shaders",p.Game,"--prepare-mode",mode})
                && prep.Environment["LARP_NO_MODS"]=="1" && prep.Environment["LARP_CACHE_DIR"]==p.Cache
                && !prep.Environment.ContainsKey("LARP_RESOLUTION"),"shader plan "+mode);
        }
        Assert(launch.Environment["CALDAS_LANGUAGE"]=="en"&&launch.Environment["LARP_PERF_OVERLAY"]=="mini"
            &&!launch.Environment.ContainsKey("LARP_SUBRENDER_WORKERS")&&!launch.Environment.ContainsKey("LARP_HIDE_PIPELINE_BANNER"),"default HUD");
        var legacy=File.ReadAllText(p.Prefs);
        var old=System.Text.Json.JsonSerializer.Deserialize<Dictionary<string,string>>(legacy)!;
        foreach(var key in new[]{"caldasWorkers","caldasBatch","workerMode","batchState","gaps","tls"})old[key]="1";
        File.WriteAllText(p.Prefs,System.Text.Json.JsonSerializer.Serialize(old));
        var migrated=new Profile(dir);
        foreach(var plan in new[]{migrated.Command(false),migrated.Command(true),migrated.Command(true,true)}) {
            foreach(var key in new[]{"CALDAS_BATCH_STATE","LARP_TEX_LOCAL_INFO","LARP_TEX_REUSE_GAPS","LARP_SUBRENDER_WORKERS"})
                Assert(!plan.Environment.ContainsKey(key),"legacy override "+key);
        }
        Assert(migrated.On("caldasBatch"),"previous preferences preserved for rollback");
        File.WriteAllText(p.Prefs,legacy);
        p.Set("lang","pt");p.Set("hudMode","full");p.Set("hudScale","125%");p.Set("showPipelines","0");p.Set("resolution","1920x1080");
        var env=new Profile(dir).Command(false).Environment;
        Assert(env["CALDAS_LANGUAGE"]=="pt"&&env["LARP_PERF_OVERLAY"]=="1"&&env["LARP_PANEL_SCALE"]=="125%"
            &&env["LARP_RESOLUTION"]=="1920x1080"&&env["LARP_HIDE_PIPELINE_BANNER"]=="1","custom HUD");
        p.Set("hudMode","off");Assert(p.Command(false).Environment["LARP_PERF_OVERLAY"]=="0","hidden HUD");
        Assert(File.ReadAllText(p.Ini)==original,"HUD must preserve picture settings");
        var firstRun=Path.Combine(dir,"clean-setup");
        var source=Path.Combine(firstRun,"fixture-profile");
        var sample=Path.Combine(source,"saves","user","id","SARC0015~example","v1");
        Directory.CreateDirectory(sample);
        File.WriteAllText(Path.Combine(sample,"manifest"),"sample");
        File.WriteAllText(Path.Combine(source,"settings.ini"),"[picture]\nframe_rate = 120\nupscaler_mode = quality\n");
        File.WriteAllText(Path.Combine(firstRun,"fixture-config.json"),
            """{"launch":{"console":"series-x","subrenderWorkers":8,"prepareMode":"full","dlssPreset":"M","asyncCompute":false,"allowTearing":false,"useMfgUnlocker":true}}""");
        var fresh=new Profile(firstRun);
        var plan090=fresh.Command(false);
        Assert(fresh.Get("console")=="series-x"&&fresh.Get("prepareMode")=="full"
            &&fresh.Pic("frame_rate")=="120"&&fresh.Pic("upscaler_mode")=="quality"
            &&Profile.LastSave(fresh.Title)!=null&&!fresh.PT,"first run profile");
        Assert(plan090.Environment["LARP_SUBRENDER_WORKERS"]=="8"&&plan090.Environment["LARP_DLSS_PRESET"]=="M"
            &&plan090.Environment["LARP_ASYNC_COMPUTE"]=="0"&&plan090.Environment["LARP_NO_TEARING"]=="1"
            &&!plan090.Environment.Keys.Any(x=>x.StartsWith("LARP_MFG")),"0.9.0 launch options");
        var shared=Path.Combine(firstRun,"My VODKA cache");
        Directory.CreateDirectory(shared);
        var sentinel=Path.Combine(shared,"keep.txt");
        File.WriteAllText(sentinel,"unchanged");
        File.WriteAllText(Path.Combine(firstRun,"fixture-config.json"),
            System.Text.Json.JsonSerializer.Serialize(new{paths=new{cacheDir=shared}}));
        var existing=new Profile(firstRun);
        Assert(existing.SharedCache&&existing.Cache==shared,"configured cache for existing profiles");
        foreach(var cmd in new[]{existing.Command(false),existing.Command(true),existing.Command(true,true)}) {
            Assert(cmd.Environment["LARP_CACHE_DIR"]==shared&&cmd.Environment["LARP_DATA_DIR"]==fresh.Data&&
                cmd.Environment["LARP_DATA_DIR"]!=shared,"only cache is shared");
        }
        Assert(File.ReadAllText(sentinel)=="unchanged","no cache reset");
        var before=File.ReadAllText(existing.Ini);
        var cold=existing.Command(false);
        Assert(existing.Get("pipelineStartup")=="adaptive"&&PipelineStartup.Describe(cold.Environment)=="full","cold startup");
        string pipelines=Path.Combine(shared,"pipelines");
        string blobFolder=Path.Combine(pipelines,"blobs","ab");
        Directory.CreateDirectory(blobFolder);
        var pipelineFile=Path.Combine(pipelines,"created-pipelines.bin");
        var shaderFile=Path.Combine(pipelines,"created-shaders.bin");
        var draws=Path.Combine(pipelines,"drawn-pipelines.txt");
        static void Index(string file,string tag) {
            using var stream=new BinaryWriter(File.Create(file));
            stream.Write(System.Text.Encoding.ASCII.GetBytes(tag));stream.Write(4);stream.Write(1234);
        }
        Index(pipelineFile,"VICPSOS1");
        Index(shaderFile,"VICPSHD1");
        File.WriteAllText(Path.Combine(blobFolder,new string('0',30)),"test");
        File.WriteAllLines(draws,Enumerable.Repeat(new string('f',32),256));
        Assert(!PipelineStartup.HasHistory(shared),"menu or duplicate keys");
        File.WriteAllLines(draws,Enumerable.Range(1,256).Select(n=>n.ToString("x32")));
        File.WriteAllLines(draws,Enumerable.Range(1,PipelineStartup.MinDraws).Select(n=>n.ToString("x32")),new System.Text.UTF8Encoding(true));
        Assert(PipelineStartup.HasHistory(shared),"UTF-8 BOM at history threshold");
        var hot=existing.Command(false);
        Assert(PipelineStartup.Describe(hot.Environment)=="history"&&hot.Environment["LARP_LAZY_PIPELINES"]=="1"
            &&hot.Environment["LARP_CUT_PSO_PRELOAD"]=="1"&&hot.Environment["LARP_WARM_SIBLINGS"]=="1","adaptive replay");
        var allowed=new[]{"LARP_LAZY_PIPELINES","LARP_LAZY_DRAWN_REPLAY","LARP_CUT_PSO_PRELOAD","LARP_WARM_SIBLINGS"};
        foreach(var key in cold.Environment.Keys.Union(hot.Environment.Keys).Except(allowed))
            Assert(hot.Environment[key]==cold.Environment[key],"unchanged environment "+key);
        Assert(cold.ArgumentList.SequenceEqual(hot.ArgumentList)&&File.ReadAllText(existing.Ini)==before,"unchanged graphics and arguments");
        foreach(var plan in new[]{existing.Command(true),existing.Command(true,true)})
            Assert(!plan.Environment.ContainsKey("LARP_LAZY_DRAWN_REPLAY")&&plan.Environment["LARP_LAZY_PIPELINES"]=="0","no change to verify or prepare");
        existing.Set("pipelineStartup","eager");
        Assert(PipelineStartup.Describe(new Profile(firstRun).Command(false).Environment)=="full","manual full");
        existing.Set("pipelineStartup","demand");
        Assert(PipelineStartup.Describe(existing.Command(false).Environment)=="demand","manual demand");
        existing.Set("pipelineStartup","adaptive");
        File.WriteAllBytes(shaderFile,"VICPSHD1"u8.ToArray());
        Assert(PipelineStartup.Describe(existing.Command(false).Environment)=="full","truncated cache");
        Index(shaderFile,"BADINDEX");
        Assert(!PipelineStartup.HasHistory(shared),"unknown format");
        var queueLog=Path.Combine(dir,"queue-test.log");
        File.WriteAllText(queueLog,"nothing completed yet");
        Assert(PipelineStartup.QueueTime(queueLog)==null,"no fabricated startup time");
        File.AppendAllText(queueLog,"\nCaldas startup_queue_ms=16412\r\n");
        Assert(PipelineStartup.QueueTime(queueLog)==16412,"startup timing");
        Go(1);Capture(dir,"pt-pipeline-page",910,645);
        ((ScrollViewer)page.Content).ScrollToBottom();Capture(dir,"pt-pipeline-mode",910,645);
        var startup=Pick("Arranque das pipelines");
        Assert(startup.SelectedIndex==0,"default adaptive selection");
        startup.SelectedIndex=1;Assert(p.Get("pipelineStartup")=="eager","manual full selection");
        startup.SelectedIndex=0;
        Assert(Profile.VodkaCache("relative",shared)==null&&Profile.VodkaCache("",shared)==shared,"cache discovery");
        Assert(Profile.VodkaCache(sentinel,shared)==null&&Profile.VodkaCache(Path.GetPathRoot(dir)!,shared)==null,"reject invalid paths");
        string FeedRow(string v,bool draft=false,string? url=null) {
            var r=new Release(Version.Parse(v),10,new string('a',64));
            return System.Text.Json.JsonSerializer.Serialize(new{tag_name="v"+v,draft,prerelease=true,
                assets=new[]{new{name=r.Folder+"-win64.zip",size=10,digest="sha256:"+r.Hash,browser_download_url=url??r.Download}}});
        }
        var feed="["+string.Join(",",FeedRow("0.9.2"),FeedRow("0.10.0"),FeedRow("1.0.0",true),
            FeedRow("2.0.0",false,"https://invalid.example/other.zip"),FeedRow("0.9.0"))+"]";
        available=Updates.Select(feed,new Version(0,9,1));
        Assert(available?.Version==new Version(0,10,0),"preview order, drafts and origin");
        Assert(Updates.Select(feed,new Version(0,10,0))==null,"no downgrade");
        var bad=new Release(new Version(0,10,0),new FileInfo(sentinel).Length,new string('0',64));
        try{Updates.Unpack(sentinel,bad,dir,CancellationToken.None);throw new InvalidOperationException("wrong checksum accepted");}
        catch(InvalidDataException ex) when(ex.Message=="SHA-256"){}
        Go(4);Capture(dir,"pt-update",910,645);
        Go(0);Capture(dir,"pt-badge",910,645);
        available=null;
        fresh.Picture("frame_rate","60");
        Assert(new Profile(firstRun).Pic("frame_rate")=="60"&&File.ReadAllText(Path.Combine(source,"settings.ini")).Contains("120"),"isolated settings");
    }
}

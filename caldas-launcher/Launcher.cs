// Caldas launcher, GPL-3.0-or-later
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Shell;
using System.Windows.Input;
using System.Windows.Automation;
using System.Windows.Threading;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Collections.Generic;
using Microsoft.Win32;


using IOPath=System.IO.Path;

namespace Caldas;
internal sealed partial class Launcher:Window {
    const string BackgroundInk="#0D0D20", Bright="#FBFAFF", Dim="#BCBBDD", PanelFill="#19192F", Stroke="#33334F";
    const string Clear="#00000000";
    static SolidColorBrush Paint(string hex) {
        var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));b.Freeze();return b;
    }
    readonly Profile p;
    string T(string en,string pt)=>p.T(en,pt);
    int current;
    bool working;
    readonly Grid shell=new();
    readonly ContentControl page=new(){HorizontalContentAlignment=HorizontalAlignment.Stretch,VerticalContentAlignment=VerticalAlignment.Stretch};
    readonly ContentControl status=new(){HorizontalContentAlignment=HorizontalAlignment.Stretch};
    readonly ContentControl menu=new(){HorizontalContentAlignment=HorizontalAlignment.Stretch};
    readonly DispatcherTimer toastTimer=new(){Interval=TimeSpan.FromSeconds(4)};
    readonly BitmapFrame logo;
    bool test;
    static readonly int[] NavOrder={0,1,3,2,4,5};
    static readonly string[] navIcon={"\uE80F","\uE7F4","\uECAA","\uE74E","\uE713","\uE756"};
    string[] Tabs=>new[]{T("Play","Jogar"),T("Graphics","Gráficos"),"Mods","Saves",T("System","Sistema"),T("Logs","Registos")};
    public Launcher(Profile profile,bool testing) {
        p=profile;test=testing;
        Resources.MergedDictionaries.Add(new ResourceDictionary{Source=new Uri("pack://application:,,,/Skin.xaml")});
        Title="Caldas Launcher · "+Updates.Current;FontFamily=new FontFamily("Segoe UI");FontSize=14;
        Background=Paint(BackgroundInk);Foreground=Paint(Bright);
        Width=Math.Min(1150,SystemParameters.WorkArea.Width-36);
        Height=Math.Min(785,SystemParameters.WorkArea.Height-30);
        MinWidth=Math.Min(900,Width);MinHeight=Math.Min(635,Height);
        WindowStyle=WindowStyle.None;
        WindowChrome.SetWindowChrome(this,new WindowChrome {CaptionHeight=0,ResizeBorderThickness=new Thickness(6),CornerRadius=new CornerRadius(0),GlassFrameThickness=new Thickness(0),UseAeroCaptionButtons=false});
        WindowStartupLocation=WindowStartupLocation.CenterScreen;UseLayoutRounding=true;
        TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
        var icons=new IconBitmapDecoder(new Uri("pack://application:,,,/Mark.ico"),BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
        logo=icons.Frames.MaxBy(frame=>frame.PixelWidth)!;
        Icon=logo;
        shell.RowDefinitions.Add(new RowDefinition{Height=new GridLength(74)});
        shell.RowDefinitions.Add(new RowDefinition());
        shell.RowDefinitions.Add(new RowDefinition{Height=new GridLength(86)});
        shell.Children.Add(menu);Grid.SetRow(page,1);Grid.SetRow(status,2);
        shell.Children.Add(page);shell.Children.Add(status);Content=shell;
        toastTimer.Tick+=(_,_)=>{toastTimer.Stop();Footer();};
        SizeChanged+=(_,e)=>{
            double fit=Math.Min(1,Math.Min(e.NewSize.Width/900,e.NewSize.Height/635));
            if(fit>0)shell.LayoutTransform=fit<1?new ScaleTransform(fit,fit):Transform.Identity;
        };
        Closing+=(_,e)=>{if(working){e.Cancel=true;if(installCancel!=null)installCancel.Cancel();else WindowState=WindowState.Minimized;}};
        Closed+=(_,_)=>updateLifetime.Cancel();
        if(!test && p.On("checkUpdates"))Loaded+=CheckOnOpen;
        StateChanged+=(_,_)=>shell.Margin=WindowState==WindowState.Maximized?new Thickness(7):new Thickness(0);
        PreviewKeyDown+=(_,e)=>{
            if(working)return;
            if(e.Key==Key.Escape&&current!=0)Go(0);
            if(e.Key==Key.F5)Go(current);
            if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key>=Key.D1&&e.Key<=Key.D6)Go(NavOrder[e.Key-Key.D1]);
        };
        Go(p.NeedsSetup||(!test&&!p.On("manualLib")&&!p.Lib.Equals(p.ManagedLib,StringComparison.OrdinalIgnoreCase))?SetupPage:0);
    }
    static TextBlock Text(string text,double size=14,string color=Bright,bool bold=false) =>
        new(){Text=text,FontSize=size,Foreground=Paint(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
            VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
    static TextBlock IconText(string glyph,double size=17,string color=Bright) {
        var x=Text(glyph,size,color);x.FontFamily=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");return x;
    }
    static StackPanel Stack(params UIElement[] children) {
        var s=new StackPanel();foreach(var c in children)s.Children.Add(c);return s;
    }
    static StackPanel Line(params UIElement[] children){
        var s=Stack(children);s.Orientation=Orientation.Horizontal;s.VerticalAlignment=VerticalAlignment.Center;return s;
    }
    static Border Gap(double x,double y=0)=>new(){Width=x,Height=y};
    static Border Box(UIElement child,string bg=PanelFill,double radius=12,double pad=0,string border=Stroke) =>
        new(){Background=Paint(bg),CornerRadius=new CornerRadius(radius),Padding=new Thickness(pad),BorderThickness=new Thickness(border==Clear?0:1),BorderBrush=Paint(border),Child=child};
    static Grid Pair(FrameworkElement left,FrameworkElement right) {
        var grid=new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition());grid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        Grid.SetColumn(right,1);grid.Children.Add(left);grid.Children.Add(right);return grid;
    }
    static void Label(DependencyObject el,string text)=>AutomationProperties.SetName(el,text);
    void Safe(Action a) {
        try{a();}catch(Exception ex){if(test)throw;MessageBox.Show(this,ex.Message,"Caldas",MessageBoxButton.OK,MessageBoxImage.Warning);Go(current);}
    }
    Button Btn(object content,Action click,string bg="#25234A",string border="#4B4677",double pad=16) {
        var b=new Button{Content=content,Background=Paint(bg),BorderBrush=Paint(border),Padding=new Thickness(pad,10,pad,10)};
        b.Click+=(_,_)=>Safe(click);return b;
    }
    Button ActionBtn(string text,string glyph,Action click,bool primary=false) {
        var tone=primary?"#230F2C":Bright;
        var b=Btn(Line(IconText(glyph,16,tone),Gap(9),Text(text,14,tone,true)),click,primary?Pink:"#262346",primary?Clear:"#514975");
        if(primary)b.Background=Fade("#FF88D1","#FF60A8");
        Label(b,text);return b;
    }
    static void Slant(Button button) {
        button.RenderTransformOrigin=new Point(.5,.5);
        button.RenderTransform=new SkewTransform(-11,0);
        if(button.Content is FrameworkElement caption) {
            caption.RenderTransformOrigin=new Point(.5,.5);
            caption.RenderTransform=new SkewTransform(11,0);
        }
    }
    void Header() {
        var grid=new Grid{Margin=new Thickness(25,0,13,0),Background=Brushes.Transparent};
        grid.MouseLeftButtonDown+=(_,e)=>{if(e.ClickCount==2)Maximize();else if(e.LeftButton==MouseButtonState.Pressed)DragMove();};
        var brand=Text("CALDAS",23,Bright,true);brand.FontFamily=new FontFamily("Segoe UI Black");brand.FontStyle=FontStyles.Italic;
        var mark=new Image{Source=logo,Width=38,Height=38};
        RenderOptions.SetBitmapScalingMode(mark,BitmapScalingMode.HighQuality);
        var tabs=Line(mark,Gap(7),brand,Gap(30));
        tabs.HorizontalAlignment=HorizontalAlignment.Left;
        foreach(int n in NavOrder) {
            bool active=n==current;
            var tab=Btn(Text(Tabs[n],14,active?"#260E29":Dim,true),()=>{if(!working)Go(n);},Clear,Clear,13);
            tab.Padding=new Thickness(12,7,12,7);
            tab.Height=37;
            if(active)tab.Background=Fade("#FF9FDB","#FF63B8",true);
            Label(tab,Tabs[n]);Slant(tab);tabs.Children.Add(tab);tabs.Children.Add(Gap(3));
        }
        Button ControlButton(string glyph,string name,Action a) {
            var b=Btn(IconText(glyph,12,Dim),a,Clear,Clear,9);b.ToolTip=name;b.Width=34;b.Height=36;Label(b,name);return b;
        }
        var language=Btn(Line(IconText("\uE774",15,Aqua),Gap(7),Text(p.PT?"PT":"EN",13,Bright,true)),()=>{
            if(working)return;
            p.Set("lang",p.PT?"en":"pt");Go(current);
        },Clear,Stroke,10);
        language.ToolTip=T("Mudar para português","Switch to English");Label(language,(string)language.ToolTip);
        language.Height=34;language.Padding=new Thickness(9,5,9,5);
        var controls=Line(language,Gap(13),ControlButton("\uE921",T("Minimize","Minimizar"),()=>WindowState=WindowState.Minimized),
            ControlButton("\uE922",T("Maximize or restore","Maximizar ou restaurar"),Maximize),
            ControlButton("\uE8BB",T("Close","Fechar"),Close));
        if(available!=null) {
            var badge=Btn(Text("↑  "+available.Version,13,Aqua,true),()=>{if(!working){Go(4);}},Clear,Stroke,9);
            badge.ToolTip=T("Caldas update available","Nova versão do Caldas");
            Label(badge,(string)badge.ToolTip);
            controls.Children.Insert(0,Gap(10));controls.Children.Insert(0,badge);
        }
        var fit=new Viewbox{Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,Child=tabs,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(5,0,14,0)};
        grid.Children.Add(Pair(fit,controls));
        menu.Content=new Border{Background=Fade("#19162F","#101126"),Child=grid,BorderBrush=Paint(Stroke),BorderThickness=new Thickness(0,0,0,1)};
    }
    void Maximize()=>WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;
    Action<string>? shaderProgress;
    void Footer(string message="",bool preparing=false) {
        shaderProgress=null;
        if(current==SetupPage){SetupFooter(message);return;}
        var problem=!working&&p.Problems().Length>0;
        var msg=message.Length>0?message:working?T("Session in progress","Sessão em curso"):
            problem?T("Check your setup in System","Verifica a instalação em Sistema"):T("Ready to play","Pronto para jogar");
        var resolution=p.Get("resolution") is "default" or "auto"?"Auto":ChoiceName(p.Get("resolution"));
        var summary=ChoiceName(p.Get("console"))+"   /   "+resolution+"   /   "+ChoiceName(p.Pic("upscaler"));
        var title=Text(msg,16,Bright,true);title.ToolTip=msg;
        var details=Text(summary,13,Dim);
        var info=Stack(title,Gap(0,3),details);
        if(preparing) {
            var bar=new Grid{Height=5,Margin=new Thickness(0,7,0,0)};
            var done=new ColumnDefinition{Width=new GridLength(0,GridUnitType.Star)};
            var rest=new ColumnDefinition();
            bar.ColumnDefinitions.Add(done);
            bar.ColumnDefinitions.Add(rest);
            var track=Box(Gap(0,5),Stroke,3,0);
            Grid.SetColumnSpan(track,2);bar.Children.Add(track);
            var fill=Box(Gap(0,5),Pink,3,0);
            fill.Background=Fade(Pink,Aqua);
            bar.Children.Add(fill);
            info.Children.Add(bar);
            details.Text=T("Scanning game files…","A procurar shaders nos ficheiros do jogo…");
            shaderProgress=count=>{
                var parts=count.Split('/');
                if(parts.Length!=2||!int.TryParse(parts[0],out int n)||!int.TryParse(parts[1],out int total)
                    ||total<=0||n<0||n>total)return;
                done.Width=new GridLength(n,GridUnitType.Star);
                rest.Width=new GridLength(total-n,GridUnitType.Star);
                title.Text=message+"   "+(100L*n/total)+"%";
                title.ToolTip=title.Text;
                details.Text=count+(n==total?T("   ·   Finishing up…","   ·   A concluir…"):"");
            };
        }
        var dot=Box(Gap(9,9),problem?"#FFE185":working?Violet:Aqua,6,0,Clear);
        dot.VerticalAlignment=VerticalAlignment.Center;
        var left=new Grid{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,14,0)};
        dot.HorizontalAlignment=HorizontalAlignment.Left;
        info.Margin=new Thickness(20,0,0,0);left.Children.Add(dot);left.Children.Add(info);
        var verify=ActionBtn(T("Verify","Verificar"),"\uE9D5",()=>Launch(true));
        var prep=ActionBtn(T("Prepare shaders","Preparar shaders"),"\uE945",()=>Launch(true,true));
        var primary=ActionBtn(working?T("Busy","Ocupado"):T("Play","Jogar"),"\uE768",()=>Launch(false),true);
        primary.Width=146;primary.Height=46;Slant(primary);
        var buttons=Line(verify,Gap(9),prep,Gap(18),primary);
        buttons.IsEnabled=!working;
        var footer=Pair(left,buttons);
        footer.Margin=new Thickness(32,0,35,0);
        status.Content=new Border{Background=Fade("#1E1835","#14152C"),BorderBrush=Paint(Stroke),BorderThickness=new Thickness(0,1,0,0),Child=footer};
    }
    void Toast(string message) {Footer(message);toastTimer.Stop();toastTimer.Start();}
    void Go(int section) {
        current=section;updatePanel=null;toastTimer.Stop();Header();Footer();
        if(section==SetupPage){page.Content=SetupView();return;}
        if(section==0){page.Content=Home();return;}
        var body=new StackPanel{Margin=new Thickness(34,24,27,26)};
        var note=section switch {
            1=>T("Changes are saved automatically for your next launch.","As alterações são guardadas para o próximo arranque."),
            2=>T("Manage native plugins for your Caldas profile.","Gere os plugins nativos do perfil Caldas."),
            3=>T("Your Caldas progress is separate from the original VODKA profile.","O progresso do Caldas fica separado do perfil VODKA original."),
            4=>T("Choose your language, folders and startup preferences.","Escolhe o idioma, as pastas e as preferências de arranque."),
            _=>T("Recent sessions, checks and shader preparation.","Sessões recentes, verificações e preparação de shaders.")};
        var shortcut=section==5?ActionBtn(T("Open logs","Abrir registos"),"\uE8B7",()=>Open(p.Logs)):
            ActionBtn(T("Back to game","Voltar ao jogo"),"\uE72B",()=>Go(0));
        shortcut.VerticalAlignment=VerticalAlignment.Center;
        var icon=Box(IconText(navIcon[section],22,Aqua),"#28204A",12,14,"#554581");
        icon.VerticalAlignment=VerticalAlignment.Center;
        var top=Pair(Line(icon,Gap(16),Stack(Text(Tabs[section],28,Bright,true),Gap(0,4),Text(note,14,Dim))),
            shortcut);
        top.Margin=new Thickness(0,0,0,20);body.Children.Add(top);
        switch(section){case 1:GraphicsPage(body);break;case 2:ModsPage(body);break;case 3:SavesPage(body);break;case 4:SettingsPage(body);break;case 5:LogsPage(body);break;}
        page.Content=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Margin=new Thickness(0,0,5,0)};
    }
    static BitmapImage? LocalArt(string game,string name,int width) {
        if(!IOPath.IsPathFullyQualified(game))return null;
        try {
            var path=IOPath.Combine(game,name);
            if(!File.Exists(path)||new FileInfo(path).Length>32*1024*1024)return null;
            using var input=File.OpenRead(path);
            var img=new BitmapImage();
            img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;
            img.StreamSource=input;img.DecodePixelWidth=width;img.EndInit();img.Freeze();return img;
        } catch(Exception e) when (e is IOException or NotSupportedException or UnauthorizedAccessException or FormatException or ArgumentException) {return null;}
    }
    string ChoiceName(string key)=>key switch{
        "adaptive"=>T("Adaptive","Adaptativo"),"eager"=>T("Full","Completo"),"demand"=>T("On demand","A pedido"),
        "0"=>T("Automatic","Automático"),"mini"=>T("Compact","Compacto"),"auto"=>T("Automatic","Automático"),
        "en"=>"English","pt"=>"Português","default"=>T("Default","Predefinição"),
        "series-s"=>"Series S","series-x"=>"Series X","off"=>T("Off","Desligado"),"on"=>T("On","Ligado"),
        "rcas"=>"RCAS","cas"=>"CAS","nis"=>"NIS","dlss"=>"NVIDIA DLSS","fsr"=>"AMD FSR","xess"=>"Intel XeSS","boost"=>"Boost",
        "borderless"=>T("Borderless","Sem margens"),"windowed"=>T("Windowed","Janela"),
        "native"=>T("Native","Nativo"),"quality"=>T("Quality","Qualidade"),"ultra quality"=>T("Ultra quality","Ultra qualidade"),
        "performance"=>T("Performance","Desempenho"),"balanced"=>T("Balanced","Equilibrado"),
        "ultra performance"=>T("Ultra performance","Ultra desempenho"),
        "fast"=>T("Fast","Rápido"),"full"=>T("Full","Completo"),"1 level down"=>T("One level down","Menos um nível"),"2 levels down"=>T("Two levels down","Menos dois níveis"),
        "natural"=>"Natural","standard"=>T("Standard","Normal"),"cinematic"=>T("Cinematic","Cinematográfico"),
        "sharp"=>T("Sharp","Nítido"),"soft"=>T("Soft","Suave"),"a"=>"A","b"=>"B","1x"=>"1×",
        "insert"=>"Insert","home"=>"Home","end"=>"End","pageup"=>"Page Up","pagedown"=>"Page Down",
        "pause"=>"Pause","scrolllock"=>"Scroll Lock","printscreen"=>"Print Screen",
        _ when key.Length>1 && key[0]=='f' && char.IsDigit(key[1])=>key.ToUpperInvariant(),
        "2x"=>"2×","3x"=>"3×","4x"=>"4×",_=>key.Replace("x"," × ")};
    StackPanel Group(StackPanel body,string title) {
        var heading=Text(title.ToUpperInvariant(),12,Pink,true);heading.Margin=new Thickness(1,6,0,9);body.Children.Add(heading);
        var s=Stack();var box=Box(s,PanelFill,11,0);
        box.Margin=new Thickness(0,0,0,18);body.Children.Add(box);return s;
    }
    void Row(StackPanel group,string title,FrameworkElement action,string? desc=null) {
        var caption=Stack(Text(title,15,Bright,true));caption.VerticalAlignment=VerticalAlignment.Center;
        caption.Margin=new Thickness(0,0,22,0);
        if(!string.IsNullOrEmpty(desc)) {
            var info=Text(desc,13,Dim);info.Margin=new Thickness(0,4,0,0);info.ToolTip=desc;
            if(desc.Length>72&&!desc.Contains('\\'))info.TextWrapping=TextWrapping.Wrap;
            caption.Children.Add(info);
        }
        action.VerticalAlignment=VerticalAlignment.Center;
        var grid=Pair(caption,action);grid.MinHeight=36;
        group.Children.Add(new Border{Child=grid,Padding=new Thickness(19,10,19,10),BorderBrush=Paint(Stroke),BorderThickness=new Thickness(0,group.Children.Count==0?0:1,0,0)});
    }
    void Select(StackPanel group,string label,string key,string list,bool picture=false,string? note=null) {
        Row(group,label,Choice(label,key,list,picture),note);
    }
    ComboBox Choice(string label,string key,string list,bool picture=false) {
        var values=(picture?"default|"+list:list).Split('|').ToList();
        string value=picture?p.Pic(key):p.Get(key);
        if(!values.Contains(value))values.Add(value);
        var box=new ComboBox{ItemsSource=values.Select(ChoiceName).ToArray(),SelectedIndex=values.IndexOf(value)};
        Label(box,label);
        box.SelectionChanged+=(_,_)=>Safe(()=>{
            if(box.SelectedIndex<0)return;
            var v=values[box.SelectedIndex];
            if(picture)p.Picture(key,v);else p.Set(key,v);
            if(key=="lang")Go(4);
            Toast(T("Changes saved","Alterações guardadas"));
        });
        return box;
    }
    void Switch(StackPanel s,string label,string key,string? desc=null) {
        var toggle=new CheckBox{IsChecked=p.On(key)};Label(toggle,label);
        toggle.Click+=(_,_)=>Safe(()=>{
            if(key=="mods"&&toggle.IsChecked==true&&!Ask(T("Enabled plugins will run with your Windows account. Only use files you trust. Continue?","Os plugins ativos serão executados com a tua conta do Windows. Usa apenas ficheiros de confiança. Continuar?"))) {
                toggle.IsChecked=false;return;
            }
            p.Set(key,toggle.IsChecked==true?"1":"0");Toast(T("Changes saved","Alterações guardadas"));
        });
        Row(s,label,toggle,desc);
    }
    void GraphicsPage(StackPanel body) {
        var display=Group(body,T("Display","Ecrã"));
        Select(display,T("Console profile","Perfil da consola"),"console","series-s|series-x");
        Select(display,T("Resolution","Resolução"),"resolution",Resolutions);
        Select(display,T("Window mode","Modo de janela"),"display_mode","borderless|windowed",true);
        Select(display,T("Frame rate limit","Limite de FPS"),"frame_rate",Caps,true,T("Rendered frames before frame generation.","Fotogramas renderizados antes da geração adicional."));
        Select(display,T("Smooth frame pacing","Ritmo de fotogramas uniforme"),"frame_pacing","off|on",true,
            T("On by default. You can also change this in F10 while playing.","Ativo por predefinição. Também podes alterar esta opção no F10 durante o jogo."));
        Switch(display,T("Vertical sync","Sincronização vertical"),"vsync");
        Switch(display,T("Allow tearing","Permitir tearing"),"allowTearing");
        Switch(display,T("Ultrawide","Ecrã ultralargo"),"ultrawide");
        Select(display,"HDR10","hdr","off|on",true);
        var scale=Group(body,T("Upscaling and latency","Ampliação e latência"));
        Select(scale,T("Upscaler","Método de ampliação"),"upscaler",Upscalers,true);
        Select(scale,T("Upscaling mode","Modo de ampliação"),"upscaler_mode",Scales,true);
        Select(scale,T("Frame generator","Gerador de fotogramas"),"frame_generator","dlss|fsr|xess",true);
        Select(scale,T("Frame generation","Geração de fotogramas"),"frame_generation","off|2x|3x|4x",true,T("Use 2× with FSR or XeSS on NVIDIA.","Usa 2× com FSR ou XeSS em placas NVIDIA."));
        Select(scale,T("DLSS preset","Perfil DLSS"),"dlssPreset","default|M|L|K|J|E|D|C|B|A");
        Select(scale,T("Ray reconstruction","Reconstrução de raios"),"ray_reconstruction","off|on",true);
        Select(scale,T("Sharpening filter","Filtro de nitidez"),"upscaler_sharpener","rcas|cas|nis",true);
        Select(scale,"NVIDIA Reflex","reflex","off|on|boost",true);
        bool warpDll = new[]{"dlss","streamline"}.Any(dir=>File.Exists(Path.Combine(p.Lib,dir,"nvngx_latewarp.dll")));
        Select(scale,"Reflex 2 Frame Warp","frame_warp","off|on",true,warpDll
            ?T("Experimental. Requires RTX and an upscaler. Supports DLSS frame generation.",
               "Experimental. Requer RTX e ampliação. Compatível com geração de fotogramas DLSS.")
            :T("Optional. Enable it and open System → Setup to install the library.",
               "Opcional. Ativa a opção e abre Sistema → Configurar para instalar a biblioteca."));
        Select(scale,T("Frame Warp reach (°)","Alcance do Frame Warp (°)"),"frame_warp_reach","1.0|1.5|1.9|2.5|3.0|4.0",true,
            T("Above 1.9°, edges may blur.","Acima de 1,9°, as margens podem ficar desfocadas."));
        Select(scale,T("Sharpening","Nitidez"),"upscaler_sharpening","off|0.1|0.2|0.3|0.4|0.5|0.6|0.7|0.8|0.9|1",true);
        var nr=Group(body,T("DLSS 5 · Neural rendering","DLSS 5 · Renderização neural"));
        Select(nr,T("Neural rendering","Renderização neural"),"neural_rendering","off|on",true,
            T("Optional. Requires an RTX card, an upscaler and the separate Neural Rendering library. Off by default.",
              "Opcional. Requer uma RTX, ampliação e a biblioteca de renderização neural em separado. Desligada por predefinição."));
        Select(nr,T("Model resolution","Resolução do modelo"),"neural_rendering_scale","100%|75%|50%|25%",true);
        Select(nr,T("Passes","Passagens"),"neural_rendering_passes","1x|2x|3x",true,
            T("The engine limits 8 GB cards to one pass.","O motor limita as placas de 8 GB a uma passagem."));
        Select(nr,T("Style","Estilo"),"neural_rendering_style","natural|standard|cinematic",true);
        Select(nr,T("Strength","Intensidade"),"neural_rendering_strength","100%|80%|60%|40%|20%",true);
        const string steps="0%|25%|50%|75%|100%";
        Select(nr,T("Surface detail","Detalhe das superfícies"),"neural_rendering_detail","100%|75%|50%|25%|0%",true);
        Select(nr,T("Local contrast","Contraste local"),"neural_rendering_local_tone",steps,true);
        Select(nr,T("Skin detail","Detalhe da pele"),"neural_rendering_skin_detail","auto|"+steps,true);
        Select(nr,T("Automatic mask","Máscara automática"),"neural_rendering_auto_mask","off|on",true);
        Select(nr,T("Model preset","Modelo"),"neural_rendering_preset","auto|a|b",true);
        var world=Group(body,T("World and effects","Mundo e efeitos"));
        Select(world,T("Texture detail","Detalhe das texturas"),"texture_detail","full|1 level down|2 levels down",true);
        Select(world,T("Texture sharpness","Nitidez das texturas"),"texture_sharpness","sharp|soft|off",true);
        Select(world,T("16× anisotropic filtering","Filtragem anisotrópica 16×"),"anisotropic_filtering","off|on",true,
            T("Changing this setting rebuilds some pipelines.","Alterar esta opção recompila algumas pipelines."));
        Select(world,T("Full-detail reflections","Reflexos com detalhe máximo"),"full_reflections","off|on",true,
            T("Increases GPU load.","Aumenta o trabalho da placa gráfica."));
        Select(world,T("Colour filter","Filtro de cor"),"color_filter",steps,true);
        Select(world,T("Draw distance","Distância de detalhe"),"draw_scale","20%|30%|40%|50%|60%|70%|80%|90%|100%|125%|150%",true);
        const string density="0%|10%|25%|40%|50%|65%|75%|85%|100%|125%|150%";
        Select(world,T("Pedestrian density","Densidade de peões"),"crowd_density",density,true);
        Select(world,T("Traffic density","Densidade do trânsito"),"traffic_density",density,true);
        Select(world,T("Motion blur","Desfoque de movimento"),"motion_blur","off|on",true);
        Select(world,T("Depth of field","Profundidade de campo"),"depth_of_field","off|on",true);
        Select(world,T("Rain correction","Correção da chuva"),"rain_fix","off|on",true,
            T("Use rainy weather presets outside missions and cutscenes.",
              "Ajusta os períodos de chuva fora das missões e das cinemáticas."));
        Select(world,T("Heat haze","Distorção de calor"),"heat_haze","off|on",true);
        Switch(world,T("Weather correction","Correção do clima"),"weatherFix");
        var gpu=Group(body,T("Rendering and pipelines","Renderização e pipelines"));
        Select(gpu,T("Render workers","Threads de renderização"),"subrenderWorkers","0|5|6|7|8");
        Switch(gpu,T("Async compute","Computação assíncrona"),"asyncCompute");
        Select(gpu,T("Pipeline startup","Arranque das pipelines"),"pipelineStartup","adaptive|eager|demand",false,
            T("Adaptive prioritizes previously used pipelines. Choose Full if new areas stutter.",
              "O modo adaptativo dá prioridade às pipelines já usadas. Se houver pausas em zonas novas, escolhe Completo."));
    }
    bool Ask(string text)=>MessageBox.Show(this,text,"Caldas",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
    static void Open(string path)=>Process.Start(new ProcessStartInfo("explorer.exe"){UseShellExecute=false,ArgumentList={path}});
    void ModsPage(StackPanel body) {
        var g=Group(body,T("Native plugins","Plugins nativos"));
        Switch(g,T("Load mods on launch","Carregar mods ao arrancar"),"mods",T("Only enable trusted DLL and ASI files. New imports start disabled.","Ativa apenas DLL e ASI de confiança. Novos ficheiros ficam desativados."));
        var import=ActionBtn(T("Import mod","Importar mod"),"\uE710",()=>{
            var d=new OpenFileDialog{Filter="DLL, ASI|*.dll;*.asi",CheckFileExists=true};
            if(d.ShowDialog(this)==true){p.Install(d.FileName);Go(2);Toast(T("Imported and disabled","Importado e desativado"));}
        },true);
        var open=ActionBtn(T("Open folder","Abrir pasta"),"\uE8B7",()=>Open(p.Mods));
        Row(g,T("Mod library","Biblioteca de mods"),Line(open,Gap(9),import),p.Mods);
        var files=p.Plugins();var list=Group(body,T("Installed","Instalados")+"   /   "+files.Length);
        if(files.Length==0)Row(list,T("No mods installed","Sem mods instalados"),IconText("\uECAA",24,Dim),T("Import a plugin above. F5 refreshes this list.","Importa um plugin acima. F5 atualiza a lista."));
        foreach(var f in files) {
            var off=Profile.Disabled(f);var name=IOPath.GetFileName(off?f[..^4]:f);
            var sw=new CheckBox{IsChecked=!off};Label(sw,name);
            sw.Click+=(_,_)=>Safe(()=>{
                if(off&&!Ask(T("Allow this plugin to run when mods are enabled?","Permitir a execução deste plugin quando os mods estiverem ativos?")+"\n"+name)){sw.IsChecked=false;return;}
                p.ToggleMod(f);Toast(T("Plugin selection saved","Seleção guardada"));Go(2);
            });
            Row(list,name,sw,((new FileInfo(f).Length+1023)/1024)+" KiB");
        }
    }
    DateTime? LastSave()=>Profile.LastSave(p.Title);
    void Import(string path) {
        var source=Profile.FindProfile(path);
        if(source==null)throw new IOException(T("Select the data folder containing GTA VI saves.","Escolhe a pasta de dados com os saves de GTA VI."));
        string Format(DateTime? t)=>t?.ToString("dd/MM/yyyy  HH:mm")??"—";
        var existing=LastSave();
        var incoming=Profile.LastSave(source);
        var warn=existing>incoming?T("Your current save is newer.\n","O teu save atual é mais recente.\n"):"";
        if(!Ask(warn+T("Replace your local saves? A backup will be kept.","Substituir os saves locais? Será guardada uma cópia.")+
            "\n\nCaldas    "+Format(existing)+"\n"+T("Import    ","Importar    ")+Format(incoming)+"\n"+source))return;
        p.ImportProgress(source);Go(3);Toast(T("Saves imported","Saves importados"));
    }
    void SavesPage(StackPanel body) {
        var group=Group(body,T("Active profile","Perfil ativo"));
        var latest=LastSave();
        Row(group,T("Caldas progress","Progresso Caldas"),Line(ActionBtn(T("Open folder","Abrir pasta"),"\uE8B7",()=>Open(p.Title)),Gap(8),
            ActionBtn(T("Back up now","Criar cópia"),"\uE74E",()=>{p.Backup("manual");Go(3);Toast(T("Backup created","Cópia guardada"));},true)),
            latest.HasValue?T("Last save  ·  ","Último save  ·  ")+latest.Value.ToString("dd/MM/yyyy  HH:mm"):T("No game save found","Nenhum save encontrado"));
        Switch(group,T("Automatic backup","Cópia automática"),"autoBackup",T("Keep a snapshot before each game session.","Guarda uma cópia antes de cada sessão."));
        var imports=Group(body,T("Import progress","Importar progresso"));
        var available=Profile.LastSave(p.Original);
        var importBtn=ActionBtn(T("Import saves","Importar saves"),"\uE8B5",()=>Import(p.Original));
        importBtn.IsEnabled=available.HasValue;
        Row(imports,T("Detected profile","Perfil detetado"),importBtn,
            available.HasValue?"VODKA    ·    "+available.Value.ToString("dd/MM/yyyy  HH:mm"):T("No local profile found.","Não foi encontrado um perfil local."));
        Row(imports,T("Another folder","Outra pasta"),ActionBtn(T("Browse","Escolher"),"\uE8B7",()=>{
            var picker=new OpenFolderDialog{Title=T("Select data, 7952987A or saves","Seleciona data, 7952987A ou saves")};
            if(picker.ShowDialog(this)==true)Import(picker.FolderName);
        }),T("Choose a local data folder or a copy from another PC.","Seleciona a pasta de dados local ou uma cópia de outro PC."));
        var copies=p.Backups();var list=Group(body,T("Backup history","Histórico de cópias")+"   /   "+copies.Length);
        Row(list,T("Local backups","Cópias locais"),ActionBtn(T("Open folder","Abrir pasta"),"\uE8B7",()=>Open(p.Snapshots)),p.Snapshots);
        foreach(var file in copies) {
            var path=file;
            var kind=file.EndsWith("_manual")?T("Manual backup","Cópia manual"):file.EndsWith("_auto")?T("Before launch","Antes de jogar"):T("Before restore","Antes da reposição");
            Row(list,Directory.GetLastWriteTime(path).ToString("dd/MM/yyyy   HH:mm:ss"),ActionBtn(T("Restore","Repor"),"\uE777",()=>Restore(path)),kind);
        }
    }
    void Restore(string path) {
        if(!Ask(T("Replace Caldas progress with this copy? Your current progress will be backed up first. Graphics stay unchanged.","Substituir o progresso do Caldas por esta cópia? O progresso atual ficará guardado. Os gráficos mantêm-se.")))return;
        p.Restore(path);Go(3);Toast(T("Progress restored","Progresso reposto"));
    }
    void SettingsPage(StackPanel body) {
        var group=Group(body,T("Launcher","Lançador"));
        Select(group,T("Language","Idioma"),"lang","en|pt",false,T("Launcher, HUD labels and shader progress.","Lançador, etiquetas da HUD e progresso dos shaders."));
        Row(group,T("Device and libraries","Dispositivo e bibliotecas"),
            ActionBtn(T("Setup","Configurar"),"\uE713",()=>Go(SetupPage)),DeviceName);
        UpdateRows(group);
        Switch(group,T("Caldas night cover","Capa noturna do Caldas"),"nightCover",
            T("Show the neon skyline in place of the local game cover.","Mostra a cidade néon em vez da capa local do jogo."));
        Switch(group,T("Minimize while playing","Minimizar durante o jogo"),"autoMinimize");
        Switch(group,T("Skip intro videos","Saltar vídeos de introdução"),"skipIntro");
        var hud=Group(body,T("In-game display","Painéis no jogo"));
        Select(hud,T("HUD at launch","HUD ao iniciar"),"hudMode","off|mini|full",false,
            T("The default shortcut is F9.","O atalho predefinido é F9."));
        Select(hud,T("HUD shortcut","Atalho da HUD"),"panel_key","f1|f2|f3|f4|f5|f6|f7|f8|f9|f11|f12|insert|home|end|pageup|pagedown|pause|scrolllock|printscreen|off",true);
        Select(hud,T("HUD size","Tamanho da HUD"),"hudScale","default|75%|100%|125%|150%|175%|200%");
        Switch(hud,T("Pipeline progress","Progresso dos pipelines"),"showPipelines",
            T("Show the current batch and how many are left.","Mostra o lote atual e quantos faltam compilar."));
        var shaders=Group(body,T("Shader preparation","Preparação de shaders"));
        Select(shaders,T("Preparation mode","Modo de preparação"),"prepareMode","fast|balanced|full",false,
            T("Balanced uses the current graphics profile. Full takes longer.","O modo equilibrado usa o perfil gráfico atual. O completo demora mais."));
        Row(shaders,p.SharedCache?T("Shared VODKA cache","Cache partilhada com o VODKA"):T("Local Caldas cache","Cache local do Caldas"),
            ActionBtn(T("Open folder","Abrir pasta"),"\uE838",()=>{Directory.CreateDirectory(p.Cache);Open(p.Cache);}),p.Cache);
        Row(shaders,T("Shader preparation","Preparação de shaders"),ActionBtn(T("Prepare shaders","Preparar shaders"),"\uE945",()=>Launch(true,true)),
            T("Compatible files are reused. Close the other launcher’s game before preparing.",
              "Os ficheiros compatíveis são reutilizados. Fecha o jogo no outro launcher antes de preparar."));
        var install=Group(body,T("Runtime files","Componentes gráficos"));
        RuntimeRows(install);
        var locations=Group(body,T("Installation","Instalação"));
        void Location(string title,string key,string filename) {
            Row(locations,title,ActionBtn(T("Browse","Escolher"),"\uE8B7",()=>{
                var picker=new OpenFolderDialog{Title=title};
                if(Directory.Exists(p.Get(key)))picker.InitialDirectory=p.Get(key);
                if(picker.ShowDialog(this)!=true)return;
                if(!File.Exists(IOPath.Combine(picker.FolderName,filename)))throw new IOException(T("The folder must contain ","A pasta deve conter ")+filename);
                if(key=="game")p.SelectGame(picker.FolderName);
                else {p.Set(key,picker.FolderName);p.Set("manualLib","1");}
                Go(4);
            }),p.Get(key)==""?T("Choose a folder","Seleciona uma pasta"):p.Get(key));
        }
        Location(T("Game folder","Pasta do jogo"),"game","game_scarlett_master.exe");
        Location(T("Runtime libraries","Bibliotecas do motor"),"lib",@"D3D12\D3D12Core.dll");
        var issues=p.Problems();
        Row(locations,T("Installation check","Verificação da instalação"),ActionBtn(T("Verify","Verificar"),"\uE9D5",()=>Launch(true)),
            issues.Length>0?string.Join("  ·  ",issues):T("Checks module loading without starting the game.","Verifica o carregamento de módulos sem iniciar o jogo."));
        var tools=Group(body,T("Diagnostics","Diagnóstico"));
        Row(tools,T("Session logs","Registos das sessões"),ActionBtn(T("Open logs","Abrir registos"),"\uE838",()=>Open(p.Logs)),p.Logs);
        Row(tools,T("Caldas profile","Perfil Caldas"),ActionBtn(T("Open folder","Abrir pasta"),"\uE8B7",()=>Open(p.Root)),p.Root);
    }
    async void Launch(bool verify,bool prepare=false) {
        if(working||test)return;
        var issues=p.Problems();
        if(p.NeedsSetup){Go(SetupPage);return;}
        if(issues.Length>0){Go(4);MessageBox.Show(this,string.Join("\n",issues),T("Check your setup","Verifica a configuração"));return;}
        if(Profile.Playing()){Toast(T("Close the game first","Fecha primeiro o jogo"));return;}
        working=true;toastTimer.Stop();page.IsEnabled=false;
        string preparing=T("Preparing shaders","A preparar shaders");
        var progress=new Progress<string>(count=>{if(working&&prepare)shaderProgress?.Invoke(count);});
        Footer(prepare?preparing:verify?T("Checking modules…","A verificar módulos…"):T("Playing  ·  Close the game to edit this profile","A jogar  ·  Fecha o jogo para editar o perfil"),prepare);
        try {
            if(!verify&&p.On("autoMinimize")) {
                WindowState=WindowState.Minimized;
                if(current==0)page.Content=null; // Release the decoded cover during play.
            }
            string counts=await Task.Run(()=>p.Run(verify,prepare,progress));
            if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;
            working=false;Go(current);Toast(prepare?T("Shaders prepared  ·  ","Shaders preparados  ·  ")+counts:verify?T("Module check passed","Módulos verificados"):T("Session ended","Sessão terminada"));
        } catch(Exception ex) {
            WindowState=WindowState.Normal;
            if(page.Content==null)Go(current);
            MessageBox.Show(this,ex.Message,"Caldas",MessageBoxButton.OK,MessageBoxImage.Warning);
        } finally {working=false;page.IsEnabled=true;if(!toastTimer.IsEnabled)Footer();}
    }
}

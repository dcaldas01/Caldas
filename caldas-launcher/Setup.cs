// Caldas launcher, GPL-3.0-or-later
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;
using System.Collections.Generic;
using Microsoft.Win32;

namespace Caldas;
internal sealed partial class Launcher {
    const int SetupPage=6;
    readonly GraphicsCard gpu=GraphicsCard.Detect();
    readonly Dictionary<string,bool> choices=new();
    CancellationTokenSource? installCancel;
    string DeviceName=>gpu.Name.Length>0?gpu.Display:T("GPU not identified","Placa gráfica não identificada");

    string[] SelectedLibraries() {
        var items=Libraries.Required(p).ToList();
        foreach(var k in new[]{"DLSS","Streamline","FSR","XeSS","DLSSRR","DLSSLATEWARP"}) {
            bool suggested=gpu.Recommended==k||(gpu.Recommended=="DLSS"&&k=="Streamline");
            if(choices.GetValueOrDefault(k,suggested||Libraries.Packs[k].Present(p.Lib)))items.Add(k);
        }
        if(items.Contains("DLSSRR")||items.Contains("DLSSLATEWARP"))items.Add("DLSS");
        return items.Distinct().OrderBy(k=>Array.IndexOf(new[]{"D3D12","SDL3","DLSS","Streamline","FSR","XeSS","DLSSRR","DLSSLATEWARP"},k)).ToArray();
    }
    void PickGame() {
        var dialog=new OpenFolderDialog{Title=T("Select the folder containing game_scarlett_master.exe","Escolhe a pasta com game_scarlett_master.exe")};
        if(p.GameFound)dialog.InitialDirectory=p.Game;
        if(dialog.ShowDialog(this)!=true)return;
        p.SelectGame(dialog.FolderName);
        Go(SetupPage);
    }
    FrameworkElement SetupView() {
        var body=new StackPanel{Margin=new Thickness(32,22,30,18)};
        var headline=Text(T("Set up Caldas","Configurar o Caldas"),29,Bright,true);
        var back=ActionBtn(T("Back to Play","Voltar a Jogar"),"\uE72B",()=>Go(0));
        body.Children.Add(Pair(headline,back));
        body.Children.Add(Gap(0,12));
        var columns=new Grid();
        columns.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
        columns.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(20)});
        columns.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1.09,GridUnitType.Star)});
        var left=Stack();var right=Stack();
        columns.Children.Add(left);Grid.SetColumn(right,2);columns.Children.Add(right);
        body.Children.Add(columns);
        var device=Group(left,T("01    Graphics card","01    Placa gráfica"));
        var gpuInfo=Stack();
        gpuInfo.Margin=new Thickness(18,16,18,16);
        gpuInfo.Children.Add(Text(DeviceName,16,Aqua,true));
        var gpuNote=Text(gpu.VideoBytes>0&&gpu.VideoBytes<8000000000UL
            ?T("Below the recommended 8 GB of VRAM.","Abaixo dos 8 GB de VRAM recomendados.")
            :T("Recommendations keep your graphics settings unchanged.","As sugestões mantêm as tuas definições gráficas."),13,Dim);
        gpuNote.TextWrapping=TextWrapping.Wrap;gpuNote.Margin=new Thickness(0,6,0,0);
        gpuInfo.Children.Add(gpuNote);device.Children.Add(gpuInfo);
        var paths=Group(left,T("02    Game files","02    Ficheiros do jogo"));
        var select=Stack();select.Margin=new Thickness(18,15,18,16);
        var path=Text(p.GameFound?p.Game:T("Select your game folder","Escolhe a pasta do teu jogo"),15,Bright,true);
        path.ToolTip=p.Game;select.Children.Add(path);
        var hint=Text(p.GameFound?T("Game executable found","Executável encontrado"):
            T("The folder must contain game_scarlett_master.exe. Game files are not included.",
              "A pasta deve conter game_scarlett_master.exe. Os ficheiros do jogo não estão incluídos."),13,p.GameFound?Aqua:Dim);
        hint.TextWrapping=TextWrapping.Wrap;hint.Margin=new Thickness(0,5,0,13);select.Children.Add(hint);
        var browse=ActionBtn(T("Browse","Escolher pasta"),"\uE8B7",PickGame);
        browse.HorizontalAlignment=HorizontalAlignment.Left;select.Children.Add(browse);paths.Children.Add(select);
        var cache=Text(p.SharedCache?T("Shared VODKA cache","Cache partilhada com o VODKA"):
            T("Private Caldas cache","Cache própria do Caldas"),13,Aqua,true);
        cache.ToolTip=p.Cache;
        left.Children.Add(Line(IconText("\uEDA2",16,Aqua),Gap(8),cache));
        var components=Group(right,T("03    Libraries","03    Bibliotecas"));
        var required=Libraries.Required(p).ToHashSet();
        var selected=SelectedLibraries();
        if(!Libraries.HasVisualCpp())Row(components,"Microsoft Visual C++ x64",
            Text(T("Required","Obrigatório"),13,Aqua,true),T("Microsoft installer","Instalador da Microsoft"));
        Row(components,"Direct3D 12  +  SDL3",Text(T("Required","Obrigatório"),13,Aqua,true),
            T("Installed in your Caldas profile.","Instalação no teu perfil do Caldas."));
        foreach(var (key,title) in new[]{("DLSS","NVIDIA DLSS"),("Streamline","NVIDIA Streamline"),("FSR","AMD FSR"),("XeSS","Intel XeSS"),
                ("DLSSRR","DLSS Ray Reconstruction"),("DLSSLATEWARP","Reflex 2 Frame Warp")}) {
            if((key is "DLSSRR" or "DLSSLATEWARP")&&!required.Contains(key)&&!Libraries.Packs[key].Present(p.Lib))continue;
            var toggle=new CheckBox{IsChecked=selected.Contains(key),IsEnabled=!required.Contains(key)};
            Label(toggle,title);
            toggle.Click+=(_,_)=>{choices[key]=toggle.IsChecked==true;};
            var note=key=="DLSSLATEWARP"?T("Optional NVIDIA library via vodka-runtimes","Biblioteca NVIDIA opcional via vodka-runtimes"):
                required.Contains(key)?T("Used by your current settings","Usado nas definições atuais"):
                Libraries.Packs[key].Present(p.ManagedLib)?T("Installed","Instalado"):
                gpu.Recommended==key||(gpu.Recommended=="DLSS"&&key=="Streamline")?T("Recommended","Recomendado"):null;
            Row(components,title,toggle,note);
        }
        var detail=Text(T("Caldas checks SHA-256 hashes and downloads only missing or damaged files. Internet may be required.",
            "O Caldas verifica os hashes SHA-256 e descarrega apenas os ficheiros em falta ou danificados. Pode ser necessária Internet."),13,Dim);
        detail.TextWrapping=TextWrapping.Wrap;right.Children.Add(detail);
        return new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
    }

    void SetupFooter(string message) {
        var title=Text(message.Length>0?message:working?T("Installing…","A instalar…"):
            p.GameFound?T("Ready to set up","Tudo pronto para configurar"):T("Choose a game folder to continue","Escolhe a pasta do jogo para continuar"),16,Bright,true);
        title.ToolTip=title.Text;
        var folder=Text(@"%LOCALAPPDATA%\CaldasLauncher\0.9\libraries",12,Dim);
        folder.ToolTip=p.ManagedLib;
        var text=Stack(title,Gap(0,3),folder);text.VerticalAlignment=VerticalAlignment.Center;text.Margin=new Thickness(0,0,15,0);
        var action=working?ActionBtn(T("Cancel","Cancelar"),"\uE711",()=>installCancel?.Cancel()):
            ActionBtn(T("Install and finish","Instalar e concluir"),"\uE896",InstallSelected,true);
        action.IsEnabled=working||p.GameFound;
        action.Height=45;
        var row=Pair(text,action);row.Margin=new Thickness(32,0,34,0);
        status.Content=new Border{Child=row,Background=Fade("#1E1835","#14152C"),BorderBrush=Paint(Stroke),BorderThickness=new Thickness(0,1,0,0)};
    }

    async void InstallSelected() {
        if(working||test||!p.GameFound)return;
        if(Profile.Playing()){Toast(T("Close the game first","Fecha primeiro o jogo"));return;}
        bool needVc=!Libraries.HasVisualCpp();
        if(needVc&&!Ask(T("Microsoft Visual C++ x64 is missing. Download the verified Microsoft installer and open it? Windows may request administrator approval.",
            "Falta o Microsoft Visual C++ x64. Descarregar e abrir o instalador verificado da Microsoft? O Windows pode pedir autorização de administrador.")))return;
        var names=SelectedLibraries();
        string active="",result="";
        bool complete=false;
        using var request=new CancellationTokenSource();
        installCancel=request;
        working=true;page.IsEnabled=false;toastTimer.Stop();Footer();
        var progress=new Progress<string>(name=>{
            if(installCancel==request){active=name;Footer(T("Verifying and installing  ·  ","A verificar e instalar  ·  ")+name);}
        });
        try {
            if(needVc) {
                active="Microsoft Visual C++ x64";
                Footer(active);
                await Libraries.InstallVisualCpp(request.Token);
            }
            await Task.Run(()=>Libraries.Install(p.ManagedLib,p.Lib,names,progress,request.Token));
            p.Set("lib",p.ManagedLib);p.Set("manualLib","0");
            complete=true;
            result=T("Caldas is set up","Configuração concluída");
        } catch(OperationCanceledException) when(request.IsCancellationRequested) {
            result=T("Installation cancelled","Instalação cancelada");
        } catch(Exception e) {
            result=T("Setup incomplete","Configuração incompleta");
            MessageBox.Show(this,active+"\n"+e.Message+"\n\n"+T("Retry or deselect optional libraries. Verified files will be reused.",
                "Tenta novamente ou desmarca as bibliotecas opcionais. Os ficheiros verificados serão reutilizados."),"Caldas",MessageBoxButton.OK,MessageBoxImage.Warning);
        } finally {
            installCancel=null;working=false;page.IsEnabled=true;
            Go(complete?0:SetupPage);Toast(result);
        }
    }
}

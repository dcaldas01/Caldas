// Caldas launcher, GPL-3.0-or-later
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using IOPath=System.IO.Path;

namespace Caldas;
internal sealed partial class Launcher {
    const string Resolutions="default|1280x720|1280x800|1280x960|1440x900|1440x1080|1600x900|1600x1200|1664x936|1680x1050|1920x1080|1920x1200|2160x1440|2560x1080|2560x1440|2560x1600|2880x1800|2880x1920|3440x1440|3840x1080|3840x1600|3840x2160|3840x2400|5120x1440|5120x2160";
    const string Scales="native|ultra quality|quality|balanced|performance|ultra performance";
    const string Caps="20|30|40|60|120";
    const string Upscalers="dlss|fsr|xess|off";

    FrameworkElement Home(string? previewFolder=null) {
        var grid=new Grid{Margin=new Thickness(30,18,30,22)};
        grid.RowDefinitions.Add(new RowDefinition{Height=new GridLength(65)});
        grid.RowDefinitions.Add(new RowDefinition());
        grid.RowDefinitions.Add(new RowDefinition{Height=new GridLength(98)});
        var headline=Text("Grand Theft Auto VI",31,Bright,true);
        headline.FontWeight=FontWeights.Bold;
        var version=Line(Text("CALDAS",12,Dim,true),Gap(8),Text(Updates.Current.ToString(),13,Aqua,true));
        var heading=Pair(headline,version);
        heading.Margin=new Thickness(0,0,0,12);
        grid.Children.Add(heading);

        var main=new Grid();
        main.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
        main.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(.54,GridUnitType.Star),MinWidth=320,MaxWidth=425});
        var art=p.On("nightCover")?null:LocalArt(previewFolder??p.Game,"xbs_splash.png",1920);
        var cover=new Border{Background=art==null?Coast.Value:new ImageBrush(art){
            Stretch=Stretch.UniformToFill,AlignmentX=AlignmentX.Center,AlignmentY=AlignmentY.Center},
            CornerRadius=new CornerRadius(14),BorderBrush=Paint(Stroke),BorderThickness=new Thickness(1)};
        RenderOptions.SetBitmapScalingMode(cover,BitmapScalingMode.HighQuality);
        var left=new Grid{Margin=new Thickness(0,0,21,0)};
        left.Children.Add(cover);
        if(art==null && p.Problems().Length>0) {
            var setup=ActionBtn(T("Set up Caldas","Configurar Caldas"),"\uE8B7",()=>Go(SetupPage));
            setup.VerticalAlignment=VerticalAlignment.Bottom;setup.HorizontalAlignment=HorizontalAlignment.Left;
            setup.Margin=new Thickness(22);left.Children.Add(setup);
        }
        main.Children.Add(left);
        var options=QuickControls();
        Grid.SetColumn(options,1);main.Children.Add(options);
        Grid.SetRow(main,1);grid.Children.Add(main);

        var facts=new Grid{Margin=new Thickness(0,18,0,0)};
        for(int i=0;i<3;i++)facts.ColumnDefinitions.Add(new ColumnDefinition());
        void Fact(int i,string glyph,string label,string value,string color,int section) {
            var text=Stack(Text(label,13,Dim),Gap(0,3),Text(value,15,Bright,true));
            text.VerticalAlignment=VerticalAlignment.Center;
            var inner=new Grid();
            inner.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(38)});
            inner.ColumnDefinitions.Add(new ColumnDefinition());
            inner.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(20)});
            var icon=IconText(glyph,20,color);
            var arrow=IconText("\uE76C",12,Dim);arrow.HorizontalAlignment=HorizontalAlignment.Right;
            Grid.SetColumn(text,1);Grid.SetColumn(arrow,2);
            inner.Children.Add(icon);inner.Children.Add(text);inner.Children.Add(arrow);
            var button=Btn(inner,()=>Go(section),PanelFill,Stroke,18);
            button.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            button.Margin=new Thickness(i==0?0:6,0,i==2?0:6,0);
            Label(button,label);button.ToolTip=value;
            Grid.SetColumn(button,i);facts.Children.Add(button);
        }
        var latest=LastSave();
        Fact(0,"\uE74E",T("Last save","Último save"),latest?.ToString("dd MMM yyyy   HH:mm")??T("No save data","Sem progresso"),Aqua,3);
        int count=p.Plugins().Count(x=>!Profile.Disabled(x));
        Fact(1,"\uECAA","Mods",!p.On("mods")?T("Disabled","Desativados"):count+" "+T("enabled","ativos"),Violet,2);
        var last=Directory.EnumerateFiles(p.Logs,"*-play.log").OrderByDescending(x=>x).FirstOrDefault();
        Fact(2,"\uE823",T("Last session","Última sessão"),last==null?T("No sessions yet","Sem sessões"):File.GetLastWriteTime(last).ToString("dd MMM yyyy   HH:mm"),Pink,5);
        Grid.SetRow(facts,2);grid.Children.Add(facts);
        return grid;
    }

    Border QuickControls() {
        var sheet=new Grid();
        for(int n=0;n<6;n++)sheet.RowDefinitions.Add(new RowDefinition());
        var link=Btn(Line(Text(T("All","Todos"),13,Aqua,true),Gap(6),IconText("\uE72A",13,Aqua)),()=>Go(1),Clear,Clear,7);
        link.Padding=new Thickness(7,5,7,5);
        Label(link,T("All graphics settings","Todos os gráficos"));
        sheet.Children.Add(Pair(Text(T("Quick settings","Ajustes rápidos"),20,Bright,true),link));
        void Field(int i,string label,string key,string list,bool picture=false) {
            var control=Choice(label,key,list,picture);
            control.Width=151;control.Height=35;control.VerticalAlignment=VerticalAlignment.Center;
            var name=Text(label,14,Dim,true);name.Margin=new Thickness(0,0,6,0);name.ToolTip=label;
            var row=new Border{Child=Pair(name,control),BorderBrush=Paint(Stroke),BorderThickness=new Thickness(0,1,0,0)};
            Grid.SetRow(row,i);sheet.Children.Add(row);
        }
        Field(1,T("Console","Consola"),"console","series-s|series-x");
        Field(2,T("Resolution","Resolução"),"resolution",Resolutions);
        Field(3,T("Upscaler","Ampliação"),"upscaler",Upscalers,true);
        Field(4,T("Quality","Qualidade"),"upscaler_mode",Scales,true);
        Field(5,T("FPS limit","Limite de FPS"),"frame_rate",Caps,true);
        var block=Box(sheet,PanelFill,14);
        block.Padding=new Thickness(19,5,19,8);
        return block;
    }

    void RuntimeRows(StackPanel group) {
        foreach(var (label,file) in new[]{
            ("Direct3D 12",@"D3D12\D3D12Core.dll"), ("SDL 3","SDL3.dll"),
            ("NVIDIA DLSS",@"dlss\nvngx_dlss.dll"), ("NVIDIA Streamline",@"streamline\sl.interposer.dll"),
            ("AMD FSR",@"fsr\amd_fidelityfx_loader_dx12.dll"), ("Intel XeSS",@"xess\libxess.dll")}) {
            bool exists=File.Exists(IOPath.Combine(p.Lib,file));
            var color=exists?Aqua:Dim;
            Row(group,label,Line(IconText(exists?"\uE73E":"\uE738",15,color),Gap(8),
                Text(exists?T("Present","Presente"):T("Not found","Em falta"),13,color,true)));
        }
    }

    void LogsPage(StackPanel body) {
        var list=Group(body,T("Latest logs","Registos recentes"));
        var files=Directory.EnumerateFiles(p.Logs,"*.log").OrderByDescending(x=>x).Take(20).ToArray();
        if(files.Length==0)Row(list,T("No logs yet","Sem registos"),IconText("\uE756",22,Dim),
            T("Your next session will appear here.","A tua próxima sessão aparecerá aqui."));
        foreach(string file in files) {
            var info=new FileInfo(file);
            var kind=file.EndsWith("-play.log")?T("Game","Jogo"):file.EndsWith("-shaders.log")?"Shaders":T("Verification","Verificação");
            var elapsed=file.EndsWith("-play.log")?PipelineStartup.QueueTime(file):null;
            var timing=elapsed.HasValue?T("   ·   Startup queue ","   ·   Fila inicial ")+(elapsed.Value/1000.0).ToString("0.0")+" s":"";
            Row(list,kind+"    "+info.LastWriteTime.ToString("dd/MM/yyyy   HH:mm")+timing,
                ActionBtn(T("View","Consultar"),"\uE8A5",()=>Open(file)),info.Name+"   ·   "+((info.Length+1023)/1024)+" KiB");
        }
    }
}

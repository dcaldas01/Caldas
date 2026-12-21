// Caldas launcher, GPL-3.0-or-later
using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using IOPath=System.IO.Path;

namespace Caldas;
internal sealed partial class Launcher {
    readonly CancellationTokenSource updateLifetime=new();
    Release? available;
    bool checking,checkedFeed,checkFailed,downloading;
    StackPanel? updatePanel;
    string Versions=>IOPath.Combine(p.Root,"versions");

    void CheckOnOpen(object sender,RoutedEventArgs e) {
        Loaded-=CheckOnOpen;
        CheckUpdates();
    }
    void UpdateRows(StackPanel group) {
        Switch(group,T("Check for updates at startup","Procurar atualizações ao abrir"),"checkUpdates",
            T("Include Caldas previews on GitHub. Downloads require your approval.",
              "Inclui pré-lançamentos do Caldas no GitHub. Só descarrega com a tua confirmação."));
        updatePanel=Stack();
        group.Children.Add(updatePanel);
        RefreshUpdatePanel();
    }
    void RefreshUpdatePanel() {
        if(current!=4||updatePanel==null)return;
        updatePanel.Children.Clear();
        var state=checking?T("Checking GitHub…","A consultar o GitHub…"):
            checkFailed?T("Could not check GitHub. Try again later.","Não foi possível consultar o GitHub. Tenta novamente mais tarde."):
            available!=null?T("A new version is available.","Está disponível uma nova versão."):
            checkedFeed?T("You have the latest version.","Tens a versão mais recente."):
            T("Check for a newer Windows build.","Procura uma nova versão para Windows.");
        var check=ActionBtn(T("Check now","Procurar agora"),"\uE72C",CheckUpdates);
        check.IsEnabled=!checking&&!downloading;
        Row(updatePanel,"Caldas "+Updates.Current,check,state);
        if(available is not { } release)return;
        var folder=IOPath.Combine(Versions,release.Folder);
        bool exists=Directory.Exists(folder);
        var notes=ActionBtn(T("Release notes","Novidades"),"\uE8A7",()=>
            Process.Start(new ProcessStartInfo(release.Link){UseShellExecute=true}));
        var get=ActionBtn(downloading?T("Downloading…","A descarregar…"):
            exists?T("Open folder","Abrir pasta"):T("Update","Atualizar"),exists?"\uE838":"\uE896",
            ()=>{if(exists)Open(folder);else GetUpdate(release);},true);
        get.IsEnabled=!downloading&&!checking;
        Row(updatePanel,"Caldas "+release.Version,Line(notes,Gap(8),get),
            exists?T("Close this window and open Caldas.exe in the new folder.","Fecha esta janela e abre Caldas.exe na nova pasta."):
            T("Installs in a separate folder. Keeps your current version.","Instala numa pasta separada e mantém a versão atual."));
    }
    async void CheckUpdates() {
        if(checking||downloading||test)return;
        checking=true;
        RefreshUpdatePanel();
        try {
            var release=await Updates.Check(Updates.Current,updateLifetime.Token);
            if(updateLifetime.IsCancellationRequested)return;
            available=release;
            checkedFeed=true;
            checkFailed=false;
            Header();
            if(release!=null&&!working)Toast(T("Caldas update available","Atualização disponível")+"   ·   "+release.Version);
        } catch(Exception) {
            checkFailed=true;
        } finally {
            checking=false;
            if(!updateLifetime.IsCancellationRequested)RefreshUpdatePanel();
        }
    }
    async void GetUpdate(Release release) {
        if(test||working||checking||downloading)return;
        if(!Ask(T("Download and verify Caldas ","Descarregar e verificar o Caldas ")+release.Version+
            T(" from GitHub? The new version will be installed separately."," do GitHub? A nova versão será instalada em separado.")))return;
        downloading=true;
        RefreshUpdatePanel();
        try {
            var folder=await Updates.Download(release,Versions,updateLifetime.Token);
            if(updateLifetime.IsCancellationRequested)return;
            if(!working) {
                MessageBox.Show(this,T("Download verified. Close this launcher and open Caldas.exe in the new folder.",
                    "Download verificado. Fecha este launcher e abre Caldas.exe na nova pasta."),"Caldas");
                Open(folder);
            }
        } catch(Exception) {
            if(!updateLifetime.IsCancellationRequested&&!working)
                MessageBox.Show(this,T("Update failed. Check your connection, disk space and the release notes.",
                    "A atualização falhou. Verifica a ligação, o espaço disponível e as notas da versão."),"Caldas",MessageBoxButton.OK,MessageBoxImage.Warning);
        } finally {
            downloading=false;
            if(!updateLifetime.IsCancellationRequested)RefreshUpdatePanel();
        }
    }
}

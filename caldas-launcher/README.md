# Caldas 0.9.4 · Windows x64

Caldas 0.9.4 launcher, HUD and runtime. Built from VODKA 0.9.0 with the Caldas overlay. Keep your cache on upgrade. The first launch refreshes affected shaders. Extract into a clean folder to avoid mixing engine and shader versions.

## English

Extract the entire Windows ZIP and keep **Caldas.exe** beside **runtime**. The launcher includes .NET Desktop. No previous port installation is required. Supply your own compatible game files on Windows x64 with an x86-64-v3 CPU and a compatible DirectX 12 GPU.

1. Close the game and any older launcher. Open **Caldas.exe**. Use **Browse** to choose the folder containing `game_scarlett_master.exe`. To reopen setup, use **System → Setup**.
2. Review the detected graphics card and optional libraries. **Install and finish** installs Direct3D 12 and SDL3 plus your selected components in your local Caldas profile. A working internet connection is needed for missing files. If Visual C++ x64 is missing, confirm the official [Microsoft installer](https://learn.microsoft.com/en-us/cpp/windows/latest-supported-vc-redist?view=msvc-170). Windows may request administrator approval.
3. Select **Verify** to check modules without starting the game. With a new cache, choose **System → Full** and **Prepare shaders** before your first session. This can take several minutes.

The optional DLSS 5 controls require compatible hardware and a separate Neural Rendering library. Setup does not install it.

Setup reuses matching local files and checks SHA-256 against the embedded catalog. Optional DLSS, Streamline, FSR and XeSS downloads depend on your choices. Frame Warp uses a separate NVIDIA component from the vodka-runtimes mirror only if selected. No MFG unlocker is installed.

- Your existing 0.9 saves, graphics settings and mods stay in place. If an earlier VODKA profile is detected, a new Caldas profile can import progress and use compatible cache files. Without it, Caldas creates its own cache and profile. Installed runtime libraries are independent. Avoid running two game or shader preparation sessions at the same time.
- **Graphics → Pipeline startup** defaults to **Adaptive**. With recorded draws and a populated pipeline cache, it requests the pipelines used in earlier sessions, including their recorded variants. Compute pipelines still load at creation. Unseen graphics pipelines may load on first use and cause a pause. Choose **Full** to restore the previous startup behavior. Explicit **On demand** preferences are preserved. **Prepare shaders** stays independent of this choice.
- **Logs** shows how long it took the initial pipeline queue to drain after a session that reached this checkpoint. The timer starts when the process launches.
- **System → Check for updates at startup** checks GitHub for newer Caldas Windows packages, including previews. **Check now** also works manually. Select **Update** and confirm to download and verify the SHA-256 digest. The new build goes in a separate folder. Close the old launcher and open **Caldas.exe** from that folder. Nothing runs automatically.
- **Saves** lets you import progress from another PC. Select a data folder, title folder or saves folder. Caldas keeps a backup before replacing progress. New mods are disabled until you enable them.
- Use the language button or **System → Language**. Change the default shortcut in **System → HUD shortcut**. F9 switches between the compact, detailed and hidden displays. The primary number is rendered FPS. Output FPS includes frame generation. Some detailed diagnostics and F10 labels are in English.
- Ctrl+1 through Ctrl+6 open the tabs. F5 refreshes the current page. Esc returns to Play.

## Português

Launcher, HUD e motor do Caldas 0.9.4. Baseado no VODKA 0.9.0 com a HUD do Caldas. Mantém a cache ao atualizar. O primeiro arranque atualiza os shaders afetados. Extrai para uma pasta nova para evitar misturar versões do motor e dos shaders.

Extrai o ZIP completo e mantém o **Caldas.exe** junto à pasta **runtime**. O launcher inclui o .NET Desktop. Não precisas de ter outro port instalado. Precisas dos teus ficheiros compatíveis do jogo, de Windows x64, de um processador x86-64-v3 e de uma placa gráfica compatível com DirectX 12.

1. Fecha o jogo e o launcher anterior. Abre o **Caldas.exe**. Clica em **EN** para mudar para português. Seleciona a pasta que contém `game_scarlett_master.exe`. Para voltar ao assistente, usa **Sistema → Configurar**.
2. Confirma a placa gráfica detetada e as bibliotecas opcionais. **Instalar e concluir** instala Direct3D 12, SDL3 e os componentes selecionados no perfil local do Caldas. Para descarregar ficheiros em falta precisas de Internet. Se faltar o Visual C++ x64, confirma o [instalador oficial da Microsoft](https://learn.microsoft.com/en-us/cpp/windows/latest-supported-vc-redist?view=msvc-170). O Windows pode pedir autorização de administrador.
3. Usa **Verificar** para testar os módulos sem iniciar o jogo. Se a cache estiver vazia, escolhe **Sistema → Completo** e usa **Preparar shaders** antes da primeira sessão. Pode demorar alguns minutos.

Os controlos opcionais de DLSS 5 requerem hardware compatível e uma biblioteca de renderização neural em separado. O assistente não instala esta biblioteca.

O assistente reutiliza ficheiros locais compatíveis e verifica os hashes SHA-256 do catálogo incluído no launcher. DLSS, Streamline, FSR e XeSS dependem das tuas escolhas. Se escolheres Frame Warp, a biblioteca opcional da NVIDIA vem do repositório vodka-runtimes. Não é instalado nenhum desbloqueador de MFG.

- Manténs os saves, gráficos e mods do perfil 0.9. Se existir um perfil do VODKA, o Caldas pode importar o progresso inicial e reutilizar a cache compatível. Sem ele, o Caldas cria o seu próprio perfil e cache. As bibliotecas ficam instaladas no Caldas. Evita jogar ou preparar shaders nas duas aplicações ao mesmo tempo.
- Em **Gráficos → Arranque das pipelines**, o modo **Adaptativo** dá prioridade às pipelines e variantes usadas em sessões anteriores. As pipelines de computação são preparadas quando o jogo as cria. Sem histórico suficiente, o arranque mantém o modo **Completo**. Algumas pipelines gráficas novas podem causar uma pausa na primeira utilização. Escolhe **Completo** para repor o comportamento anterior. Se já tinhas escolhido **A pedido**, essa preferência mantém-se. O comando **Preparar shaders** continua independente.
- Em **Registos**, a duração da fila inicial aparece no fim das sessões que concluíram essa etapa. A contagem começa quando o processo arranca.
- Em **Sistema → Procurar atualizações ao abrir**, podes desativar a consulta ao GitHub, que inclui pré-lançamentos do Caldas. **Procurar agora** permite a consulta manual. Seleciona **Atualizar** e confirma para descarregar e verificar o SHA-256. A nova versão fica numa pasta separada. Fecha o launcher antigo e abre o **Caldas.exe** da nova pasta. Nada é executado automaticamente.
- Em **Saves**, podes importar o progresso de outro PC. Escolhe a pasta de dados, a do título ou a dos saves. O Caldas guarda uma cópia antes da substituição. Os novos mods começam desativados.
- Muda de idioma no botão **EN** ou em **System → Language**. Em **Sistema → Atalho da HUD** podes alterar a tecla predefinida. O F9 alterna entre compacto, completo e desligado. O número principal indica os FPS renderizados. Os FPS com FG incluem os fotogramas gerados. Alguns diagnósticos e opções do F10 permanecem em inglês.
- Ctrl+1 a Ctrl+6 abrem os separadores. F5 atualiza a página e Esc volta a Jogar.

## Building from source

Use the Windows prerequisites in the upstream build guide, Python 3.10+ and the .NET 8 SDK. From a clean source checkout outside your user profile, run the command below. The package script checks the SHA-256 of the original [0.9.0 Windows archive](https://git.vodka.build/skuza/vodka/releases/download/v0.9.0/vodka-win64.zip) and takes only shader replacements and notices from it. Keep outputs outside the source checkout.

```powershell
python scripts/build-caldas.py --reference ../vodka-win64.zip --out ../Caldas-0.9.4
```

Run `Caldas.exe --selftest` from a separate extracted test copy to check the UI and profile handling with fixtures. The test writes a check folder beside the launcher. Keep local test output out of distribution archives.

Use `--selftest-setup` in an isolated test copy to download and verify all library packs with a fresh profile. The test creates a dummy game file and never starts the game. See LICENSE and the included third-party notices.

# Caldas 0.9.2 · Windows x64

Launcher 0.9.2 with the unchanged Caldas 0.9.0 runtime and HUD. Based on VODKA 0.8.1.

## English

Extract the entire Windows ZIP and open **Caldas.exe** beside **runtime**. This build requires a CPU with x86-64-v3 support, .NET 8 Desktop Runtime x64, your own game files and the runtime libraries used by VODKA 0.8.1. The cover comes from your installation.

- Close the game before first launch. Caldas creates its own 0.9 profile, reads the configured VODKA folders, copies available saves, storage and picture settings, and imports supported launch options. This launcher keeps your existing 0.9 profile. There is no automatic two-way sync.
- **System → Shader preparation** shows the active cache folder. Caldas reads the VODKA cache location at startup for play, verification and shader preparation. If no suitable local folder is found, the previous Caldas cache remains available as a fallback. Compatible files are reused. The first launch may still rebuild the pipeline list or compile missing entries. Run only one game or shader preparation session at a time.
- **Graphics → Pipeline startup** defaults to **Adaptive**. With recorded draws and a populated pipeline cache, it requests the pipelines used in earlier sessions, including their recorded variants. Compute pipelines still load at creation. Unseen graphics pipelines may load on first use and cause a pause. Choose **Full** to restore the previous startup behavior. Explicit **On demand** preferences are preserved. **Prepare shaders** stays independent of this choice.
- **Logs** shows how long it took the initial pipeline queue to drain after a session that reached this checkpoint. The timer starts when the process launches.
- **System → Check for updates at startup** checks GitHub for newer Caldas Windows packages, including previews. **Check now** also works manually. Select **Update** and confirm to download and verify the SHA-256 digest. The new build goes in a separate folder. Close the old launcher and open **Caldas.exe** from that folder. Nothing runs automatically.
- **Saves** lets you import progress from another PC. Select a data folder, title folder or saves folder. Caldas keeps a backup before replacing progress. New mods are disabled until you enable them.
- Use the language button or **System → Language**. F9 switches between the compact, detailed and hidden displays. The primary number is rendered FPS. Output FPS includes frame generation. Some detailed diagnostics and F10 labels are in English.
- Ctrl+1 through Ctrl+6 open the tabs. F5 refreshes the current page. Esc returns to Play.

## Português

Launcher 0.9.2 com o motor e a HUD do Caldas 0.9.0. Baseado no VODKA 0.8.1.

Extrai o ZIP completo e abre **Caldas.exe** junto à pasta **runtime**. Precisas de um processador compatível com x86-64-v3, .NET 8 Desktop Runtime x64, dos teus ficheiros do jogo e das bibliotecas usadas pelo VODKA 0.8.1. A capa vem da tua instalação.

- Fecha o jogo antes do primeiro arranque. O Caldas cria um perfil próprio para a série 0.9. Copia os saves disponíveis, os dados de armazenamento e as definições gráficas do VODKA. Importa também as opções de arranque compatíveis. O launcher mantém o teu perfil 0.9. Os saves não são sincronizados automaticamente.
- Em **Sistema → Preparação de shaders**, confirma a pasta de cache. Ao abrir, o Caldas lê a localização da cache do VODKA e usa-a para jogar, verificar e preparar shaders. Se não encontrar uma pasta local adequada, usa a cache anterior do Caldas. Os ficheiros compatíveis são reutilizados. O primeiro arranque ainda pode reconstruir a lista de pipelines ou compilar entradas em falta. Evita jogar ou preparar shaders nas duas aplicações ao mesmo tempo.
- Em **Gráficos → Arranque das pipelines**, o modo **Adaptativo** dá prioridade às pipelines e variantes usadas em sessões anteriores. As pipelines de computação são preparadas quando o jogo as cria. Sem histórico suficiente, o arranque mantém o modo **Completo**. Algumas pipelines gráficas novas podem causar uma pausa na primeira utilização. Escolhe **Completo** para repor o comportamento anterior. Se já tinhas escolhido **A pedido**, essa preferência mantém-se. O comando **Preparar shaders** continua independente.
- Em **Registos**, a duração da fila inicial aparece no fim das sessões que concluíram essa etapa. A contagem começa quando o processo arranca.
- Em **Sistema → Procurar atualizações ao abrir**, podes desativar a consulta ao GitHub, que inclui pré-lançamentos do Caldas. **Procurar agora** permite a consulta manual. Seleciona **Atualizar** e confirma para descarregar e verificar o SHA-256. A nova versão fica numa pasta separada. Fecha o launcher antigo e abre o **Caldas.exe** da nova pasta. Nada é executado automaticamente.
- Em **Saves**, podes importar o progresso de outro PC. Escolhe a pasta de dados, a do título ou a dos saves. O Caldas guarda uma cópia antes da substituição. Os novos mods começam desativados.
- Muda de idioma no botão **EN** ou em **System → Language**. O F9 alterna entre compacto, completo e desligado. O número principal indica os FPS renderizados. Os FPS com FG incluem os fotogramas gerados. Alguns diagnósticos e opções do F10 permanecem em inglês.
- Ctrl+1 a Ctrl+6 abrem os separadores. F5 atualiza a página e Esc volta a Jogar.

## Building from source

Use the Windows prerequisites in the upstream build guide, Python 3.10+ and the .NET 8 SDK. From a clean source checkout outside your user profile, run the command below. The package script checks the SHA-256 of the original [0.8.1 Windows archive](https://github.com/skuza-oss/vodka/releases/download/v0.8.1/vodka-win64.zip) and takes only shader replacements and notices from it. Keep outputs outside the source checkout.

```powershell
python scripts/build-caldas.py --reference ../vodka-win64.zip --out ../Caldas-0.9.2
```

Run `Caldas.exe --selftest` from a separate extracted test copy to check the UI and profile handling with fixtures. The test writes a check folder beside the launcher. Keep local test output out of distribution archives.

The source changes are limited to the launcher, HUD and packaging tools. See LICENSE and the included third-party notices.

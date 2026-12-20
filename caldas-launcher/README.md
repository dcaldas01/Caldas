# Caldas 0.9.0 · Windows x64

Based on VODKA 0.8.1. Local test build.

## English

Extract the entire Windows ZIP and open **Caldas.exe** beside **runtime**. This build requires a CPU with x86-64-v3 support, .NET 8 Desktop Runtime x64, your own game files and the runtime libraries used by VODKA 0.8.1. The cover comes from your installation.

- Close the game before first launch. Caldas creates its own 0.9 profile, reads the configured VODKA folders, copies available saves, storage and picture settings, and imports supported launch options. Earlier Caldas profiles stay separate. There is no automatic two-way sync.
- From **System**, check the game and library folders. **Verify** checks the modules without starting the game. Select **Full** under shader preparation and click **Prepare shaders**. The first run uses a separate, empty cache. A 100% counter can still be followed by final checks.
- **Saves** lets you import progress from another PC. Select a data folder, title folder or saves folder. Caldas keeps a backup before replacing progress. New mods are disabled until you enable them.
- Use the language button or **System → Language**. F9 switches between the compact, detailed and hidden displays. The primary number is rendered FPS. Output FPS includes frame generation. Some detailed diagnostics and F10 labels are in English.
- Ctrl+1 through Ctrl+6 open the tabs. F5 refreshes the current page. Esc returns to Play.

## Português

Baseado no VODKA 0.8.1. Versão local para testes.

Extrai o ZIP completo e abre **Caldas.exe** junto à pasta **runtime**. Precisas de um processador compatível com x86-64-v3, .NET 8 Desktop Runtime x64, dos teus ficheiros do jogo e das bibliotecas usadas pelo VODKA 0.8.1. A capa vem da tua instalação.

- Fecha o jogo antes do primeiro arranque. O Caldas cria um perfil próprio para a série 0.9. Copia os saves disponíveis, os dados de armazenamento e as definições gráficas do VODKA. Importa também as opções de arranque compatíveis. Os perfis antigos ficam separados e não há sincronização automática.
- Em **Sistema**, confirma as pastas do jogo e das bibliotecas. **Verificar** testa os módulos sem iniciar o jogo. Seleciona o modo **Completo** e usa **Preparar shaders**. A primeira preparação pode demorar porque a cache começa vazia. Depois dos 100% ainda podem decorrer verificações finais.
- Em **Saves**, podes importar o progresso de outro PC. Escolhe a pasta de dados, a do título ou a dos saves. O Caldas guarda uma cópia antes da substituição. Os novos mods começam desativados.
- Muda de idioma no botão **EN** ou em **System → Language**. O F9 alterna entre compacto, completo e desligado. O número principal indica os FPS renderizados. Os FPS com FG incluem os fotogramas gerados. Alguns diagnósticos e opções do F10 permanecem em inglês.
- Ctrl+1 a Ctrl+6 abrem os separadores. F5 atualiza a página e Esc volta a Jogar.

## Building from source

Use the Windows prerequisites in the upstream build guide, Python 3.10+ and the .NET 8 SDK. From a clean source checkout outside your user profile, run the command below. The package script checks the SHA-256 of the original [0.8.1 Windows archive](https://github.com/skuza-oss/vodka/releases/download/v0.8.1/vodka-win64.zip) and takes only shader replacements and notices from it. Keep outputs outside the source checkout.

```powershell
python scripts/build-caldas.py --reference ../vodka-win64.zip --out ../Caldas-0.9.0
```

Run `Caldas.exe --selftest` from a separate extracted test copy to check the UI and profile handling with fixtures. The test writes a check folder beside the launcher. Keep local test output out of distribution archives.

The source changes are limited to the launcher, HUD and packaging tools. See LICENSE and the included third-party notices.

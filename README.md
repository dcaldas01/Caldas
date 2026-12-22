# Caldas 0.9.4 · Windows x64

**[Download Caldas 0.9.4 for Windows x64](https://github.com/dcaldas01/Caldas/releases/download/v0.9.4/Caldas-0.9.4-win64.zip)** · [Setup / Instalação](https://github.com/dcaldas01/Caldas/blob/v0.9.4/caldas-launcher/README.md) · [Source / Código](https://github.com/dcaldas01/Caldas/tree/v0.9.4)

## English

Caldas 0.9.4 updates the runtime to [VODKA 0.9.0](https://git.vodka.build/skuza/vodka/releases/tag/v0.9.0) and keeps the Caldas launcher, HUD and adaptive pipeline startup.

- Smooth frame pacing is on by default. This build includes changes to texture streaming while driving, VRAM cleanup, Reflex, frame generation and lighting.
- Graphics now offers 24 resolutions, texture sharpness, 16× anisotropic filtering, full-detail reflections, a colour filter and optional DLSS 5 controls. Neural Rendering requires a separate compatible library and stays off by default.
- F9 cycles the Caldas HUD. Change the shortcut in **System**. F10 opens live settings. The launcher checks the engine and shader set before starting.

**Upgrading from 0.9.3** — Close the game and use **System → Check now → Update**, or extract the full ZIP into a new folder. Open **Caldas.exe** there. Keep your cache. The first launch refreshes affected shaders and may take longer, especially on NVIDIA. Your Caldas 0.9 saves, mods and preferences stay in your profile.

**First installation** — Supply your own compatible game files and follow the setup wizard. Missing libraries require internet access. No other port installation is required.

This build uses full link-time optimization. The upstream profiling data was unavailable. In-game performance and visual quality have not been benchmarked for this build.

## Português

O Caldas 0.9.4 integra o motor do [VODKA 0.9.0](https://git.vodka.build/skuza/vodka/releases/tag/v0.9.0) e mantém o launcher, a HUD e o arranque adaptativo das pipelines do Caldas.

- O ritmo uniforme de fotogramas vem ativo por predefinição. Há alterações no carregamento de texturas durante a condução, na libertação de VRAM, no Reflex, na geração de fotogramas e na iluminação.
- Em **Gráficos** tens 24 resoluções, nitidez das texturas, filtragem anisotrópica 16×, reflexos com detalhe máximo, filtro de cor e controlos opcionais de DLSS 5. A renderização neural requer uma biblioteca compatível em separado e vem desligada.
- O F9 alterna entre os modos da HUD do Caldas. Podes mudar o atalho em **Sistema**. O F10 abre as opções durante o jogo. O launcher verifica o motor e o conjunto de shaders antes do arranque.

**Atualizar da 0.9.3** — Fecha o jogo e usa **Sistema → Procurar agora → Atualizar** ou extrai o ZIP completo para uma pasta nova. Abre o **Caldas.exe** dessa pasta. Mantém a cache. O primeiro arranque atualiza os shaders afetados e pode demorar mais, sobretudo em placas NVIDIA. Os saves, mods e preferências continuam no perfil 0.9 do Caldas.

**Primeira instalação** — Escolhe os teus ficheiros compatíveis do jogo e segue o assistente. Precisas de Internet para obter as bibliotecas em falta. Podes instalar diretamente o Caldas.

Esta compilação usa otimização completa na ligação do código. Os dados de perfil da compilação original não estavam disponíveis. O desempenho e a qualidade visual desta versão ainda não foram medidos em jogo.

Windows x64 · x86-64-v3 · DirectX 12 · GPL-3.0-or-later

## Credits and source

Caldas builds on [VODKA 0.9.0](https://git.vodka.build/skuza/vodka/src/tag/v0.9.0) by skuza and contributors. See the [upstream changelog](CHANGELOG.md), [documentation](UPSTREAM.md), [license](LICENSE) and [build instructions](caldas-launcher/README.md). The Windows ZIP includes only the Caldas launcher, runtime, shader replacements and notices. No game files are included.

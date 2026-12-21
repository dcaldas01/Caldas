# Caldas 0.9.2 · Windows x64

**[Download Caldas 0.9.2 for Windows x64](https://github.com/dcaldas01/Caldas/releases/download/v0.9.2/Caldas-0.9.2-win64.zip)** · [Setup / Instalação](https://github.com/dcaldas01/Caldas/blob/v0.9.2/caldas-launcher/README.md) · [Source / Código](https://github.com/dcaldas01/Caldas/tree/v0.9.2)

## English

**Adaptive pipeline startup** uses the shared cache to prioritize graphics pipelines and variants drawn in previous sessions. Compute pipelines still load at creation. When memory permits, the runtime also prepares a limited set of related and cutscene pipelines.

- **Graphics → Pipeline startup** defaults to **Adaptive**. Without enough usable history, it falls back to **Full**. Existing **On demand** preferences are preserved.
- **Logs** now shows the elapsed time from process launch until the initial pipeline queue finishes, once the session ends.
- Existing graphics settings, shader files, saves and cache stay in place. There is no need to clear your cache. The runtime and HUD remain at 0.9.0.

A first visit to a new area may cause a brief pause. Choose **Full** to restore the previous preload behavior. Offline tests verified pipeline selection and unchanged graphics settings. In-game startup times have not been benchmarked for this release.

From 0.9.1, open **System → Check now → Update**. Alternatively, extract the full ZIP to a new folder. Close the previous launcher before opening the new **Caldas.exe**.

## Português

O **arranque adaptativo** usa a cache partilhada para dar prioridade às pipelines gráficas e variantes usadas em sessões anteriores. As pipelines de computação continuam a ser preparadas quando o jogo as cria. Quando há memória disponível, o motor também prepara um conjunto limitado de pipelines relacionadas e de cinemáticas.

- Em **Gráficos → Arranque das pipelines**, o modo predefinido é **Adaptativo**. Sem histórico suficiente, o Caldas usa o modo **Completo**. Quem já tinha escolhido **A pedido** mantém essa preferência.
- Em **Registos**, no fim de cada sessão que concluiu a fila inicial, podes consultar quanto tempo passou desde o arranque até a fila terminar.
- Manténs as definições gráficas, os shaders, os saves e a cache. Não precisas de limpar a cache. O motor e a HUD continuam na versão 0.9.0.

Podes sentir uma pausa breve ao visitar uma zona nova. Escolhe **Completo** para repor o pré-carregamento anterior. Os testes sem abrir o jogo confirmaram a seleção das pipelines e a preservação das definições gráficas. O tempo de arranque em jogo ainda não foi medido nesta versão.

Na 0.9.1, abre **Sistema → Procurar agora → Atualizar**. Também podes extrair o ZIP completo para uma pasta nova. Fecha o launcher anterior antes de abrir o novo **Caldas.exe**.

Windows x64 · x86-64-v3 · .NET 8 Desktop Runtime x64 · GPL-3.0-or-later

## Credits and source

Caldas uses [VODKA 0.8.1](https://github.com/skuza-oss/vodka/tree/v0.8.1) by skuza and contributors. See the [upstream documentation](UPSTREAM.md), [license](LICENSE) and [build instructions](caldas-launcher/README.md). Game files and third-party runtime libraries are supplied by the player.

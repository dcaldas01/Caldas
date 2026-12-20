//! Caldas HUD presentation only. The runtime supplies all counters and progress.
use crate::{Canvas, Rect, Rgb, Theme};
use std::sync::OnceLock;

pub const VERSION: &str = "0.9.0";
pub fn pt() -> bool {
    static PT: OnceLock<bool> = OnceLock::new();
    *PT.get_or_init(|| std::env::var("CALDAS_LANGUAGE").as_deref() == Ok("pt"))
}

pub fn label(en: &str) -> &str {
    if !pt() {
        return en;
    }
    match en {
        "Compiling shaders" => "A compilar shaders",
        "Preparing shaders" => "A preparar shaders",
        "Loading shaders from the cache" => "A carregar shaders da cache",
        "Checking the shader cache" => "A verificar a cache de shaders",
        "Compiling missing shaders" => "A compilar os shaders em falta",
        "Finishing up" => "A concluir",
        "Whole PC" => "PC inteiro",
        "Busiest thread" => "Thread máx.",
        "Frame time" => "Tempo por frame",
        "Real frame time" => "Frame real",
        "Copied per frame" => "Cópia por frame",
        "Windows budget" => "Limite do Windows",
        "Shared memory" => "Memória partilhada",
        "Longest, last minute" => "Pior em 60 s",
        "Output FPS" => "FPS c/ FG",
        _ => en,
    }
}

pub fn stripe(canvas: &mut Canvas, theme: &Theme, rect: Rect) {
    // All coordinates derive from the same rectangle, including at fractional scales.
    if rect.width <= 0.0 { return; }
    let violet = Rgb::hex(0xad83ff);
    for i in 0..32 {
        let t = i as f32 / 31.0;
        let colour = if t < 0.5 {
            theme.accent.mix(violet, 2.0 * t)
        } else {
            violet.mix(theme.ok, 2.0 * t - 1.0)
        };
        let x = rect.x + rect.width * i as f32 / 32.0;
        let end = rect.x + rect.width * (i + 1) as f32 / 32.0;
        canvas.fill(Rect::new(x, rect.y, end - x, rect.height), colour);
    }
}

//! Caldas's look: every colour the engine's own panels are drawn
//! with, in one place. Grounds near black with a little green in them, white
//! and grey text, the Caldas mark's pink for what is chosen and what is live,
//! amber for what waits, red only for what is wrong.
//!
//! Colours are display (sRGB) values.

/// An sRGB colour.
pub type Rgb = [u8; 3];

// --- Grounds ----------------------------------------------------------------

/// A panel's ground.
pub const GROUND: Rgb = [0x11, 0x0E, 0x21];
/// The header, the side bar and the footer: darker than the ground.
pub const EDGE: Rgb = [0x09, 0x09, 0x1A];
/// What is selected, and the strip that describes it.
pub const LIFT: Rgb = [0x28, 0x1C, 0x3F];
/// Hairlines between rows and sections.
pub const LINE: Rgb = [0x44, 0x35, 0x58];
/// The empty part of a bar, and a keycap's ground.
pub const TRACK: Rgb = [0x30, 0x23, 0x45];
/// The outline of what can be switched or pressed.
pub const RIM: Rgb = [0x88, 0x79, 0xA6];

/// A question over a panel: as dark as the ground, and opaque.
pub const SOLID: Rgb = [0x17, 0x10, 0x2A];
/// Text on the brand's green.
pub const INK: Rgb = [0x11, 0x09, 0x1E];

/// Whether `c` is a ground: what a translucent panel lets the game through.
/// Text, marks and figures stay opaque over it.
pub fn is_ground(c: Rgb) -> bool {
    [GROUND, EDGE, LIFT, TRACK].contains(&c)
}

// --- The brand --------------------------------------------------------------

/// The Caldas mark's pink (#FF81C6): bars, marks, the active item.
pub const GREEN: Rgb = [0xFF, 0x81, 0xC6];
/// A lighter one: the value being changed, what is prepared.
pub const BRIGHT: Rgb = [0x5C, 0xFF, 0xF0];
/// A darker one, beside the logo's where two are to be told apart.
pub const DEEP: Rgb = [0xB6, 0x8C, 0xFF];

// --- Text -------------------------------------------------------------------

pub const WHITE: Rgb = [0xFF, 0xF9, 0xFF];
pub const TEXT: Rgb = [0xE4, 0xDB, 0xF9];
pub const DIM: Rgb = [0xB4, 0xA8, 0xCE];

// --- Status -----------------------------------------------------------------

/// Waits for a restart, or is near its limit.
pub const AMBER: Rgb = [0xFF, 0xCA, 0x7A];
/// Wrong, or over its limit.
pub const RED: Rgb = [0xFF, 0x77, 0x8A];

// --- The memory bar's pools (F9) --------------------------------------------

pub const POOL_STREAMED: Rgb = GREEN;
pub const POOL_TEXTURES: Rgb = [0xB6, 0x8C, 0xFF];
pub const POOL_COPIES: Rgb = [0x67, 0x9F, 0xFF];
pub const POOL_FED_HEAP: Rgb = [0xFF, 0xE7, 0xFB];
pub const POOL_GEOMETRY: Rgb = [0x99, 0xD7, 0xFF];
pub const POOL_RAY_TRACING: Rgb = AMBER;
pub const POOL_BIND: Rgb = [0x32, 0xCB, 0xCD];
pub const POOL_FRAME_GEN: Rgb = [0x66, 0xED, 0xCC];
pub const POOL_SHARPEN: Rgb = [0xFF, 0xBC, 0xDE];
pub const POOL_UPLOAD: Rgb = [0x83, 0x7E, 0xDA];
pub const POOL_READ_BACK: Rgb = [0xFA, 0x9E, 0x98];
pub const POOL_DIAGNOSTICS: Rgb = [0xB7, 0xA7, 0xCD];
pub const POOL_ALIAS: Rgb = [0x86, 0xCA, 0xCB];
pub const POOL_FREE: Rgb = [0x54, 0x45, 0x65];
pub const POOL_OTHER: Rgb = [0x6E, 0x5B, 0x88];
pub const POOL_SMALLER: Rgb = DIM;

#[cfg(test)]
mod tests {
    use super::*;

    /// The relative luminance of `c` (WCAG 2.x).
    fn luminance(c: Rgb) -> f32 {
        let lin = |v: u8| {
            let c = f32::from(v) / 255.0;
            if c <= 0.040_45 { c / 12.92 } else { ((c + 0.055) / 1.055).powf(2.4) }
        };
        0.2126 * lin(c[0]) + 0.7152 * lin(c[1]) + 0.0722 * lin(c[2])
    }

    /// The WCAG contrast ratio of `a` on `b`.
    fn contrast(a: Rgb, b: Rgb) -> f32 {
        let (la, lb) = (luminance(a), luminance(b));
        let (hi, lo) = if la > lb { (la, lb) } else { (lb, la) };
        (hi + 0.05) / (lo + 0.05)
    }

    #[test]
    fn the_greens_are_the_brands() {
        let (r, g, b) = (suspect_ingame_ui::logo::INK.r, suspect_ingame_ui::logo::INK.g, suspect_ingame_ui::logo::INK.b);
        assert_eq!(GREEN, [r, g, b], "the logo's");
        assert!(luminance(DEEP) < luminance(GREEN) && luminance(GREEN) < luminance(BRIGHT));
    }

    /// Every text colour stays readable (WCAG 2.2 AA, 4.5:1) on every ground
    /// it is drawn on.
    #[test]
    fn should_keep_aa_contrast_when_text_sits_on_any_ground() {
        for ground in [GROUND, EDGE, LIFT, TRACK] {
            for (name, text) in [
                ("white", WHITE),
                ("text", TEXT),
                ("dim", DIM),
                ("green", GREEN),
                ("bright", BRIGHT),
                ("deep", DEEP),
                ("amber", AMBER),
                ("red", RED),
            ] {
                let ratio = contrast(text, ground);
                assert!(ratio >= 4.5, "{name} on {ground:?}: {ratio:.2}");
            }
        }
    }

    /// The words on a green field, the chosen value and the main button.
    #[test]
    fn ink_reads_on_the_green() {
        assert!(contrast(INK, GREEN) >= 7.0, "{:.2}", contrast(INK, GREEN));
    }

    /// A control is told from its ground without its colour (WCAG 2.2, 1.4.11: 3:1).
    #[test]
    fn the_outline_of_a_control_stands_out_of_the_ground() {
        assert!(contrast(RIM, GROUND) >= 3.0, "{:.2}", contrast(RIM, GROUND));
    }

    #[test]
    fn should_keep_hairlines_quiet_but_visible_when_on_the_ground() {
        let ratio = contrast(LINE, GROUND);
        assert!((1.4..3.0).contains(&ratio), "{ratio:.2}");
    }
}

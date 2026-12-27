//! Caldas C. Both rasterizers use the same contours as the launcher.
use suspect_ui::primitives::Rect;
use suspect_ui::theme::Rgba;
use suspect_ui::views::Painter;

pub const INK: Rgba = Rgba::hex(0xFF81C6);
pub const WIDE: f32 = 61.0;
pub const HIGH: f32 = 44.0;

const OUTER: [(f32, f32); 10] = [
    (0.0, 27.0), (24.0, 0.0), (61.0, 0.0), (51.0, 11.0), (29.0, 11.0),
    (14.0, 27.0), (17.0, 33.0), (49.0, 33.0), (39.0, 44.0), (9.0, 44.0),
];
const BAR: [(f32, f32); 4] = [(29.0, 17.0), (49.0, 17.0), (40.0, 27.0), (20.0, 27.0)];
pub const OUTLINES: [&[(f32, f32)]; 2] = [&OUTER, &BAR];

/// The most pixels a row may have.
const MOST: usize = 640;
/// The lines each pixel row is measured on, and the steps its edges fade in.
const LINES: usize = 4;
const STEPS: f32 = 16.0;

/// Adds the part of each pixel that `from..to` covers, times `share`.
fn cover(row: &mut [f32; MOST], from: f32, to: f32, share: f32) {
    let (from, to) = (from.clamp(0.0, MOST as f32), to.clamp(0.0, MOST as f32));
    let mut x = from;
    while x < to {
        let pixel = x as usize;
        let end = to.min((pixel + 1) as f32);
        if let Some(c) = row.get_mut(pixel) {
            *c += (end - x) * share;
        }
        x = end;
    }
}

/// The spans of the line `y` inside an outline, in the drawing's units.
fn spans(outline: &[(f32, f32)], y: f32, mut span: impl FnMut(f32, f32)) {
    let mut at = [0.0f32; 8];
    let mut n = 0;
    for (i, &(x0, y0)) in outline.iter().enumerate() {
        let (x1, y1) = outline[(i + 1) % outline.len()];
        if (y0 <= y) != (y1 <= y) && n < at.len() {
            at[n] = x0 + (y - y0) / (y1 - y0) * (x1 - x0);
            n += 1;
        }
    }
    at[..n].sort_unstable_by(f32::total_cmp);
    for pair in at[..n].chunks_exact(2) {
        span(pair[0], pair[1]);
    }
}

/// The logo `high` tall, its left top corner at `x`, `y`.
pub fn paint(p: &mut Painter, x: f32, y: f32, high: f32, color: Rgba) {
    let s = p.s;
    let (left, top) = ((x * s).round(), (y * s).round());
    let scale = (high * s / HIGH).min(MOST as f32 / WIDE);
    if scale <= 0.0 {
        return;
    }
    let step = STEPS as u8;
    for line in 0..(HIGH * scale).ceil() as usize {
        let mut row = [0.0f32; MOST];
        for k in 0..LINES {
            let y = (line as f32 + (k as f32 + 0.5) / LINES as f32) / scale;
            for outline in OUTLINES {
                spans(outline, y, |a, b| cover(&mut row, a * scale, b * scale, 1.0 / LINES as f32));
            }
        }
        let color = if color == INK {
            let t = (line as f32 + 0.5) / (HIGH * scale);
            let violet = Rgba::hex(0xB48AFF);
            if t < 0.5 { color.mix_srgb(violet, 2.0 * t) }
            else { violet.mix_srgb(Rgba::hex(0x53F5E5), 2.0 * t - 1.0) }
        } else { color };
        let level = |x: usize| row.get(x).map_or(0, |c| (c * STEPS).round().min(STEPS) as u8);
        let mut start = 0;
        while start < MOST {
            let l = level(start);
            let mut end = start + 1;
            while end < MOST && level(end) == l {
                end += 1;
            }
            if l > 0 {
                let alpha = (u16::from(color.a) * u16::from(l) / u16::from(step)) as u8;
                let r = Rect::new((left + start as f32) / s, (top + line as f32) / s, (end - start) as f32 / s, 1.0 / s);
                p.rect(r, color.with_alpha(alpha), 0.0);
            }
            start = end;
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    fn area(outline: &[(f32, f32)]) -> f32 {
        let twice: f32 = (0..outline.len())
            .map(|i| {
                let ((x0, y0), (x1, y1)) = (outline[i], outline[(i + 1) % outline.len()]);
                x0 * y1 - x1 * y0
            })
            .sum();
        twice.abs() * 0.5
    }

    #[test]
    fn the_rows_cover_the_area_of_the_outline() {
        for outline in OUTLINES {
            let (scale, mut sum) = (2.0, 0.0);
            for line in 0..(HIGH * scale).ceil() as usize {
                let mut row = [0.0f32; MOST];
                for k in 0..LINES {
                    let y = (line as f32 + (k as f32 + 0.5) / LINES as f32) / scale;
                    spans(outline, y, |a, b| cover(&mut row, a * scale, b * scale, 1.0 / LINES as f32));
                }
                assert!(row.iter().all(|&c| c <= 1.001));
                sum += row.iter().sum::<f32>() / (scale * scale);
            }
            assert!((sum - area(outline)).abs() < area(outline) * 0.01, "{sum} for {}", area(outline));
        }
    }

    #[test]
    fn the_outlines_stay_inside_the_drawing() {
        for &(x, y) in OUTLINES.into_iter().flatten() {
            assert!((0.0..=WIDE).contains(&x) && (0.0..=HIGH).contains(&y), "{x}, {y}");
        }
    }
}

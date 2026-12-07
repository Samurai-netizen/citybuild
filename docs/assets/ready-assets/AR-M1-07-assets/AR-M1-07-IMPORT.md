# AR-M1-07 import notes

Copy the files under `client/` into the matching project paths. Add the entries in
`docs/assets/LICENSES.md` to the project’s asset license record. Keep the SIL OFL
notice with the display font.

The skin PNGs are RGBA sources at 2× for the 1080 px target. Use the slice
values below in **source pixels**. The ribbon uses horizontal slicing and
the wax seal uses its full image. The selected tab has a flat bottom edge
intended to meet the panel beneath it.

| Sprite | Source size | Left | Top | Right | Bottom |
|---|---|---:|---:|---:|---:|
| `skin_panel_parchment` | 352 × 180 | 48 | 48 | 48 | 48 |
| `skin_panel_wood` | 288 × 112 | 40 | 40 | 40 | 40 |
| `skin_card` | 248 × 144 | 32 | 32 | 32 | 32 |
| `skin_button_go` | 224 × 84 | 32 | 32 | 32 | 32 |
| `skin_button_plain` | 224 × 84 | 32 | 32 | 32 | 32 |
| `skin_button_stop` | 224 × 84 | 32 | 32 | 32 | 32 |
| `skin_button_off` | 224 × 84 | 32 | 32 | 32 | 32 |
| `skin_tab_on` | 152 × 62 | 24 | 24 | 24 | 24 |
| `skin_tab_off` | 152 × 62 | 24 | 24 | 24 | 24 |
| `skin_chip` | 168 × 52 | 20 | 20 | 20 | 20 |
| `skin_bar_frame` | 216 × 38 | 16 | 16 | 16 | 16 |
| `skin_bar_fill` | 132 × 30 | 12 | 12 | 12 | 12 |
| `skin_ribbon` | 306 × 86 | 64 | 0 | 64 | 0 |
| `skin_seal` | 128 × 128 | — | — | — | — |
| `skin_toast` | 288 × 78 | 32 | 32 | 32 | 32 |

All 12 glyphs are 128 × 128 with a single cream colour (`#FFF6E3`) and alpha edges.
The project may tint them.

`font_display.ttf` is Pogost Display Bold in one weight. Coverage includes printable
ASCII, Latin-1 Supplement, Latin Extended-A, Cyrillic and Cyrillic Supplement.
The font supplies tabular figures and the ruble sign for HUD counters.

The files were validated locally. The settings preview is a mockup.

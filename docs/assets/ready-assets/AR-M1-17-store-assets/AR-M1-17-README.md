# AR-M1-17 · Pogost store graphics

The five PNGs use the asset IDs and repository paths from AR-M1-17. The town and Town Hall artwork take their visual direction from `art/previews/town.jpg` and the project style guide.

| Asset | Dimensions | Use |
| --- | ---: | --- |
| `art/store/app_icon.png` | 512 × 512 | Opaque sRGB icon with a Town Hall on a warm background. Use the same icon in the RuStore listing and the installed app. |
| `art/store/feature_graphic.png` | 1920 × 1080 | Opaque sRGB promotional artwork. The open meadow at the upper left accommodates either wordmark. |
| `art/store/logo_ru.png` | 1600 × 460 | Transparent gold «Погост» wordmark. |
| `art/store/logo_en.png` | 1600 × 460 | Transparent gold “Pogost” wordmark. |
| `art/store/shot_frame.png` | 1080 × 1920 | Transparent portrait screenshot overlay with a blank parchment caption band. |

The standard mobile listing guide documents icons, screenshots and video. The feature graphic is a 16:9 promotional master sized for reuse. For a logo treatment, place either wordmark at about 720 × 207 px with its top-left corner at (36, 96). [RuStore publication guide](https://www.rustore.ru/help/developers/publishing-and-verifying-apps/app-publication)

## Compose phone screenshots

Use the frame as an overlay. Place the complete 9:16 gameplay capture beneath it, in the **936 × 1664 px** opening starting at **(72, 220)**. The blank band is centered at (540, 123). Keep captions inside a width of 808 px and use the project’s dark ink colour `#3A2A1A`. Export the composited screenshot as an opaque 1080 × 1920 PNG or JPG under 3 MB. The listing needs at least three screenshots per device type that you supply. Show real gameplay and the current interface in each capture. [RuStore media requirements](https://www.rustore.ru/help/developers/publishing-and-verifying-apps/requirement-apps)

## Asset credits

Merge the five rows in [LICENSES.ar-m1-17.md](docs/assets/LICENSES.ar-m1-17.md) into the project’s `docs/assets/LICENSES.md`.

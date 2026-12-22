# Star Atlas

Open **Star atlas** on the home screen. Journey opens at the current five-level group. Zodiac filters the twelve traditional signs. A–Z lists all 88 constellations, including Ophiuchus. Each card opens a chart, with navigation through the chosen list. The gold circle identifies the star named beneath the chart. The question mark opens the in-game map key and data credits.

[Journey](Previews/Atlas.png) · [Zodiac](Previews/Zodiac.png) · [Vega in Lyra](Previews/Lyra.png) · [Aldebaran in Taurus](Previews/Taurus.png)

## How to read a figure

The [International Astronomical Union](https://www.iau.org/IAU/Astronomy-FAQs/Constellations.aspx) recognizes 88 constellations and defines their boundaries. The connecting lines in the game are conventional visual guides. The zodiac symbols are original vector drawings of the twelve [traditional signs](https://unicode.org/emoji/charts/emoji-list.html). A sign and a constellation with a corresponding name need not occupy the same area of sky.

The maps use J2000 positions. Each figure is centred on the mean direction of its plotted stars. A stereographic projection puts north at the top and east to the left at the centre. Both axes use the same scale within each map. Different figures have different scales. They are independent of device location, season and time of day.

Right ascension is displayed in decimal hours and declination in degrees. HIP refers to the Hipparcos catalogue number. Star sizes approximate relative brightness using the available magnitudes. Three line vertices without matching entries in the magnitude-limited star file are drawn at the smallest size. The highlighted star is a named star when available, otherwise a catalogue entry. The display uses the name in the input data, which may be a traditional or informal name.

The five progress marks represent five campaign wins. The figures retain their actual plotted star counts. Each completion fills the same share of the figure. The collection stops at 88 distinct figures, with subsequent campaign levels continuing to cycle through them.

## Data and attribution

Coordinates, line figures, labels, star identifiers and magnitudes come from [Olaf Frohn's d3-celestial](https://github.com/ofrohn/d3-celestial/tree/7e720a3de062059d4c5400a379146a601d9010e0/data). The bundled [BSD 3-Clause notice](../Assets/Celestial/Resources/AtlasLicense.txt) is also available in the game. Keep that notice in distributions. The source data has been reduced to the game’s connected stars, with the two sections of Serpens merged into one entry. The game stores 767 plotted positions across 88 figures. Some stars occur in multiple figures.

The offline file `Assets/Celestial/Resources/Atlas.json` is already included. To reproduce it, put the four files `constellations.lines.json`, `constellations.json`, `stars.6.json` and `starnames.json` from the pinned data folder and the repository's [LICENSE](https://github.com/ofrohn/d3-celestial/blob/7e720a3de062059d4c5400a379146a601d9010e0/LICENSE) into one local directory. Run `node Tools/Atlas/generate.cjs <directory>` from the Unity project root. The generator retains the ordering of the existing zodiac and classic charts. Its output includes the license.

## Theme guide

The [gallery](Previews/Themes.png) uses a thumbnail region of the landscape and the same sphere renderer as the game. Each planet has its own painted surface and tilt. Swipe a globe to rotate it. Rings remain fixed where present. The illustrated planets are artistic designs.

| Theme | Scene | World |
|---|---|---|
| [Twilight](Previews/Twilight.png) | Alpine lake | Lavender giant with a golden storm |
| [Lunar Sea](Previews/LunarSea.png) | Crater rim | Silver moon |
| [Aurora](Previews/Aurora.png) | Polar fjord | Fractured ice |
| [Nebula](Previews/Nebula.png) | Clouds beneath a pink nebula | Rose cyclone |
| [Andromeda](Previews/Andromeda.png) | Floating peaks | Violet archipelagos |
| [Stardust](Previews/Stardust.png) | Hilltop observatory | Gold banded giant |
| [Emberfall](Previews/Emberfall.png) | Volcanic valley | Molten fissures |
| [Jade Eclipse](Previews/JadeEclipse.png) | Forested karst | Green continents |
| [Blue Hour](Previews/BlueHour.png) | Snowy mountains | Sapphire storm |
| [Rosewater](Previews/Rosewater.png) | Cherry blossoms over a lake | Pink quartz |
| [Sunstone](Previews/Sunstone.png) | Sandstone arch | Rust-coloured canyons |
| [Sea Glass](Previews/SeaGlass.png) | Tropical lagoon | Turquoise atolls |

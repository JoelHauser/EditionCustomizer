![Name Plate](https://raw.githubusercontent.com/JoelHauser/EditionCustomizer/spt-5.0/docs/hero.webp)

Give your nickname colors, animations, a glow, a clan tag and an icon of its own. You set it all up in
a desktop editor with a live preview. PMC bots get Name Plates too, so the names you run into aren't
all plain gray.

## Your name

![Ways a name can look](https://raw.githubusercontent.com/JoelHauser/EditionCustomizer/spt-5.0/docs/names.webp)

- One color, a gradient, or a color for every letter, with 40 presets to start from
- Seven animations, plus outline, glow, shadow and italic
- A clan tag of up to five characters, in any color
- **Surprise me** rolls a random Name Plate in one click

## Your icon

![Some of the icon library](https://raw.githubusercontent.com/JoelHauser/EditionCustomizer/spt-5.0/docs/icons.webp)

- 322 extra icons, 54 of them animated
- Any of the game's own icons (about 1,100), or your own PNG
- Recolor the icons you have, or add brand-new ones
- Hide the prestige badge, or replace it with your own picture

*On SPT 4.1 there are 276 extra icons and 24 presets.*

## PMC bots

![The Bots page](https://raw.githubusercontent.com/JoelHauser/EditionCustomizer/spt-5.0/docs/editor-bots.png)

You'll see their Name Plates on the death screen, the kill list, the flea market, sale messages and
the dogtags you take. Each one comes from the bot's name, so the same PMC looks the same every raid.

- **Nemesis:** a PMC that keeps killing you is marked **NEMESIS** on the death screen. Get them back and the kill list says **REVENGE**.
- Choose how many bots get one and what they can use, or turn them off.

## Setting it up

![The editor](https://raw.githubusercontent.com/JoelHauser/EditionCustomizer/spt-5.0/docs/editor-icons.png)

1. Extract the zip into your SPT folder, the one with `EscapeFromTarkov.exe`.
2. Run **Name Plate.exe** from that folder.
3. **Icons:** pick an icon or press **New**, then choose its colors, animation, tag and picture.
4. **Profile:** tick the icons your character has and pick the one to show. Close the SPT server first.
5. Press **Save** and start the game.

You can keep changing colors while the game runs. Reopen the screen to see them.

## Good to know

## Details {.tabset}

### Requirements

- SPT 5.0 or SPT 4.1. Each has its own download, so pick the one for your version.
- The editor needs the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0). Windows offers it if it's missing.

### Fika

- Friends who also run Name Plate see yours, and you see theirs. Everyone needs the mod, and the host's server needs its server part (same zip).
- A Name Plate made on the host, headless included, reaches its player's own PC.
- Real players never get a bot's Name Plate. You can stop sharing yours on the editor's **Profile** page.

### Other mods

Works with [Bot Callsigns Reloaded](https://sp-mod.com/mod/1873/bot-callsigns-reloaded),
[Realistic PMC Names](https://sp-mod.com/mod/3064/realistic-pmc-names) and MoxoPixel's Menu Overhaul.

### Uninstalling

1. On the editor's **Profile** page, untick the icons you added.
2. Delete `BepInEx/plugins/NamePlate`, `SPT_Runtime/user/mods/NamePlate` and `Name Plate.exe`.

{.endtabset}

## Found a bug?

Open an issue here or on [GitHub](https://github.com/JoelHauser/EditionCustomizer/issues) and attach
`BepInEx/LogOutput.log`. For Fika sharing problems, send both players' logs and the server console.

Based on [Tarkov-Change-Icons](https://github.com/Evgencheg/Tarkov-Change-Icons) by Evgencheg.

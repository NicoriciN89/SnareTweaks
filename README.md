# Snare Tweaks

A MelonLoader mod for The Long Dark that makes a trapline worth walking: snares work anywhere outdoors, and where you put them matters.

![A baited snare](images/snare.jpg)

## What it does

- **Snares work away from rabbits too**, with a lower chance. On rabbit grounds they work as in vanilla.
- **Spread them out.** Snares closer than 20 m share one chance.
- **Move them.** Animals grow wary around a place where something was caught (15 m). It recovers in a few days.
- **Bait them.** Leave rose hips, acorns, burdock root or a cattail stalk next to a set snare (1.5 m) for a better chance. The animal eats one piece, even if it gets away.
- **Check them.** A catch left for a full day or more while you are in another region can be taken by predators.
- **Watch the sky.** Crows circle over a snare that has caught something. Not at night, in snow or in strong wind.
- **Learn.** Each catch you come for adds to your experience in this game: more catches, fewer broken snares.
- **Ptarmigans** get caught away from rabbit grounds, if you have the Far Territory expansion. This part is not tested with the expansion yet.
- **Look at a snare** to see how good the place is, the chance and the time to the next check.

Checks missed while you are in another region are made up when you return. The Expert Trapper feat still adds its bonus.

![Crows over a catch](images/crows.jpg)

## Settings

Options → Mod Settings → Snare Tweaks

![Settings](images/settings.png)

| Setting | Default | Vanilla |
|---|---|---|
| Time between checks | 12 h | 12 h |
| Catch chance | 50% | 50% |
| Break chance | 15% | 15% |
| Chance away from rabbits | 40% of the usual | 0% |
| Ptarmigan share | 30% | - |
| Bait bonus | 30% | 0% (off) |
| Distance between snares | 20 m | 0 (off) |
| Wariness after a catch | 20% | 0% (off) |
| Days to recover | 5 | - |
| Theft by predators | 15% per day | 0% (off) |
| Crows over a catch | Yes | No |
| Master trapper's bonus | 30% | 0% (off) |
| Catches to mastery | 40 | - |
| Show snare details | Yes | No |

The menu follows the game's language; all languages of the game are supported.

## Requirements
- The Long Dark (checked on 2.61)
- [MelonLoader](https://melonwiki.xyz/) 0.7+
- Optional: [ModSettings](https://github.com/DigitalzombieTLD/ModSettings) 2.2+ for the in-game menu. Without it, edit `Mods/SnareTweaks.json` (made on the first start) and restart the game.

Do not use it together with other mods that change snares, such as Trapline.

## Install
Extract the zip into the game folder, so that `SnareTweaks.dll` ends up in `Mods`.

## Build from source
Install MelonLoader and ModSettings into the game and start it once, then:

```
dotnet build -c Release -p:GameDir="path to The Long Dark"
```

The DLL is copied to the game's `Mods` folder. `.\pack-release.ps1` makes the release zip in `dist`.

## Credits
Inspired by [Trapline](https://github.com/Starbuck091/Trapline) by Starbuck091. Written from scratch, no code shared.

## License
MIT

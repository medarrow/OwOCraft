<p align="center"><img src="docs/img/logo.png" width="235" alt="OwO Craft"></p>

# OwO Craft

**An OwO mod updater to work alongside the official RavenCraft Launcher.** Tick the mods you want and press one button: OwO Craft gets them from their GitHub
pages, puts them in your game folder and keeps them up to date. It needs no GitHub account or token, and does nothing while it is closed.

**[Website and download](https://medarrow.github.io/OwOCraft/)**

![The Addons page](docs/img/addons.jpg)

OwO Craft is a parody by medarrow (Paliri/Mishi) and the guild OwO on Medivh. It is not the RavenCraft Launcher and not made by the RavenCraft team. It doesn't start or update the game.

## Download

- **Windows:** [OwOCraft.exe](https://github.com/medarrow/OwOCraft/releases/latest/download/OwOCraft.exe). It isn't signed, so Windows may say it protected your PC: "More info", then "Run anyway".
- **Mac:** [OwOCraft-mac.zip](https://github.com/medarrow/OwOCraft/releases/latest/download/OwOCraft-mac.zip). Open the zip, drag OwO Craft to your Applications and open it.
  The first time your Mac says it can't check the app, because it isn't registered with Apple: click Done, then System Settings > Privacy & Security > "Open Anyway". Only once.
- **Linux** (64-bit): [OwOCraft-linux.tar.gz](https://github.com/medarrow/OwOCraft/releases/latest/download/OwOCraft-linux.tar.gz). Unpack it and double-click OwOCraft in the new folder.
  If your file manager asks, choose Run; in GNOME you may have to right-click it and choose "Run as a Program".

On Mac and Linux it shows itself in your browser, and ends when you close that page. The game runs through Wine there (CrossOver, Whisky, Lutris, Proton and so on). OwO Craft doesn't: it changes the files in the game folder, wherever Wine keeps it.

It usually finds the game by itself. If it doesn't, choose the folder with `WoW.exe` under Settings, or put OwO Craft in that folder: it looks there first.

## Good to know

- Mods that you or the RavenCraft Launcher installed are left alone, unless you ask OwO Craft to look after them. The round arrow beside a mod does that, or installs it once more; **Settings > Force update all** does it for all you have.
- A folder with `.git` in it is only replaced if you say so, and then the whole folder is kept in `OwOCraft.backup` for good. A link is never touched.
- The version from before an update is kept in `OwOCraft.backup` in your game folder; the round arrow to the left goes back to it.
- New here? The **?** button points at what to press, step by step, for OwO Tails and the Cataclysm worgen. It also comes by itself the first time.
- If the RavenCraft Launcher keeps one of these mods at an old version, OwO Craft notices when it starts and offers to take it off the launcher's list (Windows). Only that entry changes; the launcher has to be closed.
- If the folder of one of these addons has another name than its `.toc` file, such as `RollFor-main`, the game doesn't load it. OwO Craft offers to rename it.
- **Change look** at the top right has other colors for it, a basic look, and Custom, for colors and a logo of your own.
- What it installed is written down in `OwOCraft.txt` in your game folder. **Settings > Remove all** takes it all out again. Your settings in the game stay.
- Client mods (DLLs) are only installed if they are exactly the file whose fingerprint is in [the list](docs/mods.json).
- Some mods need ClassicAPI, SuperWoW or VanillaHelpers. The RavenCraft Launcher has those under Client.

## The mods

The mods are not part of this program; it only knows where they are. Thanks to everybody who made them.

### Client mods

| Mod | What it does | Needs |
|---|---|---|
| [OwO Tails](https://github.com/medarrow/OwOTails) | Furry tails, ears, collars and voices for your character, shared with your guild. Type /tails. |  |
| [Cataclysm worgen](https://github.com/heyitsbench/mod-worgoblin) | For OwO Tails: turn into a worgen in your own gear. 56 MB, made from the project mod-worgoblin, only needed once. | OwO Tails |
| [SoftBody](https://github.com/medarrow/SoftBody) | Soft body physics: things jiggle, and grass and bushes bend when you walk through them. |  |
| [AVR](https://github.com/medarrow/AVR) | Draw circles, cones, markers and lines on the ground in the 3D world, and share them with your raid. | SuperWoW or ClassicAPI |

### Addons

| Mod | What it does | Needs |
|---|---|---|
| [Discord Emoji](https://github.com/medarrow/DiscordEmoji) | Discord emoji, server emotes and message reactions in chat. | ClassicAPI |
| [WIIIUI](https://github.com/medarrow/WIIIUI) | A Warcraft III interface for the whole game. |  |
| [WIIIUI Raid Frames](https://github.com/medarrow/WIIIUI_RaidFrames) | Party and raid frames in the style of Warcraft III, in three sizes, with hunter prompts. Type /wc3rf. |  |
| [WIIIUI Top Bar](https://github.com/medarrow/WIIIUI_TopBar) | Warcraft III's top bar: menu buttons, a day and night clock, and your gold, supplies and upkeep. New, and not tried in the real game yet. Type /wc3tb. |  |
| [RollFor](https://github.com/medarrow/RollFor-RavenCraft) | Soft reserves, rolling and master loot, with a boss list and self-award. |  |
| [Turtle Calendar](https://github.com/medarrow/TurtleCalendar-RavenCraft) | Raid resets, phase openings and the lockouts of all your characters. |  |
| [AutoAreaLoot](https://github.com/medarrow/AutoAreaLoot-RavenCraft) | Loots the corpses around you too, and waits when you are the master looter. | ClassicAPI |
| [QuickHeal](https://github.com/medarrow/QuickHeal) | Picks who to heal and the right rank of the spell. Knows more with SuperWoW and Nampower. |  |
| [InnervateBuddy](https://github.com/medarrow/InnervateBuddy) | For druids: shows the healers with the least mana first. Click one to Innervate. |  |
| [ShaguScan Plus](https://github.com/medarrow/ShaguScanPlus) | Finds and tracks players and creatures around you. | SuperWoW |
| [_LazyPig](https://github.com/medarrow/_LazyPig) | Many small helpers for everyday things, with fixes for Turtle WoW. |  |
| [SurpriseMe](https://github.com/medarrow/SurpriseMe-1.12) | Invites players who whisper you a keyword, for raids and groups. |  |
| [WIM](https://github.com/medarrow/WIM) | Whispers in windows of their own, with tabs, like a messenger. |  |
| [TTS for ClassicAPI](https://github.com/medarrow/TTS-ClassicAPI) | Reads chat, quests, books and more aloud, with a voice for each. | ClassicAPI |
| [GuildBankSearch](https://github.com/medarrow/GuildBankSearch) | A search bar for the guild bank, with the number of matches on every tab. |  |
| [GuildBankshui](https://github.com/medarrow/GuildBankshui) | The whole guild bank in one window, sorted into groups, in the style of Bagshui. |  |
| [MoveAnything Plus](https://github.com/medarrow/MoveAnythingPlus) | Move, scale and hide the parts of the interface. |  |
| [ColorPickerPlus](https://github.com/medarrow/ColorPickerPlus) | A color picker for all addons, in place of the game's own: hex, RGB and HSL, a wheel, swatches and favorites. Type /cpp. |  |
| [VanillaHelpers Helper](https://github.com/medarrow/VanillaHelpersHelper) | A window for VanillaHelpers: race, mount and item morphs, and more. Type /vhh. | VanillaHelpers |
| [GW2 UI](https://github.com/medarrow/GW2_UI-Vanilla) | The Guild Wars 2 interface, brought to 1.12. Unfinished: expect bugs. 97 MB. | ClassicAPI |

Want yours in it? [Suggest it](https://github.com/medarrow/OwOCraft/issues/new?title=Mod+suggestion).

## Building it

`build.cmd` makes `build\OwOCraft.exe` with the C# compiler that is part of Windows. For Mac and Linux, with the .NET 9 SDK:
`dotnet publish src/unix/OwOCraft.csproj -c Release -r osx-x64 --self-contained` (or `linux-x64`). `src/unix/pack.sh` makes the app and the package out of that.

- `docs/mods.json` is the list of mods, `docs/banners` has the pictures of the home page, newest first in `banners.txt`; those in `banners-beta.txt` are only shown to who ticked the betas. The program and the website both read them, so changes there need no new version.
- `src/Mods.cs` looks after the mods, `src/Core.cs` after OwO Tails and the program itself, `src/Worgen.cs` makes the Cataclysm worgen for OwO Tails.

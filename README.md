# MoreStamina

Sprint longer in Content Warning.

- Sprinting drains stamina three times slower. Change `StaminaMultiplier` in `config.txt` to taste.

## Who needs it

Only the players who want more stamina need it. It works in lobbies with people who don't have it.

## Install

1. Download `MoreStamina.zip` from the [latest release](https://github.com/chaz434343434/ContentWarning-MoreStamina/releases/latest).
2. Unzip it into the `Plugins` folder inside the game's folder (make the folder if it isn't there). You should end up with `Content Warning\Plugins\MoreStamina\MoreStamina.dll`.
3. Start the game.

## Updates

When the main menu opens, the mod asks GitHub for a newer release, downloads it and tells you to restart the game. Your `config.txt` is never changed. To turn this off, put `AutoUpdate=false` in `config.txt`.

## Build

`build.ps1` needs only Windows and the game. `build.ps1 -Install` also copies the mod into the game. To publish a version, raise the number in `src/ModInfo.cs`, commit, push and run `release.ps1`.

This is an unofficial fan mod, not made by or connected to Landfall.

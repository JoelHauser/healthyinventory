# Healthy Inventory

> *Inspired by the recent Fragmentary Order gameplay.*

**See your health and your gear on one screen.** Press Tab in a raid and your body status is already
there, right beside your loadout. No more switching to the Health tab just to see a body part's
HP or what's bleeding.

![Healthy Inventory: the health panel beside the rig, pockets and backpack in raid](https://raw.githubusercontent.com/JoelHauser/healthyinventory/main/docs/images/health-column.png)

## Two ways to see your health

- **Beside your gear (default).** When you open your own inventory in a raid, the right-hand
  column shows the game's Health panel. That column is normally empty unless you're looting.
- **In place of your gear slots, at the press of a key.** Prefer the vanilla layout? Turn off
  *Show health beside gear in raid* in F12, then press **H** with your inventory open: your health
  replaces your gear slots, with your rig, pockets and backpack still beside it. Press it again
  for your gear. Use **Toggle** (the inventory opens the way you left it) or **Hold** (health
  while you hold the key). It switches instantly, with the game's tab click sound.

## What it does

- **The full picture at a glance:** every body part's HP, bleeds, fractures and other effects,
  plus temperature, blood pressure, toxicity and radiation.
- **Temperature with the health stats.** Temperature leaves the strip under your gear, in raid and
  out, and shows only with the rest of your health stats, coloured by how warm you are: blue when
  cold, white when normal, then yellow, orange and red as it rises.
- **No duplicates.** Overall HP, hydration and energy already show in the gear column's bottom
  strip, so the health column leaves them out.
- **It's the game's own panel, not a copy.** Numbers, icons, tooltips and drag-and-drop treatment
  work just as they do on the Health tab, and mods that add to the Health panel show up here too.
- **Looting is unchanged.** Searching a body, a container or a loose bag gives you the normal
  looting layout with its full loot space.
- **Raids only.** Apart from the temperature moving off the gear strip, the stash, hideout, traders
  and every other out-of-raid screen stay vanilla, and the Health tab works as it always has.

## Install

1. Download the latest release zip.
2. Extract it into your SPT 4.1.x folder (overwrite when updating), so that
   `BepInEx/plugins/HealthyInventory.dll` exists.
3. Start the game.

## Settings

Open the in-game configuration manager with **F12**.

| Setting | Default | What it does |
| --- | --- | --- |
| Show health beside gear in raid | On | Turning it off restores the vanilla layout at once. |
| Health key | H | Only while *Show health beside gear in raid* is off: with your inventory open in a raid, shows your health in place of your gear slots, or your gear slots again. |
| Health key mode | Toggle | **Toggle:** each press switches, and the inventory opens the same way next time. **Hold:** health shows while you hold the key; let go for your gear slots. |
| Column background and frame | On | Gives the health column the same background, bottom strip and border as the gear column. |
| Colour the temperature | On | Colours your temperature by how warm you are: blue when cold, white when normal (about 36.6), yellow, orange, then red as it rises. |
| Log layout decisions | On | Writes a short line to `BepInEx/LogOutput.log` on each open, for troubleshooting. |

## Compatibility

- **Any resolution or window size.** The column follows resolution and window-size changes, even
  with the inventory open.
- **Scav raids** work the same as PMC raids.
- **UI Fixes:** tested together, no problems found.
- **BackpackGunSlot:** its ON PACK slot also shows on the Health tab (it normally disappears there).
- **Fika** and **CutContent / Re-Classic:** their code doesn't touch anything this mod uses, but
  they haven't been run together yet.
- **Mods that rebuild the inventory layout:** if the panels aren't where the game normally puts
  them, Healthy Inventory leaves the inventory vanilla and writes a warning to the log.

## Feedback

Found a problem? [Open an issue](https://github.com/JoelHauser/healthyinventory/issues) and attach
`BepInEx/LogOutput.log`.

## How it works

The game already has a Health panel inside the inventory screen, stacked in the same space as the
gear slots, and the Gear/Health tabs choose which one is visible. On the Gear tab of your own
in-raid inventory, Healthy Inventory moves that panel into the empty right-hand column, shows it
with the game's own code, and puts it back when the inventory closes, the tab changes or a loot
panel opens. The health key instead shows that same panel where it normally sits and fades the
gear slots out, so nothing is rebuilt and the tabs never change. The mod draws nothing of its own,
so the panel stays native and keeps up with game updates.

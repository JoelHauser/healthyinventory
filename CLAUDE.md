# Healthy Inventory: working notes for Claude

SPT client mod: in a raid, the player's own inventory (Tab, no loot) shows the vanilla Health
panel in the right-hand column beside gear. Brief from Joel, 2026-11-10: native look, reuse game
components, never while looting or out of raid, responsive, no leaks, distinguish tested from not.
Layout reference screenshot was a mockup from another game; only its gear-left/health-right idea
was taken.

## SPT 5.0 port (branch spt-5.0, worktree H:\SPTMods\_spt5\HealthyInventory)

State 2026-12-18: **2.1.1** = 1.1.1 merged in (temperature hidden on every Gear tab, coloured by value). Temperature.cs on 5.0: two
PaintPatch ModulePatches, TryCast<BuffableHealthParameterPanel> (not `is`), row matched by `.Pointer`, `_cachedCurrentValue`/`_defaultColor`
read as interop properties, the disposable lambda cast to System.Action. Build clean (analyzer quiet), jitcheck 134 methods 0 invalid,
172 tests (set SPT5_PATH=H:\SPT5.X or the game-field tests fail). Installed in H:\SPT5.X (b6f279c8, 2.1.0 in plugin-backups), unrun.
Committed locally with the ModulePatch commit, not pushed; no 5.0 release.

State 2026-12-16: 2.1.0, installed in H:\SPT5.X, loads without errors on BepInEx be.86 / Il2CppInterop 1.6.25 / SPTushonka 40f94a9 (EFT
1.3.5, IL2CPP). RELEASED on GitHub 2026-12-19 as v2.1.1 ("(SPT 5.0)", not marked Latest: the 4.1 release stays Latest), branch spt-5.0 pushed; installed in H:\SPT5.X = the release zip. Fixes asked for on 5.0 stay on this branch: don't edit the 4.1 source for them without asking Joel.

- **Every patch goes through SPT's `ModulePatch`** (`HealthyInventoryPatch.cs`): SPT will disable 5.0 client mods that patch with `[HarmonyPatch]`, `PatchAll` or
  `harmony.Patch` (analyzer SPT0014; not enforced as of 2026-12-16). One small class per target, next to the method it forwards to.
  All share the mod's Harmony id, so `UnpatchSelf` on it still takes them off. Where notes below say "Harmony hooks", on 5.0 read this.
- Build: `dotnet build <client csproj> -c Release -p:SPTPath=H:/SPT5.X -p:DeployToSPT=false`. Then SPT's analyzer
  (`SPTushonka.Analyzers.IL2CPP`) and SPTStudy's `tools/jitcheck`. IL2CPP traps and the ModulePatch recipe: H:\SPTMods\SPTStudy (trap 43, docs/12).
- `tools/PatchHarness` is 4.1 only (net472, the game's Managed folder); it can't build against 5.0.


## State

**Current (2026-12-18):** **1.1.1** is the Latest GitHub release (tag `v1.1.1`). Temperature.cs: the
gear strip's temperature row (ItemsPanel._healthParametersPanel._temperature) is hidden on every Gear
tab, in raid and out (Joel saw it on the gear screen; 1.1.0 hid it only in the own raid inventory),
with a CanvasGroup undone by an ItemsPanel disposable. Every temperature row left showing (Health tab,
in place, column) is coloured by Rules.TemperatureBandOf: postfixes on HealthParameterPanel
SetParameterValue and SetWarningColor, row identified as its HealthParametersPanel's `_temperature`,
value read from `_cachedCurrentValue`. F12 "Colour the temperature" (default on). 172 tests + harness
(checks both postfixes) pass. Not yet run in game when released (Joel's call).

**Current (2026-12-10):** **1.1.0** is the Latest GitHub release (tag `v1.1.0`, commit ce856de,
zip `releases/HealthyInventory-1.1.0.zip`), installed in H:\SPT4.1.X (zip DLL = installed, bd73fac2)
and confirmed in game by Joel ("works perfect"). It adds the health key (H, Toggle/Hold; only while
the column setting is off) showing health in place of the gear slots (InPlaceHealth), temperature
moved out of the gear strip, the BackpackGunSlot ON PACK fix and hot-reload support. Release notes
credit "the Duck himself" (https://sp-mod.com/user/2059/hj). README rewritten for the key (cf67bf8).
Not on the Forge. Fika and CutContent still never run with it; the README says so.

**SPT 5.0:** branch `spt-5.0`, worktree H:\SPTMods\_spt5\HealthyInventory: 2.0.0 = IL2CPP port of
1.0.0 (52f3eea), 2.1.0 = 1.1.0 merged in (4e56957). Installed in H:\SPT5.X (256186d5, 2.0.0 backed
up in BepInEx\plugin-backups), not yet run with the key. No 5.0 release yet. The 5.0 differences are
in that branch's CLAUDE.md.

Home machine builds: `scripts\pack.ps1 -SPTPath H:\SPT4.1.X` (161 tests) and
`scripts\run-harness.ps1 -SPTPath H:\SPT4.1.X -Mono H:\SPT4.1.X\MonoBleedingEdge -Work <empty dir>`;
C:\HUH below is the other machine. Install only when Joel says so and EFT + server are closed.

History: 0.1.0 built 2026-11-10 on the work machine against a mirror (below); 0.1.2-0.1.5 run in
game the same day (see "First in-game runs"); 0.1.5 released as **1.0.0**.

Repo https://github.com/JoelHauser/healthyinventory.git (public), `main`. 0.1.0, 0.1.1 and 0.1.2 are
GitHub **pre-releases** (tags `v0.1.0`..`v0.1.2`) with their zips. 0.1.1 = two robustness fixes in
HealthColumn (combined flag set before the panel moves; no `?.` on a Transform) plus the CutContent
compatibility reading below; behaviour otherwise identical. 0.1.2 (pre-release v0.1.2,
commit 20ca513) adds the layout report (HealthColumn.Report.cs: one log block with every rect in
canvas units and Rules.Inside/Overlaps checks on every visible graphic, first combined open per session
and after a resize, two frames late) plus the Fika and scav-raid readings below. Commit as `Joel Hauser <joel.hauser@gmail.com>` (linked to
the JoelHauser account; the work address left commits anonymous on GitHub);
write commit messages and release notes to a file (UTF-8 without BOM) and use `-F` / `--notes-file`.

## 1.1.0 history (2026-12-10; released, see State)

Joel's request: an F12 toggle, default off, that puts health where the gear slots are instead of
the right column. That is the vanilla Health tab (UpdateEquipment's Health case shows
_healthPanel in Left Panel and still shows _containers), so the setting "Show health in place of
gear slots" just opens the own in-raid inventory on the Health tab: a prefix on
`InventoryScreen.Show(..., EInventoryTab tab, ...)` (the overload Show(controller) calls) turns Gear
into Health (Rules.OpenOnHealthTab: setting, RaidInventoryScreenController, no loot, Gear asked).
The game's LastSelectedTab still overrides it afterwards. With the setting on, Rules.Decide
returns HealthInGearArea, so the column never shows; turning it on ends a showing column at once.
ScreenController is protected, so the prefix uses the controller ScreenShowPrefix captured.
153 xunit tests and the Mono harness (now binds the new entry; 5 opening-tab checks) pass. The
working tree also still holds the uncommitted hot-reload support (Joel: ignore it for now).

Same day, Joel asked for a keybind, toggle or press-and-hold: "Health key" (KeyboardShortcut, default
H) + "Health key mode" (Toggle/Hold). HealthKey.Poll from Plugin.Update, only while
InventoryPatches.OwnRaidInventoryOpen (raid controller, no loot). It switches tabs the way a click
does (`InventoryScreen._tabs` TabGroup.SelectTab on `_tabDictionary[Gear/Health]`). Toggle also writes
the setting (before the switch, so the Gear postfix sees it); Hold doesn't, and goes back to Gear on
release only if the press switched it (Rules.OnKey). Release read via BepInEx.UnityInput (no
InputLegacyModule reference). 162 tests + harness pass.

BackpackGunSlot (Joel: "when switching to the health menu the gunslot disappears"): its
BackpackSlotBinding.FindEquipmentTab walks up from the ContainersPanel and takes the only active
EquipmentTab or the only one. InventoryScreen/Items Panel/LeftSide/Left Panel holds two ("Gear Panel"
27916 and "Gear Panel Template" 33287, read from level44 with UnityPy), both inactive on the Health
tab, so it returns null and ON PACK vanishes; a vanilla-Health-tab bug of BGS, not ours.
BackpackGunSlotCompat: soft BepInDependency on com.20fpsguy.backpackgunslot, postfix on that method
when it returns null -> the ItemsPanel's `_equipmentPanel`. Template slot sizes are fixed in the
prefab (On Back 310x125, Holster 125x125), so an un-laid-out gear panel still clones right. Harness
loads the installed BGS DLL (HI_BGS_DLL from run-harness) and checks the postfix lands.

First key test: H blanked the inventory. A direct TabGroup.SelectTab skips the deselect a click
does (SelectionChangedHandler -> await TryHide -> SelectTab); the Gear and Health tabs share one
ItemsPanel, whose Show disposes its UI and returns early if the panel is already active. Fixed:
InventoryPatches.SwitchLikeAClick does the same steps; HealthKey ignores presses while
`_isChangingSelection` (Hold release mid-switch is replayed after).

Then Joel (same evening): switching was not smooth (special slots flash, things garble, tab bar
"warps": every tab switch closes and rebuilds ItemsPanel, and TabGroup.SelectTab reorders the tab
siblings); drop the "Show health in place of gear slots" option; the key must do nothing while the
column ("Show health beside gear in raid") is on; temperature out of the gear strip; play the tab
click sound on toggle. Rebuilt as InPlaceHealth: no tab switch at all. On the own raid Gear tab
(Rules.OwnRaidGearTab) the UpdateEquipment postfix calls Track (hides the gear strip's
`_healthParametersPanel._temperature` with a CanvasGroup; undo registered with ItemsPanel.AddDisposable).
The key Enter()s: `_healthPanel.Show` in Left Panel (where the Health tab shows it) while
`_equipmentPanel` and the gear strip fade to alpha 0 without raycasts; Exit() closes it and restores.
CanvasGroups are kept, never destroyed (Destroy lands end of frame; re-hide in the same frame would
lose it). Toggle remembers per session (InPlaceHealth.Remembered, Rules.OpenInPlace); Hold opens on
gear. Sound = GUISounds.PlayUISound(EUISoundType.ButtonClick), what the tabs' ButtonFeedback plays.
The tab-prefix, SwitchLikeAClick and Switching are gone; four patches again. Harness shells now get
a UIParent (UIElement.UI is a field initializer; an exception in the postfix kills the embedded mono).
BackpackGunSlotCompat kept: it fixes ON PACK on the real Health tab.

## First in-game runs (2026-11-10, 3440x1440, Joel's home machine, H:\SPT4.1.X)

- 0.1.2: column correct place, but the inventory was widened by UIScale Reloaded
  (com.vonbraunz.uiscale.reloaded, InventoryStretchPatch per its strings: LeftSide 12 from the
  left, stretched up to Stash Panel, Stash Panel 680 anchored right; at 16:9 LeftSide is 12..1218,
  7 units narrower than vanilla, and a long special-slot row clips at its own edge, not ours.
  Joel's own Ultrawide Stash Probe widens stash panels, not this raid view) (canvas 2580
  units, LeftSide 1866, **Left Panel 930.5** wide, Stash Panel still 680). The panel was laid out
  at Left Panel's size and shrunk to 0.731, pinned top: short and small. 0.1.3 lays it out at the
  column's height and min(Left Panel, column) width, always scale 1 (`Rules.PanelLayoutSize`).
  So "InventoryScreen is a fixed 1920-unit column" below is vanilla only.
- Missing big numbers (HP, hydration, energy, temperature, poisoning), first open also had no
  body-part labels and a red silhouette, and afterwards the Health tab numbers were blank too.
  Root cause (fixed in 0.1.5): Begin called `_panel.Show` while the column host was still
  inactive. InventoryScreenHealthPanel.Awake fills the body-part dictionary Show iterates (empty
  before Awake), and HealthParameterPanel.Awake saves `_defaultColor` from the text's colour;
  Show had already painted the text with the unset default (0,0,0,0), so Awake saved alpha 0
  and every repaint stayed invisible for the session. Rows never recoloured (radiation, blood
  pressure) were visible. **Activate the host before calling any game Show.**
- Joel's layout choice (0.1.4): in the column, hide overall HP, hydration and energy (the gear
  strip on the left shows them); poisoning and radiation take the hydration and energy slots.
  HealthColumn.Parameters.cs: CanvasGroup alpha 0 (not SetActive, so updates and buff-arrow
  animators keep running) and a parent/sibling/rect swap; all undone in End.
- Confirmed in game: 0.1.4's row layout on a second open. 0.1.5 not yet run.

## The design in one paragraph

`ItemsPanel` (InventoryScreen's `_itemsPanel`) holds `_equipmentPanel` and `_healthPanel`
(`InventoryScreenHealthPanel`) as siblings under "Left Panel"; `UpdateEquipment` closes both and
shows one by `_currentTab` (Gear/Health). The right column "Stash Panel" (parent of
`_simpleStashPanel`/`_complexStashPanel`) is empty unless `lootItem != null`. So on an eligible
Gear-tab show, the postfix reparents `_healthPanel` into a host under Stash Panel, calls the game's
own `Show(health, inventory, skills)`, and registers `End` with `ItemsPanel.AddDisposable` (public
on UIElement). ItemsPanel disposes its UIParent at the top of every `Show` and in `Close`, so the
panel goes back on Tab, Esc, tab switch, death and raid end with no polling.

Eligible (Rules.Decide): ItemsPanel is the current InventoryScreen's; controller is
`RaidInventoryScreenController`; `inRaid` argument true; controller `LootItem` and screen
`_lootItem` both null; tab Gear. A loot panel becoming active while combined hides the column
(LootPanelRelay on both loot panels → flag → plugin LateUpdate → Refresh; a relay must not
SetActive itself, its OnDisable runs inside a hierarchy deactivation).

## Facts read off the game (patched assembly + CommonUIScene = level44, 2026-11-10)

- InventoryScreen is a **fixed 1920-unit-wide column**, centre-anchored, vertically stretched. So
  horizontal geometry never changes with aspect ratio; only height (>= 1080) does.
- Scaler: `UICanvasScalerController` sets ConstantPixelSize, factor `min(w/1920, h/1080)`, re-applied
  live by a resolution observer. No user UI-scale setting exists in this build.
- At 1920x1080 units: LeftSide x 11.6..1224.9, y 130..1032; Stash Panel x 1228..1908, y 132..1005;
  quick-slot icons top at y 119. Column = Stash width minus gap, LeftSide's top/bottom: 675x902.
- `Health Panel` stretches over `Left Panel` (anchors 0..1); body parts are fraction anchors plus
  pixel offsets, so it is laid out at Left Panel's runtime size inside a `Fit` box and scaled
  uniformly (never up). Left Panel's width is set by LeftSide's layout group at runtime (not in
  the prefab data); expected <= 675, so scale 1. The log line reports it.
- In Left Panel, "Bottom Bar" is a *later* sibling than "Health Panel"; the copy keeps that order.
- `HealthBarButton.OnDrop` → `IHealthController.ApplyItem`; hover highlight via `CanApplyItem`.
- `EffectsPanel` subscribes 5 health events in Show, removes them in CleanUp via its UI.
- `BodyPartView.Update` runs every frame (vanilla); HealthParametersPanel updates once a second.
- Scavenger/BTR transfer/insurance screens have their own ItemsPanel; ScavengerInventoryScreen is
  not an InventoryScreen.
- Health controller event fields: ActiveHealthController's are field-like (`EffectStartedEvent`);
  OfflineHealthController's are `action_N`. Diagnostics finds them by name, then by the add
  accessor's ldfld/ldflda.
- UnityEngine.Object equality here is reference equality plus `m_CachedPtr != 0`; there is no
  `m_InstanceID`. The harness fakes `m_CachedPtr` to make shells "alive".
- UI Fixes (Tyfon.UIFixes.dll, decompiled): WindowPatches on InventoryScreen.ShowWithTab/Close
  clear windows in raid; OpenSortingTable touches `_simpleStashPanel` out of raid only. No overlap.

## CutContent / Re-Classic (Joel asked 2026-11-10 for compatibility with its latest)

Read 1.3.0 (commit c091e87, github.com/ReplayDEVYT/CutContent, mod name Re-Classic by mizmii) and
its required DrakiaXYZ Search Open Containers 1.5.0. No conflict found:
- No patch on InventoryScreen, ItemsPanel, InventoryScreenHealthPanel, BodyPartView or EffectsPanel.
- BloodPressure.HealthPanelPatch and RadiationZones.HealthPanelPatch postfix
  `HealthParametersPanel.UpdateMainHealthAndStats` and work through `__instance` fields
  (`_bloodPressure`, `_radiation`, `_poisoning`, `_hydration`). RateReadout copies the hydration
  row's arrows into the target row and positions them in world space with TransformVector, so it
  follows the moved panel and our uniform scale. Both panels (gear strip and column) run it.
- CustomEffects adds icons to `StaticIcons.EffectIcons`, which EffectsPanel reads on Show.
- Loot: BodySearch wraps the vanilla Search action (delayed), NoContainerInventory replaces Search
  with a world Open on shut containers, LootAnimations wraps ShowInventoryScreenLoot's callback,
  Search Open Containers calls `InteractionContextHelper.OnContainerOpen`. All arrive with a loot
  item, so Decide says Looting.
- Knockout hides canvases under GameUI and EftBattleUIScreen only; InventoryScreen is in CommonUI.
- Nothing finds health UI by transform path. Its UiTuner (dev tool) takes the first active
  HealthParametersPanel, which may now be the column's.

## Fika and scav raids (read 2026-11-10)

- The only `new RaidInventoryScreenController` in Assembly-CSharp (Cecil scan of newobj) is in
  `EftGamePlayerOwner.ShowInventoryScreen`; no side check, so PMC and scav raids are the same path.
  `InventoryScreen` passes `ScreenController.InRaid` as ItemsPanel's `inRaid`. Other controllers:
  Lobby/Matchmaking (MainMenuShowOperation), Scavenger (transfer), Hideout.
- Fika-Plugin v2.4.6 (commit 9572504): `CoopGame : BaseLocalGame<EftGamePlayerOwner>`, so the same
  path. No patch on InventoryScreen, ItemsPanel or health UI. Local player `ClientHealthController :
  PlayerHealthController` (Diagnostics walks base types; harness covers PlayerHealthController).
  ReviveInteractable opens a teammate via ShowInventoryScreenLoot (loot item, so Looting). Its
  revive patch skips Kill (no DiedEvent) while downed; the inventory then just stays open.
- Prebuilding the column at raid start was considered and dropped: For() makes two empty objects and
  copies two small decorations; the first Show cost is the vanilla panel's own.

## Look ideas (proposed 2026-11-10, none built; Joel has not chosen yet)

Nothing has been seen on screen; the first in-game screenshot and Layout report decide 4-6.
Recommended order: 1 and 2 first (prefab data only), 3 as an opt-in setting, 4-6 after a raid.

1. **Header bar** like the loot panels' title bar (container name) above the column, titled with
   the game's own localized "Health" if one exists. Copy the header object from the Stash Panel
   prefab; biggest step toward looking native.
2. **Match the vanilla column gap.** `Rules.MinGap` is 8; vanilla gear-to-loot gap is about 3
   (LeftSide xMax 1224.9, Stash Panel xMin 1228). One number, plus the geometry tests.
3. ~~Hide the duplicated stats in the gear strip~~: Joel chose the opposite, hiding them in the
   column instead (done in 0.1.4).
4. **Capped upscale (~1.1)** if Left Panel is narrower than the 675-unit column and leaves empty
   side bands. `Rules.PanelLayoutSize` always lays out at scale 1; sprites are mostly 9-sliced, the body
   silhouette may soften.
5. **Vertical placement**: Fit is pinned to the top; centre it or seat the parameters strip just
   above the quick slots if there is slack. Taste, decide from a screenshot.
6. **Drop elements meant for the Health tab** (a second stats row, left-column frame edges) if the
   report's child list shows any.

Not doing: restyling the panel (new colours, fonts, body art), since using the game's own panel is
what keeps it matching updates and mods like CutContent; and transitions, which vanilla doesn't have.

## Building on the work machine

`C:\HUH` (SPT 4.1.6, EFT 0.16.9.40743) is unpatched, never launched, and must stay untouched. The
plugin references Assembly-CSharp, so it needs a **patched** mirror: copy `C:\HUH\BepInEx\core`
and `C:\HUH\EscapeFromTarkov_Data\Managed` into `<mirror>\BepInEx\core` and
`<mirror>\EscapeFromTarkov_Data\Managed`, keep Assembly-CSharp.dll as `.spt-bak`, apply
`C:\HUH\SPT_Runtime\SPT_Data\Launcher\Patches\SPT-core\EscapeFromTarkov_Data\Managed\Assembly-CSharp.dll.delta`
with SharpHDiffPatch.Core (`new HDiffPatch(); p.Initialize(delta); p.Patch(input, output, false, default, false, false);`).
Patched is 16,233,472 bytes. 0.1.0 used a mirror copied from a FirstShotSmoothness session's scratchpad
whose `.spt-bak` hashed identical to C:\HUH's DLL (SHA-256 43A539F5...).

```
scripts\pack.ps1 -SPTPath <mirror>                      # build, 147 tests, reference check, zip
scripts\run-harness.ps1 -SPTPath <mirror> -Mono C:\HUH\MonoBleedingEdge -Work <empty dir>
```

PowerShell, not Bash. The harness's "mono install broken / out of sync" lines are noise from
running outside Unity. On the spt-5.0 branch the game-shape tests read the interop: set `SPT5_PATH`
(or `HI_INTEROP` to its `BepInEx\interop`); pack.ps1 doesn't run them. Prefab reading: UnityPy in a
venv; MonoBehaviour typetrees are stripped, so only names and RectTransforms read; the UI is in
`level44` + `sharedassets44.assets`, not resources.assets. InventoryScreen's ItemsPanel is
path_id 22872; 23290 is the Scavenger screen's.

## Rules

- Release zip holds only `BepInEx/plugins/HealthyInventory.dll` (forward-slash entry). Version in
  the csproj and `Plugin.PluginVersion`; pack.ps1 refuses a mismatch.
- No per-frame scene searches, allocation or rebuilding. The column's LateUpdate compares three
  rect sizes; everything else is event driven.
- Any exception in the postfix turns the feature off for the session and restores vanilla.
- GUID `com.mybutthasarash.healthyinventory`, as the sibling repos.
- Don't call it 1.0 before a live run.

## SPT 5.0 branch: 2.1.0 (2026-12-10)

Merged main's 1.1.0 (ce856de) into spt-5.0: Health key + InPlaceHealth, temperature out of the gear
strip, BackpackGunSlotCompat (inert unless a BGS build for 5.0 is installed). 5.0 differences: key
polled from PluginRunner.Update; KeyboardShortcut needs
BepInEx\plugins\sptushonka\ConfigurationManager\BepInEx.KeyboardShortcut.dll (CS0618 obsolete
warning as in ACCESSGRANTED); field access direct (`__instance._health`), not FieldRef; no
HotReloadTeardown (no ScriptEngine on IL2CPP). 161 tests pass with SPT5_PATH=H:\SPT5.X.

Installed in H:\SPT5.X on 2026-12-10 (DLL 256186d5 = releases\HealthyInventory-2.1.0-SPT5.0.zip;
2.0.0 kept in BepInEx\plugin-backups), not yet run with the key. No 5.0 release yet.

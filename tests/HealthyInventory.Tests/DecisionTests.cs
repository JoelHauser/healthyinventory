using HealthyInventory;

namespace HealthyInventory.Tests;

public class DecisionTests
{
    private static ScreenFacts PersonalInRaid() => new()
    {
        PanelBelongsToInventoryScreen = true,
        RaidController = true,
        ControllerHasLoot = false,
        ScreenHasLoot = false,
        GearTab = true,
        InRaidArgument = true,
    };

    [Fact]
    public void OwnInventoryInRaidOnTheGearTabCombines()
    {
        Assert.Equal(Decision.Combine, Rules.Decide(true, PersonalInRaid()));
    }

    [Fact]
    public void SwitchedOffNeverCombines()
    {
        Assert.Equal(Decision.Disabled, Rules.Decide(false, PersonalInRaid()));
    }

    [Theory]
    [InlineData(true, false)]   // body, container, loose item: the controller carries the loot
    [InlineData(false, true)]   // the screen's copy (after grid-content wrapping) carries it
    [InlineData(true, true)]
    public void AnyLootSourceKeepsTheLootingLayout(bool controllerLoot, bool screenLoot)
    {
        var f = PersonalInRaid();
        f.ControllerHasLoot = controllerLoot;
        f.ScreenHasLoot = screenLoot;
        Assert.Equal(Decision.Looting, Rules.Decide(true, f));
    }

    [Fact]
    public void StashHideoutMenuAndMatchmakingControllersStayVanilla()
    {
        // Lobby, Hideout and Matchmaking controllers are not RaidInventoryScreenController.
        var f = PersonalInRaid();
        f.RaidController = false;
        Assert.Equal(Decision.NotRaid, Rules.Decide(true, f));
    }

    [Fact]
    public void TheInRaidArgumentMustAgree()
    {
        var f = PersonalInRaid();
        f.InRaidArgument = false;
        Assert.Equal(Decision.NotRaid, Rules.Decide(true, f));
    }

    [Fact]
    public void OtherScreensItemsPanelsStayVanilla()
    {
        // Scav transfer, insurance and BTR screens each own a different ItemsPanel.
        var f = PersonalInRaid();
        f.PanelBelongsToInventoryScreen = false;
        Assert.Equal(Decision.NotInventoryScreen, Rules.Decide(true, f));
    }

    [Fact]
    public void TheVanillaHealthTabIsLeftAlone()
    {
        var f = PersonalInRaid();
        f.GearTab = false;
        Assert.Equal(Decision.HealthTab, Rules.Decide(true, f));
    }

    [Fact]
    public void LootingWinsOverEveryOtherReasonButRaidAndScreen()
    {
        // A loot item on the Health tab is still looting; the order only changes the log line,
        // but the log line is what the test plan reads.
        var f = PersonalInRaid();
        f.GearTab = false;
        f.ControllerHasLoot = true;
        Assert.Equal(Decision.Looting, Rules.Decide(true, f));
    }

    [Fact]
    public void ExactlyOneCombinationOfTheSixFactsCombines()
    {
        int combines = 0;
        for (int bits = 0; bits < 64; bits++)
        {
            var f = new ScreenFacts
            {
                PanelBelongsToInventoryScreen = (bits & 1) != 0,
                RaidController = (bits & 2) != 0,
                ControllerHasLoot = (bits & 4) != 0,
                ScreenHasLoot = (bits & 8) != 0,
                GearTab = (bits & 16) != 0,
                InRaidArgument = (bits & 32) != 0,
            };
            if (Rules.Decide(true, f) == Decision.Combine) combines++;
            Assert.NotEqual(Decision.Combine, Rules.Decide(false, f));
        }
        Assert.Equal(1, combines);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]   // a loot panel appearing under the combined layout hides the column
    public void ColumnVisibility(bool combined, bool lootPanelActive, bool visible)
    {
        Assert.Equal(visible, Rules.ColumnVisible(combined, lootPanelActive));
    }
    [Fact]
    public void OwnRaidGearTabIsTheKeysScope()
    {
        Assert.True(Rules.OwnRaidGearTab(PersonalInRaid()));
        var f = PersonalInRaid(); f.ControllerHasLoot = true; Assert.False(Rules.OwnRaidGearTab(f));
        f = PersonalInRaid(); f.ScreenHasLoot = true; Assert.False(Rules.OwnRaidGearTab(f));
        f = PersonalInRaid(); f.GearTab = false; Assert.False(Rules.OwnRaidGearTab(f));
        f = PersonalInRaid(); f.RaidController = false; Assert.False(Rules.OwnRaidGearTab(f));
        f = PersonalInRaid(); f.InRaidArgument = false; Assert.False(Rules.OwnRaidGearTab(f));
        f = PersonalInRaid(); f.PanelBelongsToInventoryScreen = false; Assert.False(Rules.OwnRaidGearTab(f));
    }

    [Theory]
    //          column  mode            remembered expected
    [InlineData(false,  KeyMode.Toggle, true,      true)]
    [InlineData(false,  KeyMode.Toggle, false,     false)]
    [InlineData(true,   KeyMode.Toggle, true,      false)]   // column on: the key and its memory are off
    [InlineData(false,  KeyMode.Hold,   true,      false)]   // hold always opens on gear
    public void OpensWithHealthInPlaceOnlyAsToggleLeftIt(bool column, KeyMode mode, bool remembered, bool expected)
    {
        Assert.Equal(expected, Rules.OpenInPlace(column, mode, remembered));
    }

    [Theory]
    //          mode            pressed released onHealth holding expected
    [InlineData(KeyMode.Toggle, true,   false,   false,   false,  KeyAction.ShowHealth)]
    [InlineData(KeyMode.Toggle, true,   false,   true,    false,  KeyAction.ShowGear)]
    [InlineData(KeyMode.Toggle, false,  true,    true,    false,  KeyAction.None)]      // release does nothing
    [InlineData(KeyMode.Hold,   true,   false,   false,   false,  KeyAction.ShowHealth)]
    [InlineData(KeyMode.Hold,   false,  true,    true,    true,   KeyAction.ShowGear)]  // let go: back to gear
    [InlineData(KeyMode.Hold,   true,   false,   true,    false,  KeyAction.None)]      // already on Health
    [InlineData(KeyMode.Hold,   false,  true,    true,    false,  KeyAction.None)]      // the hold did not switch it
    [InlineData(KeyMode.Hold,   false,  true,    false,   true,   KeyAction.None)]      // clicked Gear while holding
    [InlineData(KeyMode.Hold,   false,  false,   true,    true,   KeyAction.None)]      // still held
    public void HealthKey(KeyMode mode, bool pressed, bool released, bool onHealth, bool holding, KeyAction expected)
    {
        Assert.Equal(expected, Rules.OnKey(mode, pressed, released, onHealth, holding));
    }

    [Theory]
    [InlineData(30.0f, TemperatureBand.Cold)]
    [InlineData(34.9f, TemperatureBand.Cold)]
    [InlineData(35.0f, TemperatureBand.Cool)]
    [InlineData(36.1f, TemperatureBand.Cool)]
    [InlineData(36.2f, TemperatureBand.Normal)]
    [InlineData(36.6f, TemperatureBand.Normal)]   // EFT's resting temperature
    [InlineData(37.0f, TemperatureBand.Normal)]
    [InlineData(37.2f, TemperatureBand.Warm)]
    [InlineData(38.0f, TemperatureBand.Hot)]
    [InlineData(39.0f, TemperatureBand.Fever)]
    [InlineData(42.0f, TemperatureBand.Fever)]
    public void TemperatureBands(float celsius, TemperatureBand expected)
    {
        Assert.Equal(expected, Rules.TemperatureBandOf(celsius));
    }
}

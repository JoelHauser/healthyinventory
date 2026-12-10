using System.Reflection;

namespace HealthyInventory.Tests;

/// <summary>
/// The plugin compiles against the game's types, so typed members are checked by the build. These
/// tests cover what the compiler cannot: the parameter names Harmony binds patch arguments by, and
/// the shape of the lifecycle the design depends on. They read the game's interop assemblies
/// (SPT 5, EFT 1.3.5 on IL2CPP) as metadata only.
///
/// In the interop every game field is a property of the same name, interfaces are plain classes
/// (a type no longer "implements" them in C#), and delegates and tasks are Il2CppSystem types.
///
/// Set SPT5_PATH to an SPT 5 install that has been launched once (BepInEx\interop exists), or
/// HI_INTEROP to its BepInEx\interop folder.
/// </summary>
public sealed class GameAssemblyTests : IDisposable
{
    private readonly MetadataLoadContext _mlc;
    private readonly Assembly _game;

    private const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    public GameAssemblyTests()
    {
        string? interop = Environment.GetEnvironmentVariable("HI_INTEROP");
        string? spt = Environment.GetEnvironmentVariable("SPT5_PATH");
        if (string.IsNullOrEmpty(interop) && !string.IsNullOrEmpty(spt)) interop = Path.Combine(spt, "BepInEx", "interop");
        if (string.IsNullOrEmpty(interop) || !File.Exists(Path.Combine(interop, "Assembly-CSharp.dll")))
            throw new InvalidOperationException(
                "Set SPT5_PATH to an SPT 5 install launched once (it needs BepInEx\\interop), or HI_INTEROP to that folder.");

        string root = Path.GetFullPath(Path.Combine(interop, "..", ".."));
        var paths = Directory.GetFiles(interop, "*.dll")
            .Concat(Directory.GetFiles(Path.Combine(root, "BepInEx", "core"), "*.dll"))
            .Concat(Directory.GetFiles(Path.GetDirectoryName(typeof(object).Assembly.Location)!, "*.dll"))
            .GroupBy(Path.GetFileName).Select(g => g.First());
        _mlc = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Private.CoreLib");
        _game = _mlc.LoadFromAssemblyPath(Path.Combine(interop, "Assembly-CSharp.dll"));
    }

    public void Dispose() => _mlc.Dispose();

    private Type T(string name) => _game.GetType(name, throwOnError: true)!;

    /// <summary>A game field's type: in the interop the field is a property of the same name.</summary>
    private Type FieldType(string type, string name) =>
        T(type).GetField(name, All)?.FieldType
        ?? T(type).GetProperty(name, All)?.PropertyType
        ?? throw new Xunit.Sdk.XunitException($"{type}.{name} not found");

    [Fact]
    public void TheAssemblyIsTheInteropOne()
    {
        // The interop assembly keeps BSG's names; a wrong file fails here first.
        Assert.NotNull(_game.GetType("EFT.UI.ItemsPanel"));
        Assert.NotNull(_game.GetType("EFT.UI.Health.InventoryScreenHealthPanel"));
    }

    [Theory]
    [InlineData("EFT.UI.ItemsPanel", "_currentTab", "EFT.UI.ItemsPanel+EItemsTab")]
    [InlineData("EFT.UI.ItemsPanel", "_health", "EFT.HealthSystem.IHealthController")]
    [InlineData("EFT.UI.ItemsPanel", "_inventory", "EFT.InventoryLogic.Inventory")]
    [InlineData("EFT.UI.ItemsPanel", "_skills", "EFT.SkillManager")]
    [InlineData("EFT.UI.InventoryScreen", "_lootItem", "EFT.InventoryLogic.CompoundItem")]
    [InlineData("EFT.UI.Health.HealthParameterPanel", "_defaultColor", "UnityEngine.Color")]
    [InlineData("EFT.UI.Health.HealthParameterPanel", "_currentValue", "TMPro.TMP_Text")]
    [InlineData("EFT.UI.Health.InventoryScreenHealthPanel", "_parametersPanel", "EFT.UI.Health.HealthParametersPanel")]
    [InlineData("EFT.UI.Health.HealthParametersPanel", "_overallHealth", "EFT.UI.Health.BuffableHealthParameterPanel")]
    [InlineData("EFT.UI.Health.HealthParametersPanel", "_hydration", "EFT.UI.Health.BuffableHealthParameterPanel")]
    [InlineData("EFT.UI.Health.HealthParametersPanel", "_energy", "EFT.UI.Health.BuffableHealthParameterPanel")]
    [InlineData("EFT.UI.Health.HealthParametersPanel", "_temperature", "EFT.UI.Health.BuffableHealthParameterPanel")]
    [InlineData("EFT.UI.Health.HealthParametersPanel", "_poisoning", "EFT.UI.Health.HealthParameterPanel")]
    [InlineData("EFT.UI.Health.HealthParametersPanel", "_radiation", "EFT.UI.Health.HealthParameterPanel")]
    [InlineData("EFT.UI.Health.HealthParametersPanel", "_bloodPressure", "EFT.UI.Health.HealthParameterPanel")]
    public void GameFieldsTheModReadsExistWithTheirTypes(string type, string field, string fieldType)
    {
        Assert.Equal(fieldType, FieldType(type, field).FullName);
    }

    [Fact]
    public void ScreenShowTakesTheControllerByTheNameThePrefixUses()
    {
        var show = T("EFT.UI.InventoryScreen").GetMethods(All)
            .Single(m => m.Name == "Show" && m.GetParameters().Length == 1);
        var p = show.GetParameters()[0];
        Assert.Equal("controller", p.Name);
        Assert.Equal("EFT.UI.InventoryScreen+InventoryScreenController", p.ParameterType.FullName);
    }

    [Fact]
    public void ScreenCloseIsDeclaredOnInventoryScreen()
    {
        Assert.Contains(T("EFT.UI.InventoryScreen").GetMethods(All), m => m.Name == "Close" && m.GetParameters().Length == 0);
    }

    [Fact]
    public void UpdateEquipmentIsUniqueAndHasAnInRaidParameter()
    {
        var m = T("EFT.UI.ItemsPanel").GetMethods(All).Where(x => x.Name == "UpdateEquipment").ToArray();
        Assert.Single(m);
        var p = m[0].GetParameters();
        Assert.Contains(p, x => x.Name == "inRaid" && x.ParameterType.FullName == "System.Boolean");
        Assert.Equal("Il2CppSystem.Threading.Tasks.Task", m[0].ReturnType.FullName);
    }

    [Fact]
    public void TheRaidControllerIsItsOwnTypeAndTheOthersAreNotIt()
    {
        var raid = T("EFT.UI.InventoryScreen+RaidInventoryScreenController");
        foreach (var other in new[] { "LobbyInventoryScreenController", "HideoutInventoryScreenController", "MatchmakingInventoryScreenController" })
            Assert.False(raid.IsAssignableFrom(T("EFT.UI.InventoryScreen+" + other)), other);
    }

    [Fact]
    public void ScavengerScreenIsNotAnInventoryScreen()
    {
        // Its ItemsPanel is a different object; the screen check keeps it vanilla.
        Assert.False(T("EFT.UI.InventoryScreen").IsAssignableFrom(T("EFT.UI.ScavengerInventoryScreen")));
    }

    [Theory]
    [InlineData("_healthPanel", "EFT.UI.Health.InventoryScreenHealthPanel")]
    [InlineData("_simpleStashPanel", "EFT.UI.SimpleStashPanel")]
    [InlineData("_complexStashPanel", "EFT.UI.DragAndDrop.ComplexStashPanel")]
    [InlineData("_equipmentPanel", "EFT.UI.EquipmentTab")]
    public void ItemsPanelHoldsBothColumnsContents(string field, string type)
    {
        Assert.Equal(type, FieldType("EFT.UI.ItemsPanel", field).FullName);
    }

    [Fact]
    public void TreatmentGoesThroughTheHealthControllersOwnChecks()
    {
        // HealthBarButton is the drop target on each body part; it must still be the game's drop
        // handler for the reused panel to keep medical drag-and-drop. Interop interfaces are classes,
        // so the handler shows as its OnDrop method rather than as an implemented interface.
        var b = T("EFT.UI.Health.HealthBarButton");
        Assert.Contains(b.GetMethods(BindingFlags.Instance | BindingFlags.Public), m =>
            m.Name == "OnDrop" && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType.FullName == "UnityEngine.EventSystems.PointerEventData");
        var ihc = T("EFT.HealthSystem.IHealthController");
        var all = ihc.GetMethods().Select(m => m.Name).ToHashSet();
        Assert.Contains("CanApplyItem", all);
        Assert.Contains("ApplyItem", all);
    }

    [Fact]
    public void UIElementLetsAnyoneAddADisposable()
    {
        var m = T("EFT.UI.UIElement").GetMethods(BindingFlags.Instance | BindingFlags.Public)
            .Where(x => x.Name == "AddDisposable" && x.GetParameters().Length == 1)
            .Select(x => x.GetParameters()[0].ParameterType.FullName);
        Assert.Contains("Il2CppSystem.Action", m);
    }
}

using System.Reflection;
using HomeAssistantCommandPalette.Models;
using HomeAssistantCommandPalette.Pages;
using HomeAssistantCommandPalette.Pages.Domains.IconPipeline;
using HomeAssistantCommandPalette.Services;
using HomeAssistantCommandPalette.Tests.Fakes;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace HomeAssistantCommandPalette.Tests;

public class MdiIconsTests
{
    private static readonly RegistryIconRules Rules = new(IconRegistrations.Configure);

    private static string? PathFor(string entityId, string state, string icon)
    {
        HaEntity entity = TestEntities.Make(entityId, state, attributes: new Dictionary<string, object?> { ["icon"] = icon });
        return MdiIcons.TryGetPath(MdiIcons.ReportedIcon(entity), entity, Rules.Resolve(entity));
    }

    [Theory]
    [InlineData("sensor.x", "12", "#178CFB")]
    [InlineData("sensor.x", "unavailable", "#888888")]
    [InlineData("light.x", "on", "#FECF02")]
    [InlineData("light.x", "off", "#178CFB")]
    public void Entity_icon_is_written_with_the_state_color(string entityId, string state, string color)
    {
        var svg = File.ReadAllText(PathFor(entityId, state, "mdi:home-lightning-bolt")!);
        Assert.Contains($"fill=\"{color}\"", svg);
        System.Xml.Linq.XDocument.Parse(svg);
    }

    [Fact]
    public void Icon_setting_accepts_lines_semicolons_and_bare_names()
    {
        var icons = HaSettings.ParseEntityIcons("sensor.a = mdi:flash\r\nsensor.b=desktop-tower; light.c = mdi:lamp\n# note = x\nbroken\nsensor.d =");
        Assert.Equal(3, icons.Count);
        Assert.Equal("mdi:flash", icons["sensor.a"]);
        Assert.Equal("mdi:desktop-tower", icons["sensor.b"]);
        Assert.Equal("mdi:lamp", icons["light.c"]);
    }

    [Fact]
    public void Chosen_icon_wins_and_a_typo_falls_back_to_the_reported_one()
    {
        HaEntity entity = TestEntities.Make("sensor.x", "12", attributes: new Dictionary<string, object?> { ["icon"] = "mdi:home" });
        string PathWith(string? chosen) => new CompositeIconResolver(
            Rules, new HaClientAssetFetcher(new RecordingHaClient()), _ => chosen).Resolve(entity).Light!.Icon;

        Assert.EndsWith("flash-178CFB.svg", PathWith("mdi:flash"));
        Assert.EndsWith("home-178CFB.svg", PathWith("mdi:typo-here"));
        Assert.EndsWith("home-178CFB.svg", PathWith(null));
    }

    [Fact]
    public void Changing_the_setting_updates_a_pinned_item_in_place()
    {
        var settings = new HaSettings();
        var client = new RecordingHaClient();
        client.Entities.Add(TestEntities.Make("sensor.x", "12"));
        var resolver = new CompositeIconResolver(Rules, new HaClientAssetFetcher(client), settings.IconFor);
        var page = new EntityListPage(settings, client, resolver, title: "All", id: "ha.entities");
        var item = page.TryCreateItemForCommandId(EntityListPage.EntityCommandId("sensor.x"))!;

        var field = typeof(HaSettings).GetField("_entityIconsSetting", BindingFlags.NonPublic | BindingFlags.Instance)!;
        ((TextSetting)field.GetValue(settings)!).Value = "sensor.x = mdi:flash";
        client.RaiseStateChanged(null);

        Assert.EndsWith("flash-178CFB.svg", item.Icon!.Light!.Icon);
    }

    [Theory]
    [InlineData("mdi:not-a-real-icon")]
    [InlineData("mdi:..\\..\\evil")]
    [InlineData("custom:thing")]
    [InlineData("")]
    public void Unknown_icons_fall_back_to_the_baked_one(string icon)
        => Assert.Null(PathFor("sensor.x", "12", icon));
}

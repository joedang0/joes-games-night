using System.Text.Json;

namespace TheHaunting.Tests;

public class TvDisplayTests
{
    [Fact]
    public void A_tv_copying_the_deck_becomes_the_only_screen_at_1080p()
    {
        var plan = TvDisplay.Plan(Json(Panel(), Tv(mode: "4k", scale: 1.35)))!;

        Assert.Equal(["output.HDMI-A-1.enable", "output.HDMI-A-1.mode.1920x1080@60", "output.HDMI-A-1.position.0,0",
            "output.HDMI-A-1.scale.1", "output.eDP-1.disable"], plan.Fill);
    }

    [Fact]
    public void The_deck_screen_goes_back_the_right_way_up()
    {
        var plan = TvDisplay.Plan(Json(Panel(), Tv(mode: "4k", scale: 1.35)))!;

        Assert.Equal(["output.eDP-1.enable", "output.eDP-1.mode.800x1280@60", "output.eDP-1.position.0,0",
            "output.eDP-1.scale.1", "output.eDP-1.rotation.right", "output.eDP-1.priority.1"], plan.RestorePanel);
        Assert.Contains("output.HDMI-A-1.mode.3840x2160@60", plan.Restore);
        Assert.Contains("output.HDMI-A-1.scale.1.35", plan.Restore);
    }

    [Fact]
    public void A_copied_screen_is_unlinked_then_linked_again()
    {
        var plan = TvDisplay.Plan(Json(Panel(), Tv(mode: "4k", copies: 1)))!;

        Assert.Contains("output.HDMI-A-1.mirror.none", plan.Fill);
        Assert.Contains("output.HDMI-A-1.mirror.eDP-1", plan.Restore);
    }

    [Fact]
    public void A_tv_that_is_already_filled_is_left_alone() =>
        Assert.Null(TvDisplay.Plan(Json(Panel(enabled: false), Tv(mode: "hd"))));

    [Fact]
    public void Nothing_changes_without_exactly_one_tv_that_can_do_1080p()
    {
        Assert.Null(TvDisplay.Plan(Json(Panel())));
        Assert.Null(TvDisplay.Plan(Json(Tv(mode: "4k"))));
        Assert.Null(TvDisplay.Plan(Json(Panel(), Tv(mode: "4k"), Tv(mode: "4k", name: "DP-1"))));
        Assert.Null(TvDisplay.Plan(Json(Panel(), Tv(mode: "4k", connected: false))));
        Assert.Null(TvDisplay.Plan(Json(Panel(), Screen("HDMI-A-1", [Mode("small", 1280, 720, 60)], "small"))));
    }

    static string Json(params object[] screens) => JsonSerializer.Serialize(new { outputs = screens });

    static object Panel(bool enabled = true) =>
        Screen("eDP-1", [Mode("deck", 800, 1280, 60.004)], "deck", id: 1, enabled: enabled, rotation: 8, priority: 1);

    static object Tv(string mode, double scale = 1, int copies = 0, bool connected = true, string name = "HDMI-A-1") =>
        Screen(name, [Mode("4k", 3840, 2160, 60), Mode("hd", 1920, 1080, 59.94)], mode, id: 2, connected: connected, scale: scale, copies: copies, priority: 2);

    static object Mode(string id, int width, int height, double refreshRate) => new { id, size = new { width, height }, refreshRate };

    static object Screen(string name, object[] modes, string mode, int id = 2, bool enabled = true, bool connected = true,
        int rotation = 1, double scale = 1, int copies = 0, int priority = 0) => new
        {
            id, name, enabled, connected, rotation, scale, priority, modes,
            currentModeId = mode, replicationSource = copies, pos = new { x = 0, y = 0 }
        };
}

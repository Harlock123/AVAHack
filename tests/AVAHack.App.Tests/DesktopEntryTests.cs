using AVAHack.App.Desktop;

namespace AVAHack.App.Tests;

public sealed class DesktopEntryTests : IDisposable
{
    private readonly string _home = Path.Combine(Path.GetTempPath(), "avahack-desktop-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_home))
            Directory.Delete(_home, true);
    }

    [Theory]
    [InlineData("install-desktop", true)]
    [InlineData("UNINSTALL-DESKTOP", true)]
    [InlineData("--version", false)]
    public void Only_its_own_commands_are_taken(string arg, bool expected) =>
        Assert.Equal(expected, DesktopEntry.IsCommand([arg]));

    [Fact]
    public void The_entry_names_the_window_class_the_app_really_has() =>
        // Avalonia's X11 WM_CLASS is the assembly's name: the dock matches the window to the entry by it.
        Assert.Equal(DesktopEntry.WindowClass, typeof(App).Assembly.GetName().Name);

    [Fact]
    public void The_icon_install_desktop_writes_is_in_the_program()
    {
        using var png = typeof(App).Assembly.GetManifestResourceStream("AppIcon.png");
        Assert.NotNull(png);
        Assert.True(png.Length > 1000);
    }

    [Fact]
    public void Data_home_follows_xdg_and_falls_back_to_local_share()
    {
        Assert.Equal("/data", DesktopEntry.DataHome("/data", "/home/u"));
        Assert.Equal(Path.Combine("/home/u", ".local", "share"), DesktopEntry.DataHome(null, "/home/u"));

        // The spec says a relative XDG_DATA_HOME is invalid and must be ignored.
        Assert.Equal(Path.Combine("/home/u", ".local", "share"), DesktopEntry.DataHome("relative", "/home/u"));
    }

    [Fact]
    public void Exec_quotes_what_the_spec_says_to()
    {
        Assert.Equal("\"/opt/CC Re/app\"", DesktopEntry.Quote("/opt/CC Re/app"));
        Assert.Equal("\"/opt/100%%/app\"", DesktopEntry.Quote("/opt/100%/app"));
        Assert.Equal("\"/opt/\\\\$x/app\"", DesktopEntry.Quote("/opt/$x/app"));
    }

    [Fact]
    public void Install_writes_the_entry_and_icon_and_uninstall_takes_them_away()
    {
        var written = DesktopEntry.Install(_home, "/opt/avahack/AVAHack", [0x89, 0x50, 0x4E, 0x47]);

        Assert.Equal([DesktopEntry.EntryPath(_home), DesktopEntry.IconPath(_home)], written);

        var text = File.ReadAllText(written[0]);
        Assert.Contains("Exec=\"/opt/avahack/AVAHack\"\n", text);
        Assert.Contains($"Icon={DesktopEntry.IconPath(_home)}\n", text);
        Assert.Contains("StartupWMClass=AVAHack\n", text);
        Assert.DoesNotContain("\r", text);
        Assert.Equal(4, File.ReadAllBytes(written[1]).Length);

        Assert.Equal(written, DesktopEntry.Uninstall(_home));
        Assert.Empty(DesktopEntry.Uninstall(_home));
    }
}

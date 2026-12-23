using System.Drawing;
using QuickReader.Core;
using WinForms = System.Windows.Forms;

namespace QuickReader.App;

public sealed class TrayIcon : IDisposable
{
    private readonly WinForms.NotifyIcon _icon;

    private readonly WinForms.ToolStripMenuItem _profiles = new();

    public TrayIcon(Action read, Action settings, Action exit, Func<AppSettings> current, Action<string> chooseProfile)
    {
        var menu = new WinForms.ContextMenuStrip();
        var start = menu.Items.Add("", null, (_, _) => read());
        menu.Items.Add(_profiles);
        var open = menu.Items.Add("", null, (_, _) => settings());
        open.Font = new Font(open.Font, FontStyle.Bold); // domyślne działanie dwukliku
        menu.Items.Add(new WinForms.ToolStripSeparator());
        var quit = menu.Items.Add("", null, (_, _) => exit());
        menu.Opening += (_, _) => Fill();
        Fill();

        _icon = new WinForms.NotifyIcon { Icon = Draw(), Text = "Quick Reader", ContextMenuStrip = menu, Visible = true };
        _icon.DoubleClick += (_, _) => settings();

        // Przy każdym otwarciu od nowa, bo profile i język mogły się zmienić.
        void Fill()
        {
            start.Text = Texts.MenuRead;
            _profiles.Text = Texts.MenuProfile;
            open.Text = Texts.MenuSettings;
            quit.Text = Texts.MenuExit;
            FillProfiles(current(), chooseProfile);
        }
    }

    private void FillProfiles(AppSettings settings, Action<string> choose)
    {
        _profiles.DropDownItems.Clear();
        foreach (var profile in settings.Profiles)
        {
            // Podwojony & to zwykły znak, a nie skrót menu.
            var item = new WinForms.ToolStripMenuItem($"{profile.Name.Replace("&", "&&")}  ({Texts.Speed(profile.WordsPerMinute)})")
            {
                Checked = profile.Name == settings.ActiveProfile,
            };
            item.Click += (_, _) => choose(profile.Name);
            _profiles.DropDownItems.Add(item);
        }
    }

    public void Notify(string text) => _icon.ShowBalloonTip(4000, "Quick Reader", text, WinForms.ToolTipIcon.None);

    /// <summary>Trzy wiersze tekstu z podświetlonym fragmentem środkowego.</summary>
    private static Icon Draw()
    {
        using var bitmap = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.Clear(Color.FromArgb(32, 34, 40));
            g.FillRectangle(Brushes.Gray, 4, 6, 24, 4);
            g.FillRectangle(Brushes.Gray, 4, 14, 24, 4);
            g.FillRectangle(Brushes.Gold, 10, 13, 12, 6);
            g.FillRectangle(Brushes.Gray, 4, 22, 24, 4);
        }
        return Icon.FromHandle(bitmap.GetHicon()); // jedna ikona na cały czas działania programu
    }

    public void Dispose() => _icon.Dispose();
}

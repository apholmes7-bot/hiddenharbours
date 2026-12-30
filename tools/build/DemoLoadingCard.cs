// Windows demo entry point. Built separately from Unity by PlayerBuild.
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

internal sealed class DemoLoadingCard : Form
{
    const string Title = "Red Skies At Night";
    int phase;

    DemoLoadingCard()
    {
        Text = Title;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(560, 240);
        BackColor = Color.FromArgb(12, 24, 38);
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        Click += delegate { Close(); };
    }

    protected override bool ShowWithoutActivation { get { return true; } }

    protected override void OnPaint(PaintEventArgs e)
    {
        const TextFormatFlags centre = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter;
        using (var title = new Font("Georgia", 34, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var caption = new Font("Segoe UI", 17, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var light = new SolidBrush(Color.FromArgb(216, 150, 115)))
        using (var rule = new Pen(light, 2))
        {
            TextRenderer.DrawText(e.Graphics, Title, title, new Rectangle(0, 48, Width, 64),
                Color.FromArgb(239, 233, 218), centre);
            e.Graphics.DrawLine(rule, 116, 124, Width - 116, 124);
            TextRenderer.DrawText(e.Graphics, "Loading", caption, new Rectangle(0, 134, Width, 38),
                Color.FromArgb(215, 218, 215), centre);
            for (int i = 0; i < 3; i++)
                e.Graphics.FillEllipse(i == phase ? light : Brushes.SlateGray, Width / 2 - 17 + i * 14, 180, 6, 6);
        }
    }

    [STAThread]
    static int Main(string[] args)
    {
        // Keep the original quoting on all player flags. Only argv[0] changes.
        string command = Environment.CommandLine.TrimStart();
        int end = command[0] == '"' ? command.IndexOf('"', 1) + 1 : command.IndexOfAny(new[] { ' ', '\t' });
        string directory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Player");
        var start = new ProcessStartInfo(Path.Combine(directory, Path.GetFileName(Application.ExecutablePath)),
            end > 0 ? command.Substring(end).TrimStart() : "")
        {
            WorkingDirectory = directory, UseShellExecute = false
        };
        bool interactive = !Array.Exists(args, a => a == "-batchmode" || a == "-nographics");
        string token = Guid.NewGuid().ToString("N");
        using (var ready = new EventWaitHandle(false, EventResetMode.ManualReset, @"Local\RedSkiesTitle-" + token))
        using (var card = interactive ? new DemoLoadingCard() : null)
        {
            if (interactive)
            {
                start.EnvironmentVariables["RED_SKIES_SPLASH"] = token;
                card.Show();
                card.Refresh();
            }
            using (var player = Process.Start(start))
            {
                if (interactive)
                {
                    using (var timer = new System.Windows.Forms.Timer { Interval = 250 })
                    {
                        timer.Tick += delegate
                        {
                            if (player.HasExited || ready.WaitOne(0)) { card.Close(); return; }
                            card.phase = (card.phase + 1) % 3;
                            card.Invalidate();
                        };
                        timer.Start();
                        Application.Run(card);
                    }
                }
                // Preserve the player lifetime and its real exit status for the build check.
                player.WaitForExit();
                return player.ExitCode;
            }
        }
    }
}

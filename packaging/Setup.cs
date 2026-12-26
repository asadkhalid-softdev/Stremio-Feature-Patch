using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: AssemblyTitle("Stremio Feature Patch")]
[assembly: AssemblyVersion("0.1.0.0")]

class Setup : Form
{
    readonly TextBox output = new TextBox {
        Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
        Bounds = new Rectangle(20, 130, 530, 180), BackColor = Color.White,
        Text = "Check setup first. Applying the patch backs up and updates Stremio shortcuts and enables local WebView debugging when launched. Restore shortcuts to disable the patch."
    };

    Setup()
    {
        Text = "Stremio Feature Patch 0.1.0";
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(570, 330);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Controls.Add(new Label {
            Bounds = new Rectangle(20, 16, 530, 52),
            Text = "Unofficial patch for Stremio 5 on Windows x64  |  Node.js included\r\nDiscover filters, Library controls and local SRT subtitles"
        });
        Controls.Add(output);
        AddAction(20, "Check setup", "-Check");
        AddAction(200, "Apply patch", "");
        AddAction(380, "Restore shortcuts", "-Restore");
        FormClosing += (s, e) => { if (!Enabled) e.Cancel = true; };
    }

    void AddAction(int x, string title, string option)
    {
        var button = new Button { Text = title, Bounds = new Rectangle(x, 74, 170, 38) };
        button.Click += async (sender, args) => {
            Enabled = false;
            output.Text = title + "...";
            try {
                string log = "";
                int code = await Task.Run(() => Run(option, out log));
                output.Text = (code == 0 ? "Completed" : "Failed") + "\r\n" + log;
                output.SelectionStart = output.TextLength;
                output.ScrollToCaret();
            } catch (Exception ex) { output.Text = ex.Message; }
            finally { Enabled = true; }
        };
        Controls.Add(button);
    }

    static int Run(string option, out string log)
    {
        string dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try {
            string zip = Path.Combine(dir, "patch.zip");
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("patch.zip"))
            using (var file = File.Create(zip)) stream.CopyTo(file);
            ZipFile.ExtractToDirectory(zip, dir);
            var info = new ProcessStartInfo {
                FileName = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"),
                Arguments = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -File Patch-Stremio.ps1 " + option,
                WorkingDirectory = dir, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true
            };
            using (var p = Process.Start(info)) {
                var errors = p.StandardError.ReadToEndAsync();
                log = p.StandardOutput.ReadToEnd() + errors.Result;
                p.WaitForExit();
                return p.ExitCode;
            }
        } finally { Directory.Delete(dir, true); }
    }

    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length != 0) {
            if (args.Length != 1 || args[0] != "--check") return 2;
            string log;
            try { return Run("-Check", out log); }
            catch (Exception) { return 1; }
        }
        Application.EnableVisualStyles();
        Application.Run(new Setup());
        return 0;
    }
}

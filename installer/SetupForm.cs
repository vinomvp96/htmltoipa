using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace HtmlToIpaSetup
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static void Main(string[] args)
        {
            if (Environment.OSVersion.Version.Major >= 6)
                SetProcessDPIAware();

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (args.Length > 0 && args[0].Equals("/uninstall", StringComparison.OrdinalIgnoreCase))
            {
                RunUninstall();
                return;
            }

            Application.Run(new SetupForm());
        }

        private static void RunUninstall()
        {
            var res = MessageBox.Show(
                "Apakah Anda yakin ingin menghapus HTML to IPA Converter?",
                "Uninstall HTML to IPA Converter",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (res != DialogResult.Yes) return;

            try
            {
                string installDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Programs", "HtmlToIpa");

                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\HtmlToIpa"))
                {
                    if (key != null)
                    {
                        var loc = key.GetValue("InstallLocation") as string;
                        if (!string.IsNullOrWhiteSpace(loc))
                            installDir = loc;
                    }
                }

                string desktopLnk = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    "HTML to IPA Converter.lnk");
                if (File.Exists(desktopLnk)) File.Delete(desktopLnk);

                string startMenuDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
                    "Programs", "HTML to IPA Converter");
                if (Directory.Exists(startMenuDir)) Directory.Delete(startMenuDir, true);

                Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\HtmlToIpa", false);

                // Delete install directory via delayed cmd so running uninstaller can exit first
                if (Directory.Exists(installDir))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = "/c ping 127.0.0.1 -n 2 > nul & rmdir /s /q \"" + installDir + "\"",
                        CreateNoWindow = true,
                        UseShellExecute = false
                    });
                }

                MessageBox.Show("HTML to IPA Converter berhasil dihapus.", "Uninstall Selesai",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal uninstall: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    public class SetupForm : Form
    {
        private TextBox txtInstallDir;
        private CheckBox chkDesktopShortcut;
        private CheckBox chkStartMenuShortcut;
        private CheckBox chkLaunchAfter;
        private ProgressBar progressBar;
        private Label lblStatus;
        private Button btnInstall;
        private Button btnCancel;

        public SetupForm()
        {
            InitializeUi();
        }

        private void InitializeUi()
        {
            Text = "Setup - HTML to IPA Converter";
            Size = new Size(540, 380);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(24, 26, 32);
            ForeColor = Color.FromArgb(235, 238, 245);
            Font = new Font("Segoe UI", 9.5f);

            var lblTitle = new Label
            {
                Text = "HTML to IPA Converter Setup",
                Font = new Font("Segoe UI", 14.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(110, 180, 255),
                Location = new Point(22, 18),
                AutoSize = true
            };
            Controls.Add(lblTitle);

            var lblSub = new Label
            {
                Text = "Wizard ini akan menginstal HTML to IPA Converter v1.0.0 di komputer Anda.",
                ForeColor = Color.FromArgb(165, 172, 188),
                Location = new Point(24, 50),
                AutoSize = true
            };
            Controls.Add(lblSub);

            var lblFolder = new Label
            {
                Text = "Folder Tujuan Instalasi:",
                Location = new Point(24, 92),
                AutoSize = true
            };
            Controls.Add(lblFolder);

            txtInstallDir = new TextBox
            {
                Location = new Point(24, 116),
                Width = 385,
                BackColor = Color.FromArgb(18, 20, 25),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Text = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Programs", "HtmlToIpa")
            };
            Controls.Add(txtInstallDir);

            var btnBrowse = new Button
            {
                Text = "Browse...",
                Location = new Point(418, 115),
                Size = new Size(84, 26),
                BackColor = Color.FromArgb(52, 58, 72),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnBrowse.Click += (s, e) =>
            {
                using (var dlg = new FolderBrowserDialog())
                {
                    dlg.SelectedPath = txtInstallDir.Text;
                    if (dlg.ShowDialog() == DialogResult.OK)
                        txtInstallDir.Text = Path.Combine(dlg.SelectedPath, "HtmlToIpa");
                }
            };
            Controls.Add(btnBrowse);

            chkDesktopShortcut = new CheckBox
            {
                Text = "Buat shortcut di Desktop",
                Location = new Point(24, 158),
                AutoSize = true,
                Checked = true
            };
            Controls.Add(chkDesktopShortcut);

            chkStartMenuShortcut = new CheckBox
            {
                Text = "Buat shortcut di Start Menu",
                Location = new Point(24, 184),
                AutoSize = true,
                Checked = true
            };
            Controls.Add(chkStartMenuShortcut);

            chkLaunchAfter = new CheckBox
            {
                Text = "Jalankan HTML to IPA Converter setelah selesai instalasi",
                Location = new Point(24, 210),
                AutoSize = true,
                Checked = true
            };
            Controls.Add(chkLaunchAfter);

            progressBar = new ProgressBar
            {
                Location = new Point(24, 252),
                Size = new Size(478, 14),
                Minimum = 0,
                Maximum = 100
            };
            Controls.Add(progressBar);

            lblStatus = new Label
            {
                Text = "Siap untuk menginstal.",
                ForeColor = Color.FromArgb(165, 172, 188),
                Location = new Point(24, 272),
                AutoSize = true
            };
            Controls.Add(lblStatus);

            btnInstall = new Button
            {
                Text = "Install",
                Location = new Point(316, 298),
                Size = new Size(92, 32),
                BackColor = Color.FromArgb(46, 125, 246),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            btnInstall.FlatAppearance.BorderSize = 0;
            btnInstall.Click += BtnInstall_Click;
            Controls.Add(btnInstall);

            btnCancel = new Button
            {
                Text = "Batal",
                Location = new Point(416, 298),
                Size = new Size(86, 32),
                BackColor = Color.FromArgb(52, 58, 72),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnCancel.Click += (s, e) => Close();
            Controls.Add(btnCancel);
        }

        private void BtnInstall_Click(object sender, EventArgs e)
        {
            string installDir = txtInstallDir.Text.Trim();
            if (string.IsNullOrWhiteSpace(installDir))
            {
                MessageBox.Show("Folder tujuan instalasi tidak boleh kosong.", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            btnInstall.Enabled = false;
            btnCancel.Enabled = false;

            try
            {
                lblStatus.Text = "Membuat direktori instalasi...";
                progressBar.Value = 15;
                Application.DoEvents();

                Directory.CreateDirectory(installDir);
                Directory.CreateDirectory(Path.Combine(installDir, "ios-template"));

                lblStatus.Text = "Mengekstrak HtmlToIpa.exe dan file pendukung...";
                progressBar.Value = 45;
                Application.DoEvents();

                string exePath = Path.Combine(installDir, "HtmlToIpa.exe");
                ExtractResource("HtmlToIpa.exe", exePath);
                ExtractResource("README.md", Path.Combine(installDir, "README.md"));
                ExtractResource("AppDelegate.swift", Path.Combine(installDir, "ios-template", "AppDelegate.swift"));

                // Copy self as uninstaller
                string uninstallExe = Path.Combine(installDir, "Uninstall.exe");
                File.Copy(Assembly.GetExecutingAssembly().Location, uninstallExe, true);

                lblStatus.Text = "Membuat shortcut & mendaftarkan aplikasi...";
                progressBar.Value = 75;
                Application.DoEvents();

                if (chkDesktopShortcut.Checked)
                {
                    string desktopLnk = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                        "HTML to IPA Converter.lnk");
                    CreateShortcut(desktopLnk, exePath, installDir, "Convert HTML to iOS IPA");
                }

                if (chkStartMenuShortcut.Checked)
                {
                    string startDir = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
                        "Programs", "HTML to IPA Converter");
                    Directory.CreateDirectory(startDir);
                    CreateShortcut(Path.Combine(startDir, "HTML to IPA Converter.lnk"), exePath, installDir, "Convert HTML to iOS IPA");
                    CreateShortcut(Path.Combine(startDir, "Uninstall.lnk"), uninstallExe, installDir, "Uninstall HTML to IPA Converter", "/uninstall");
                }

                RegisterUninstaller(installDir, exePath, uninstallExe);

                progressBar.Value = 100;
                lblStatus.Text = "Instalasi selesai!";
                Application.DoEvents();

                MessageBox.Show("HTML to IPA Converter berhasil diinstal ke:\n" + installDir,
                    "Instalasi Selesai", MessageBoxButtons.OK, MessageBoxIcon.Information);

                if (chkLaunchAfter.Checked && File.Exists(exePath))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = exePath,
                        WorkingDirectory = installDir,
                        UseShellExecute = true
                    });
                }

                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Instalasi gagal:\n" + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                btnInstall.Enabled = true;
                btnCancel.Enabled = true;
            }
        }

        private static void ExtractResource(string resourceName, string destPath)
        {
            var asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream(resourceName))
            {
                if (s == null)
                    throw new InvalidOperationException("Embedded resource not found: " + resourceName);

                using (var fs = File.Create(destPath))
                {
                    s.CopyTo(fs);
                }
            }
        }

        private static void CreateShortcut(string shortcutPath, string targetPath, string workingDir, string description, string arguments = "")
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            dynamic shell = Activator.CreateInstance(shellType);
            dynamic shortcut = shell.CreateShortcut(shortcutPath);
            shortcut.TargetPath = targetPath;
            shortcut.WorkingDirectory = workingDir;
            shortcut.Description = description;
            if (!string.IsNullOrEmpty(arguments))
                shortcut.Arguments = arguments;
            shortcut.Save();
        }

        private static void RegisterUninstaller(string installDir, string exePath, string uninstallExe)
        {
            using (var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\HtmlToIpa"))
            {
                key.SetValue("DisplayName", "HTML to IPA Converter");
                key.SetValue("DisplayVersion", "1.0.0");
                key.SetValue("Publisher", "HtmlToIpa");
                key.SetValue("InstallLocation", installDir);
                key.SetValue("DisplayIcon", exePath);
                key.SetValue("UninstallString", "\"" + uninstallExe + "\" /uninstall");
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        }
    }
}

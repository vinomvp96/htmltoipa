using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace HtmlToIpa
{
    public class MainForm : Form
    {
        private RadioButton rbSingleHtml;
        private RadioButton rbWebFolder;
        private TextBox txtSource;
        private Button btnBrowseSource;

        private TextBox txtAppName;
        private TextBox txtBundleId;
        private TextBox txtVersion;
        private TextBox txtBuild;
        private ComboBox cmbOrientation;
        private CheckBox chkFullscreen;

        private TextBox txtIcon;
        private Button btnBrowseIcon;

        private TextBox txtTemplateIpa;
        private Button btnBrowseTemplate;

        private TextBox txtOutputIpa;
        private Button btnBrowseOutput;

        private CheckBox chkUseZsign;
        private TextBox txtZsignExe;
        private Button btnBrowseZsign;
        private TextBox txtP12;
        private Button btnBrowseP12;
        private TextBox txtP12Pass;
        private TextBox txtProvision;
        private Button btnBrowseProvision;
        private Panel pnlZsign;

        private Button btnBuild;
        private ProgressBar progressBar;
        private TextBox txtLog;

        public MainForm()
        {
            InitializeUi();
        }

        private void InitializeUi()
        {
            Text = "HTML to IPA Converter (Native Windows)";
            Size = new Size(760, 760);
            MinimumSize = new Size(720, 700);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(24, 26, 32);
            ForeColor = Color.FromArgb(235, 238, 245);
            Font = new Font("Segoe UI", 9.5f);

            var mainPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(18),
                AutoScroll = true
            };
            Controls.Add(mainPanel);

            int y = 10;

            var lblTitle = new Label
            {
                Text = "HTML to IPA Converter",
                Font = new Font("Segoe UI", 16f, FontStyle.Bold),
                ForeColor = Color.FromArgb(110, 180, 255),
                Location = new Point(16, y),
                AutoSize = true
            };
            mainPanel.Controls.Add(lblTitle);
            y += 32;

            var lblSubtitle = new Label
            {
                Text = "Konversi file HTML / Web App menjadi paket .ipa iOS secara native di Windows",
                ForeColor = Color.FromArgb(165, 172, 188),
                Location = new Point(18, y),
                AutoSize = true
            };
            mainPanel.Controls.Add(lblSubtitle);
            y += 30;

            // --- Source Section ---
            var grpSource = CreateGroupBox("1. Sumber HTML / Web Project", 16, y, 690, 96);
            mainPanel.Controls.Add(grpSource);

            rbSingleHtml = new RadioButton { Text = "Single HTML File (.html)", Location = new Point(14, 24), AutoSize = true, Checked = true };
            rbWebFolder = new RadioButton { Text = "Web Folder (berisi index.html)", Location = new Point(210, 24), AutoSize = true };
            rbSingleHtml.CheckedChanged += (s, e) => txtSource.Text = "";
            grpSource.Controls.Add(rbSingleHtml);
            grpSource.Controls.Add(rbWebFolder);

            txtSource = CreateTextBox(14, 54, 560);
            btnBrowseSource = CreateButton("Browse...", 584, 53, 90, 27);
            btnBrowseSource.Click += BtnBrowseSource_Click;
            grpSource.Controls.Add(txtSource);
            grpSource.Controls.Add(btnBrowseSource);
            y += 106;

            // --- Metadata Section ---
            var grpMeta = CreateGroupBox("2. Informasi Aplikasi iOS", 16, y, 690, 134);
            mainPanel.Controls.Add(grpMeta);

            grpMeta.Controls.Add(CreateLabel("App Name:", 14, 28));
            txtAppName = CreateTextBox(110, 25, 220);
            txtAppName.Text = "MyWebApp";
            grpMeta.Controls.Add(txtAppName);

            grpMeta.Controls.Add(CreateLabel("Bundle ID:", 350, 28));
            txtBundleId = CreateTextBox(430, 25, 244);
            txtBundleId.Text = "com.example.mywebapp";
            grpMeta.Controls.Add(txtBundleId);

            grpMeta.Controls.Add(CreateLabel("Version:", 14, 64));
            txtVersion = CreateTextBox(110, 61, 90);
            txtVersion.Text = "1.0.0";
            grpMeta.Controls.Add(txtVersion);

            grpMeta.Controls.Add(CreateLabel("Build:", 215, 64));
            txtBuild = CreateTextBox(260, 61, 70);
            txtBuild.Text = "1";
            grpMeta.Controls.Add(txtBuild);

            grpMeta.Controls.Add(CreateLabel("Orientation:", 350, 64));
            cmbOrientation = new ComboBox
            {
                Location = new Point(430, 61),
                Width = 140,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(36, 39, 48),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            cmbOrientation.Items.AddRange(new object[] { "Portrait", "Landscape", "All" });
            cmbOrientation.SelectedIndex = 0;
            grpMeta.Controls.Add(cmbOrientation);

            chkFullscreen = new CheckBox
            {
                Text = "Fullscreen (Hide Status Bar)",
                Location = new Point(14, 98),
                AutoSize = true
            };
            grpMeta.Controls.Add(chkFullscreen);

            grpMeta.Controls.Add(CreateLabel("App Icon:", 250, 100));
            txtIcon = CreateTextBox(320, 97, 254);
            btnBrowseIcon = CreateButton("Browse...", 584, 96, 90, 27);
            btnBrowseIcon.Click += BtnBrowseIcon_Click;
            grpMeta.Controls.Add(txtIcon);
            grpMeta.Controls.Add(btnBrowseIcon);
            y += 144;

            // --- Template & Output Section ---
            var grpPkg = CreateGroupBox("3. Base iOS Runner Template & Output", 16, y, 690, 134);
            mainPanel.Controls.Add(grpPkg);

            grpPkg.Controls.Add(CreateLabel("Template .ipa:", 14, 28));
            txtTemplateIpa = CreateTextBox(115, 25, 459);
            btnBrowseTemplate = CreateButton("Browse...", 584, 24, 90, 27);
            btnBrowseTemplate.Click += BtnBrowseTemplate_Click;
            grpPkg.Controls.Add(txtTemplateIpa);
            grpPkg.Controls.Add(btnBrowseTemplate);

            var lblTplHint = new Label
            {
                Text = "Opsional: Pilih base WKWebView .ipa agar menghasilkan binary ARM64 yang langsung bisa di-sideload ke iPhone/iPad.",
                ForeColor = Color.FromArgb(155, 165, 180),
                Font = new Font("Segoe UI", 8.25f),
                Location = new Point(115, 55),
                AutoSize = true
            };
            grpPkg.Controls.Add(lblTplHint);

            grpPkg.Controls.Add(CreateLabel("Output .ipa:", 14, 86));
            txtOutputIpa = CreateTextBox(115, 83, 459);
            txtOutputIpa.Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "MyWebApp.ipa");
            btnBrowseOutput = CreateButton("Save As...", 584, 82, 90, 27);
            btnBrowseOutput.Click += BtnBrowseOutput_Click;
            grpPkg.Controls.Add(txtOutputIpa);
            grpPkg.Controls.Add(btnBrowseOutput);
            y += 144;

            // --- Optional zsign Section ---
            chkUseZsign = new CheckBox
            {
                Text = "4. Sign .ipa di Windows menggunakan zsign.exe (Opsional)",
                Location = new Point(16, y),
                AutoSize = true
            };
            chkUseZsign.CheckedChanged += (s, e) => pnlZsign.Enabled = chkUseZsign.Checked;
            mainPanel.Controls.Add(chkUseZsign);
            y += 24;

            pnlZsign = new Panel
            {
                Location = new Point(16, y),
                Size = new Size(690, 102),
                BackColor = Color.FromArgb(30, 33, 41),
                BorderStyle = BorderStyle.FixedSingle,
                Enabled = false
            };
            mainPanel.Controls.Add(pnlZsign);

            pnlZsign.Controls.Add(CreateLabel("zsign.exe:", 10, 12));
            txtZsignExe = CreateTextBox(95, 9, 240);
            btnBrowseZsign = CreateButton("...", 340, 8, 32, 26);
            btnBrowseZsign.Click += (s, e) => PickFile(txtZsignExe, "Executable|*.exe");
            pnlZsign.Controls.Add(txtZsignExe);
            pnlZsign.Controls.Add(btnBrowseZsign);

            pnlZsign.Controls.Add(CreateLabel("Cert (.p12):", 385, 12));
            txtP12 = CreateTextBox(465, 9, 175);
            btnBrowseP12 = CreateButton("...", 645, 8, 32, 26);
            btnBrowseP12.Click += (s, e) => PickFile(txtP12, "PKCS12|*.p12");
            pnlZsign.Controls.Add(txtP12);
            pnlZsign.Controls.Add(btnBrowseP12);

            pnlZsign.Controls.Add(CreateLabel("Provision:", 10, 48));
            txtProvision = CreateTextBox(95, 45, 240);
            btnBrowseProvision = CreateButton("...", 340, 44, 32, 26);
            btnBrowseProvision.Click += (s, e) => PickFile(txtProvision, "Mobile Provision|*.mobileprovision");
            pnlZsign.Controls.Add(txtProvision);
            pnlZsign.Controls.Add(btnBrowseProvision);

            pnlZsign.Controls.Add(CreateLabel("P12 Pass:", 385, 48));
            txtP12Pass = CreateTextBox(465, 45, 212);
            txtP12Pass.UseSystemPasswordChar = true;
            pnlZsign.Controls.Add(txtP12Pass);
            y += 112;

            // --- Build Button & Progress ---
            btnBuild = new Button
            {
                Text = "Convert HTML to IPA",
                Location = new Point(16, y),
                Size = new Size(690, 40),
                BackColor = Color.FromArgb(46, 125, 246),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnBuild.FlatAppearance.BorderSize = 0;
            btnBuild.Click += BtnBuild_Click;
            mainPanel.Controls.Add(btnBuild);
            y += 48;

            progressBar = new ProgressBar
            {
                Location = new Point(16, y),
                Size = new Size(690, 14),
                Minimum = 0,
                Maximum = 100
            };
            mainPanel.Controls.Add(progressBar);
            y += 22;

            txtLog = new TextBox
            {
                Location = new Point(16, y),
                Size = new Size(690, 110),
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(16, 18, 22),
                ForeColor = Color.FromArgb(180, 230, 180),
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 8.75f)
            };
            mainPanel.Controls.Add(txtLog);
        }

        private void BtnBrowseSource_Click(object sender, EventArgs e)
        {
            if (rbSingleHtml.Checked)
            {
                PickFile(txtSource, "HTML Files|*.html;*.htm|All Files|*.*");
            }
            else
            {
                using (var dlg = new FolderBrowserDialog())
                {
                    dlg.Description = "Pilih folder web project yang berisi index.html";
                    if (dlg.ShowDialog() == DialogResult.OK)
                        txtSource.Text = dlg.SelectedPath;
                }
            }
        }

        private void BtnBrowseIcon_Click(object sender, EventArgs e)
        {
            PickFile(txtIcon, "Image Files|*.png;*.jpg;*.jpeg;*.bmp");
        }

        private void BtnBrowseTemplate_Click(object sender, EventArgs e)
        {
            PickFile(txtTemplateIpa, "iOS App Archive|*.ipa");
        }

        private void BtnBrowseOutput_Click(object sender, EventArgs e)
        {
            using (var dlg = new SaveFileDialog())
            {
                dlg.Filter = "iOS App Archive|*.ipa";
                dlg.FileName = string.IsNullOrWhiteSpace(txtAppName.Text) ? "App.ipa" : txtAppName.Text.Trim() + ".ipa";
                if (dlg.ShowDialog() == DialogResult.OK)
                    txtOutputIpa.Text = dlg.FileName;
            }
        }

        private void PickFile(TextBox target, string filter)
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Filter = filter;
                if (dlg.ShowDialog() == DialogResult.OK)
                    target.Text = dlg.FileName;
            }
        }

        private async void BtnBuild_Click(object sender, EventArgs e)
        {
            btnBuild.Enabled = false;
            progressBar.Value = 0;
            txtLog.Clear();

            var opts = new IpaBuildOptions
            {
                SourcePath = txtSource.Text.Trim(),
                IsFolder = rbWebFolder.Checked,
                AppName = txtAppName.Text.Trim(),
                BundleId = txtBundleId.Text.Trim(),
                Version = txtVersion.Text.Trim(),
                BuildNumber = txtBuild.Text.Trim(),
                Orientation = cmbOrientation.SelectedItem != null ? cmbOrientation.SelectedItem.ToString() : "Portrait",
                Fullscreen = chkFullscreen.Checked,
                IconPath = txtIcon.Text.Trim(),
                TemplateIpaPath = txtTemplateIpa.Text.Trim(),
                OutputIpaPath = txtOutputIpa.Text.Trim(),
                ZsignExePath = chkUseZsign.Checked ? txtZsignExe.Text.Trim() : null,
                P12Path = chkUseZsign.Checked ? txtP12.Text.Trim() : null,
                P12Password = chkUseZsign.Checked ? txtP12Pass.Text : null,
                MobileProvisionPath = chkUseZsign.Checked ? txtProvision.Text.Trim() : null
            };

            try
            {
                await Task.Run(() =>
                {
                    IpaBuilder.Build(
                        opts,
                        msg => BeginInvoke((Action)(() => txtLog.AppendText(msg + Environment.NewLine))),
                        pct => BeginInvoke((Action)(() => progressBar.Value = Math.Max(0, Math.Min(100, pct))))
                    );
                });

                MessageBox.Show("File .ipa berhasil dibuat!\n\nLokasi: " + opts.OutputIpaPath,
                    "Sukses", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                txtLog.AppendText("ERROR: " + ex.Message + Environment.NewLine);
                MessageBox.Show("Gagal membuat .ipa:\n" + ex.Message,
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnBuild.Enabled = true;
            }
        }

        private GroupBox CreateGroupBox(string title, int x, int y, int w, int h)
        {
            return new GroupBox
            {
                Text = title,
                Location = new Point(x, y),
                Size = new Size(w, h),
                ForeColor = Color.FromArgb(140, 195, 255),
                BackColor = Color.FromArgb(30, 33, 41)
            };
        }

        private Label CreateLabel(string text, int x, int y)
        {
            return new Label
            {
                Text = text,
                Location = new Point(x, y),
                AutoSize = true,
                ForeColor = Color.FromArgb(220, 225, 235)
            };
        }

        private TextBox CreateTextBox(int x, int y, int w)
        {
            return new TextBox
            {
                Location = new Point(x, y),
                Width = w,
                BackColor = Color.FromArgb(20, 22, 28),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
        }

        private Button CreateButton(string text, int x, int y, int w, int h)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = Color.FromArgb(52, 58, 72),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(75, 82, 98);
            return btn;
        }
    }
}

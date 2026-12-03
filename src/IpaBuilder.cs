using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;

namespace HtmlToIpa
{
    public class IpaBuildOptions
    {
        public string SourcePath { get; set; }
        public bool IsFolder { get; set; }
        public string AppName { get; set; }
        public string BundleId { get; set; }
        public string Version { get; set; }
        public string BuildNumber { get; set; }
        public string Orientation { get; set; } // Portrait, Landscape, All
        public bool Fullscreen { get; set; }
        public string IconPath { get; set; }
        public string TemplateIpaPath { get; set; }
        public string OutputIpaPath { get; set; }

        // Optional zsign integration
        public string ZsignExePath { get; set; }
        public string P12Path { get; set; }
        public string P12Password { get; set; }
        public string MobileProvisionPath { get; set; }
    }

    public static class IpaBuilder
    {
        public static void Build(IpaBuildOptions opts, Action<string> log, Action<int> progress)
        {
            ValidateOptions(opts);

            string workDir = Path.Combine(Path.GetTempPath(), "HtmlToIpa_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(workDir);

            try
            {
                string payloadDir = Path.Combine(workDir, "Payload");
                Directory.CreateDirectory(payloadDir);

                string safeAppFolderName = SanitizeFileName(opts.AppName) + ".app";
                string appDir = Path.Combine(payloadDir, safeAppFolderName);
                string executableName = SanitizeFileName(opts.AppName);

                progress(10);

                if (!string.IsNullOrWhiteSpace(opts.TemplateIpaPath))
                {
                    log("Extracting base iOS runner template: " + opts.TemplateIpaPath);
                    string templateExtract = Path.Combine(workDir, "_template");
                    ZipFile.ExtractToDirectory(opts.TemplateIpaPath, templateExtract);

                    string templatePayload = Path.Combine(templateExtract, "Payload");
                    if (!Directory.Exists(templatePayload))
                        throw new InvalidOperationException("Template .ipa does not contain a Payload/ directory.");

                    string[] appDirs = Directory.GetDirectories(templatePayload, "*.app");
                    if (appDirs.Length == 0)
                        throw new InvalidOperationException("Template .ipa does not contain any .app bundle inside Payload/.");

                    string sourceAppDir = appDirs[0];
                    Directory.Move(sourceAppDir, appDir);

                    // Remove old signature & provisioning profile so the new IPA can be re-signed cleanly
                    string oldSig = Path.Combine(appDir, "_CodeSignature");
                    if (Directory.Exists(oldSig)) Directory.Delete(oldSig, true);

                    string oldProv = Path.Combine(appDir, "embedded.mobileprovision");
                    if (File.Exists(oldProv)) File.Delete(oldProv);

                    // Detect real Mach-O executable in the template .app
                    string detectedExe = DetectMachOExecutable(appDir);
                    if (!string.IsNullOrEmpty(detectedExe))
                    {
                        executableName = detectedExe;
                        log("Detected iOS Mach-O executable: " + executableName);
                    }
                    else
                    {
                        log("Warning: No Mach-O executable found in template .app.");
                    }
                }
                else
                {
                    Directory.CreateDirectory(appDir);
                    log("No base .ipa template selected. Building standalone unsigned .ipa structure.");
                    log("Note: Without a compiled iOS Mach-O runner binary, iOS devices cannot launch the app until a runner binary is added.");
                }

                progress(35);

                // Copy HTML / Web assets into Payload/<App>.app/www
                string wwwDir = Path.Combine(appDir, "www");
                if (Directory.Exists(wwwDir))
                    Directory.Delete(wwwDir, true);
                Directory.CreateDirectory(wwwDir);

                if (opts.IsFolder)
                {
                    log("Copying web project folder into www/...");
                    CopyDirectory(opts.SourcePath, wwwDir);
                }
                else
                {
                    string targetHtml = Path.Combine(wwwDir, "index.html");
                    File.Copy(opts.SourcePath, targetHtml, true);
                    log("Copied HTML file as www/index.html");
                }

                progress(55);

                // Generate iOS App Icons if provided
                if (!string.IsNullOrWhiteSpace(opts.IconPath) && File.Exists(opts.IconPath))
                {
                    log("Generating iOS AppIcon PNGs...");
                    GenerateIosIcons(opts.IconPath, appDir);
                }

                progress(70);

                // Write Info.plist
                log("Generating Info.plist...");
                string infoPlistPath = Path.Combine(appDir, "Info.plist");
                string plistXml = BuildInfoPlist(opts, executableName);
                File.WriteAllText(infoPlistPath, plistXml, new UTF8Encoding(false));

                progress(85);

                // Package into .ipa
                string outputDir = Path.GetDirectoryName(opts.OutputIpaPath);
                if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
                    Directory.CreateDirectory(outputDir);

                string tempUnsignedIpa = Path.Combine(workDir, "unsigned.ipa");
                if (File.Exists(tempUnsignedIpa)) File.Delete(tempUnsignedIpa);

                log("Compressing Payload/ into .ipa archive...");
                CreateIpaZip(payloadDir, tempUnsignedIpa);

                // Optional signing via zsign.exe
                if (!string.IsNullOrWhiteSpace(opts.ZsignExePath) && File.Exists(opts.ZsignExePath))
                {
                    log("Signing .ipa with zsign...");
                    RunZsign(opts, tempUnsignedIpa, opts.OutputIpaPath, log);
                }
                else
                {
                    if (File.Exists(opts.OutputIpaPath))
                        File.Delete(opts.OutputIpaPath);
                    File.Move(tempUnsignedIpa, opts.OutputIpaPath);
                }

                progress(100);
                log("Done! Output saved to: " + opts.OutputIpaPath);
            }
            finally
            {
                try
                {
                    if (Directory.Exists(workDir))
                        Directory.Delete(workDir, true);
                }
                catch { /* best effort cleanup */ }
            }
        }

        private static void ValidateOptions(IpaBuildOptions opts)
        {
            if (string.IsNullOrWhiteSpace(opts.SourcePath))
                throw new ArgumentException("Please select an HTML file or web project folder.");

            if (opts.IsFolder)
            {
                if (!Directory.Exists(opts.SourcePath))
                    throw new DirectoryNotFoundException("Web folder not found: " + opts.SourcePath);
                if (!File.Exists(Path.Combine(opts.SourcePath, "index.html")))
                    throw new FileNotFoundException("Selected folder must contain an index.html file.");
            }
            else if (!File.Exists(opts.SourcePath))
            {
                throw new FileNotFoundException("HTML file not found: " + opts.SourcePath);
            }

            if (string.IsNullOrWhiteSpace(opts.AppName))
                throw new ArgumentException("App Name is required.");

            if (string.IsNullOrWhiteSpace(opts.BundleId) || !Regex.IsMatch(opts.BundleId, @"^[a-zA-Z0-9\-\.]+$"))
                throw new ArgumentException("Bundle Identifier must be valid (e.g. com.example.myapp).");

            if (string.IsNullOrWhiteSpace(opts.OutputIpaPath))
                throw new ArgumentException("Output .ipa path is required.");
        }

        private static string DetectMachOExecutable(string appDir)
        {
            foreach (string file in Directory.GetFiles(appDir))
            {
                try
                {
                    using (var fs = File.OpenRead(file))
                    {
                        if (fs.Length < 4) continue;
                        byte[] header = new byte[4];
                        fs.Read(header, 0, 4);
                        uint magic = BitConverter.ToUInt32(header, 0);
                        // Mach-O 32/64 little/big endian & FAT binary magics
                        if (magic == 0xFEEDFACE || magic == 0xCEFAEDFE ||
                            magic == 0xFEEDFACF || magic == 0xCFFAEDFE ||
                            magic == 0xCAFEBABE || magic == 0xBEBAFECA)
                        {
                            return Path.GetFileName(file);
                        }
                    }
                }
                catch { }
            }
            return null;
        }

        private static void GenerateIosIcons(string sourceIconPath, string appDir)
        {
            var iconSpecs = new Dictionary<string, int>
            {
                { "AppIcon60x60@2x.png", 120 },
                { "AppIcon60x60@3x.png", 180 },
                { "AppIcon76x76@2x~ipad.png", 152 },
                { "AppIcon83.5x83.5@2x~ipad.png", 167 },
                { "AppIcon1024x1024.png", 1024 }
            };

            using (Image src = Image.FromFile(sourceIconPath))
            {
                foreach (var kv in iconSpecs)
                {
                    string outPath = Path.Combine(appDir, kv.Key);
                    using (var bmp = new Bitmap(kv.Value, kv.Value, PixelFormat.Format32bppArgb))
                    using (var g = Graphics.FromImage(bmp))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.SmoothingMode = SmoothingMode.HighQuality;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.CompositingQuality = CompositingQuality.HighQuality;
                        g.DrawImage(src, 0, 0, kv.Value, kv.Value);
                        bmp.Save(outPath, ImageFormat.Png);
                    }
                }
            }
        }

        private static string BuildInfoPlist(IpaBuildOptions opts, string executableName)
        {
            string appName = SecurityElement.Escape(opts.AppName);
            string bundleId = SecurityElement.Escape(opts.BundleId);
            string version = SecurityElement.Escape(string.IsNullOrWhiteSpace(opts.Version) ? "1.0.0" : opts.Version);
            string build = SecurityElement.Escape(string.IsNullOrWhiteSpace(opts.BuildNumber) ? "1" : opts.BuildNumber);
            string exe = SecurityElement.Escape(executableName);

            var orientations = new List<string>();
            if (opts.Orientation == "Landscape")
            {
                orientations.Add("UIInterfaceOrientationLandscapeLeft");
                orientations.Add("UIInterfaceOrientationLandscapeRight");
            }
            else if (opts.Orientation == "All")
            {
                orientations.Add("UIInterfaceOrientationPortrait");
                orientations.Add("UIInterfaceOrientationLandscapeLeft");
                orientations.Add("UIInterfaceOrientationLandscapeRight");
                orientations.Add("UIInterfaceOrientationPortraitUpsideDown");
            }
            else
            {
                orientations.Add("UIInterfaceOrientationPortrait");
            }

            var sb = new StringBuilder();
            sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
            sb.AppendLine("<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">");
            sb.AppendLine("<plist version=\"1.0\">");
            sb.AppendLine("<dict>");
            sb.AppendLine("  <key>CFBundleDevelopmentRegion</key>");
            sb.AppendLine("  <string>en</string>");
            sb.AppendLine("  <key>CFBundleDisplayName</key>");
            sb.AppendLine("  <string>" + appName + "</string>");
            sb.AppendLine("  <key>CFBundleExecutable</key>");
            sb.AppendLine("  <string>" + exe + "</string>");
            sb.AppendLine("  <key>CFBundleIdentifier</key>");
            sb.AppendLine("  <string>" + bundleId + "</string>");
            sb.AppendLine("  <key>CFBundleInfoDictionaryVersion</key>");
            sb.AppendLine("  <string>6.0</string>");
            sb.AppendLine("  <key>CFBundleName</key>");
            sb.AppendLine("  <string>" + appName + "</string>");
            sb.AppendLine("  <key>CFBundlePackageType</key>");
            sb.AppendLine("  <string>APPL</string>");
            sb.AppendLine("  <key>CFBundleShortVersionString</key>");
            sb.AppendLine("  <string>" + version + "</string>");
            sb.AppendLine("  <key>CFBundleVersion</key>");
            sb.AppendLine("  <string>" + build + "</string>");
            sb.AppendLine("  <key>LSRequiresIPhoneOS</key>");
            sb.AppendLine("  <true/>");
            sb.AppendLine("  <key>MinimumOSVersion</key>");
            sb.AppendLine("  <string>13.0</string>");
            sb.AppendLine("  <key>UIDeviceFamily</key>");
            sb.AppendLine("  <array>");
            sb.AppendLine("    <integer>1</integer>");
            sb.AppendLine("    <integer>2</integer>");
            sb.AppendLine("  </array>");
            sb.AppendLine("  <key>UISupportedInterfaceOrientations</key>");
            sb.AppendLine("  <array>");
            foreach (string o in orientations)
                sb.AppendLine("    <string>" + o + "</string>");
            sb.AppendLine("  </array>");
            sb.AppendLine("  <key>UIStatusBarHidden</key>");
            sb.AppendLine(opts.Fullscreen ? "  <true/>" : "  <false/>");
            sb.AppendLine("  <key>UIRequiresFullScreen</key>");
            sb.AppendLine(opts.Fullscreen ? "  <true/>" : "  <false/>");
            sb.AppendLine("  <key>NSAppTransportSecurity</key>");
            sb.AppendLine("  <dict>");
            sb.AppendLine("    <key>NSAllowsArbitraryLoads</key>");
            sb.AppendLine("    <true/>");
            sb.AppendLine("  </dict>");
            sb.AppendLine("  <key>CFBundleIcons</key>");
            sb.AppendLine("  <dict>");
            sb.AppendLine("    <key>CFBundlePrimaryIcon</key>");
            sb.AppendLine("    <dict>");
            sb.AppendLine("      <key>CFBundleIconFiles</key>");
            sb.AppendLine("      <array>");
            sb.AppendLine("        <string>AppIcon60x60</string>");
            sb.AppendLine("      </array>");
            sb.AppendLine("    </dict>");
            sb.AppendLine("  </dict>");
            sb.AppendLine("</dict>");
            sb.AppendLine("</plist>");
            return sb.ToString();
        }

        private static void CreateIpaZip(string payloadDir, string outputIpaPath)
        {
            string parentDir = Path.GetDirectoryName(payloadDir);
            using (var zip = ZipFile.Open(outputIpaPath, ZipArchiveMode.Create))
            {
                foreach (string file in Directory.GetFiles(payloadDir, "*", SearchOption.AllDirectories))
                {
                    string relPath = file.Substring(parentDir.Length + 1).Replace('\\', '/');
                    zip.CreateEntryFromFile(file, relPath, CompressionLevel.Optimal);
                }
            }
        }

        private static void RunZsign(IpaBuildOptions opts, string inputIpa, string outputIpa, Action<string> log)
        {
            var args = new List<string>();
            if (!string.IsNullOrWhiteSpace(opts.P12Path))
                args.Add("-k \"" + opts.P12Path + "\"");
            if (!string.IsNullOrWhiteSpace(opts.P12Password))
                args.Add("-p \"" + opts.P12Password + "\"");
            if (!string.IsNullOrWhiteSpace(opts.MobileProvisionPath))
                args.Add("-m \"" + opts.MobileProvisionPath + "\"");

            args.Add("-b \"" + opts.BundleId + "\"");
            args.Add("-n \"" + opts.AppName + "\"");
            args.Add("-o \"" + outputIpa + "\"");
            args.Add("\"" + inputIpa + "\"");

            var psi = new ProcessStartInfo
            {
                FileName = opts.ZsignExePath,
                Arguments = string.Join(" ", args),
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using (var proc = Process.Start(psi))
            {
                string stdout = proc.StandardOutput.ReadToEnd();
                string stderr = proc.StandardError.ReadToEnd();
                proc.WaitForExit();
                if (!string.IsNullOrWhiteSpace(stdout)) log(stdout.Trim());
                if (!string.IsNullOrWhiteSpace(stderr)) log(stderr.Trim());
                if (proc.ExitCode != 0)
                    throw new InvalidOperationException("zsign failed with exit code " + proc.ExitCode);
            }
        }

        private static void CopyDirectory(string sourceDir, string destDir)
        {
            Directory.CreateDirectory(destDir);
            foreach (string file in Directory.GetFiles(sourceDir))
            {
                File.Copy(file, Path.Combine(destDir, Path.GetFileName(file)), true);
            }
            foreach (string dir in Directory.GetDirectories(sourceDir))
            {
                CopyDirectory(dir, Path.Combine(destDir, Path.GetFileName(dir)));
            }
        }

        private static string SanitizeFileName(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            return name.Trim();
        }
    }
}

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Principal;
using System.Text;
using System.Windows.Forms;

namespace Windodifier
{
    public partial class Form1 : Form
    {
        public string modPath;
        public bool bgOnly;
        public Form1()
        {
            InitializeComponent();
        }

        public void GetModName(string modPath)
        {
            string[] pathParts = modPath.Split('\\');
            string modName = pathParts[pathParts.Length - 1];
            label2.Text = "Selected mod: " + modName;
        }
        public void GetModImage(string modPath)
        {
            string[] pathParts = modPath.Split('\\');
            string modName = pathParts[pathParts.Length - 1];
            var found = Directory.GetFiles(modPath, "*background*", SearchOption.AllDirectories).FirstOrDefault();
            string imagePath = found;
            if (System.IO.File.Exists(imagePath))
            {
                pictureBox1.Image = Image.FromFile(imagePath);
            }
            else
            {
                pictureBox1.Image = null;
            }
        }

        private void PromptToApplyTheme(string modPath)
        {
            string themePath;
            try
            {
                themePath = Directory.GetFiles(modPath, "*.theme", SearchOption.AllDirectories)
                    .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                    .FirstOrDefault();
            }
            catch (IOException ex)
            {
                MessageBox.Show("Theme files could not be searched. " + ex.Message, "Theme Search Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            catch (UnauthorizedAccessException ex)
            {
                MessageBox.Show("Theme files could not be searched. " + ex.Message, "Theme Search Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            catch (System.Security.SecurityException ex)
            {
                MessageBox.Show("Theme files could not be searched. " + ex.Message, "Theme Search Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (themePath == null)
                return;

            DialogResult result = MessageBox.Show(
                "A theme file was found:\r\n" + themePath + "\r\n\r\nWould you like to apply it?",
                "Theme Found", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result != DialogResult.Yes)
                return;

            try
            {
                Process.Start(new ProcessStartInfo(themePath) { UseShellExecute = true });
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                MessageBox.Show("The theme could not be applied. " + ex.Message, "Theme Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show("The theme could not be applied. " + ex.Message, "Theme Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (IOException ex)
            {
                MessageBox.Show("The theme could not be applied. " + ex.Message, "Theme Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (UnauthorizedAccessException ex)
            {
                MessageBox.Show("The theme could not be applied. " + ex.Message, "Theme Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            InstallMod(modPath);
        }

        public void InstallMod(string modPath, string rootDrivePath = "C:\\")
        {
            if (string.IsNullOrEmpty(modPath) || !Directory.Exists(modPath))
            {
                MessageBox.Show("Please select a valid mod folder before installing.", "Invalid Mod Path", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            bool isAdmin = principal.IsInRole(WindowsBuiltInRole.Administrator);
            if (!isAdmin)
            {
                MessageBox.Show("You must be an administrator to install mods.", "Permission Denied", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            var message = MessageBox.Show("Are you sure you want to install this mod?", "Confirmation", MessageBoxButtons.YesNo);
            if (message == DialogResult.Yes)
            {
                if (bgOnly)
                {
                    string fitType = "Fill"; // Default fit type
                    switch (comboBox1.SelectedItem?.ToString())
                    {
                        case "Center":
                            fitType = "Center";
                            break;
                        case "Tile":
                            fitType = "Tile";
                            break;
                        case "Stretch":
                            fitType = "Stretch";
                            break;
                        case "Fit":
                            fitType = "Fit";
                            break;
                        case "Fill":
                            fitType = "Fill";
                            break;
                        case "Span":
                            fitType = "Span";
                            break;
                    }
                    SetModWallpaper(modPath, fitType);
                }
                else
                {
                    string backupPath;
                    try
                    {
                        backupPath = CopyDirectory(modPath, rootDrivePath);
                    }
                    catch (IOException ex)
                    {
                        MessageBox.Show("The mod could not be installed. " + ex.Message, "Install Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                    catch (UnauthorizedAccessException ex)
                    {
                        MessageBox.Show("The mod could not be installed. " + ex.Message, "Install Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                    catch (System.Security.SecurityException ex)
                    {
                        MessageBox.Show("The mod could not be installed. " + ex.Message, "Install Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    SetModWallpaper(modPath);

                    if (!string.IsNullOrEmpty(backupPath))
                    {
                        MessageBox.Show("Files replaced by the mod were backed up to:\r\n" + backupPath, "Backup Created", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }

                    DialogResult rebootDialog = MessageBox.Show("Do you want to reboot now to apply the changes?", "Reboot Required", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    if (rebootDialog == DialogResult.Yes)
                    {
                        System.Diagnostics.Process.Start("shutdown", "/r /t 0");
                    }
                }
                
            }
        }

        private void SetModWallpaper(string modPath, string fitType = "Fill")
        {
            var found = Directory.GetFiles(modPath, "*background*", SearchOption.AllDirectories).FirstOrDefault();
            string imagePath = found;
            if (!File.Exists(imagePath))
            {
                MessageBox.Show("No background image found in the mod folder.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string wallpaperPath = imagePath;
            try
            {
                using (Image image = Image.FromFile(imagePath))
                {
                    if (image.Width > 1920 || image.Height > 1080)
                    {
                        DialogResult result = MessageBox.Show(
                            "This background is " + image.Width + "x" + image.Height + ". Would you like to downscale it to fit within 1920x1080 before setting it? A resized copy will be saved; the original will not be changed.",
                            "Large Background Image", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                        if (result == DialogResult.Yes)
                            wallpaperPath = DownscaleWallpaper(image);
                    }
                }

                Wallpaper.Set(wallpaperPath, fitType);
            }
            catch (IOException ex)
            {
                MessageBox.Show("The background image could not be set. " + ex.Message, "Wallpaper Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (UnauthorizedAccessException ex)
            {
                MessageBox.Show("The background image could not be set. " + ex.Message, "Wallpaper Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show("The background image could not be set. " + ex.Message, "Wallpaper Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (System.Runtime.InteropServices.ExternalException ex)
            {
                MessageBox.Show("The background image could not be set. " + ex.Message, "Wallpaper Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (OutOfMemoryException ex)
            {
                MessageBox.Show("The background image could not be set. " + ex.Message, "Wallpaper Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string DownscaleWallpaper(Image image)
        {
            double scale = Math.Min(1920.0 / image.Width, 1080.0 / image.Height);
            int width = Math.Max(1, (int)Math.Round(image.Width * scale));
            int height = Math.Max(1, (int)Math.Round(image.Height * scale));
            string appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrEmpty(appDataPath))
                throw new IOException("The local application data folder could not be located.");

            string wallpaperDirectory = Path.Combine(appDataPath, Path.Combine("Windodifier", "Wallpapers"));
            Directory.CreateDirectory(wallpaperDirectory);
            string resizedPath = Path.Combine(wallpaperDirectory, "Wallpaper-" + Guid.NewGuid().ToString("N") + "-1080p.png");

            using (Bitmap resizedImage = new Bitmap(width, height))
            using (Graphics graphics = Graphics.FromImage(resizedImage))
            {
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.DrawImage(image, 0, 0, width, height);
                resizedImage.Save(resizedPath, ImageFormat.Png);
            }

            return resizedPath;
        }

        private void Form1_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right || e.Button == MouseButtons.Left)
            {
                var aboutForm = new AboutForm();
                aboutForm.ShowDialog();
            }
        }

        static string GetLatestBackupPath()
        {
            string appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (string.IsNullOrEmpty(appDataPath))
                throw new IOException("The AppData folder could not be located.");

            string backupDirectory = Path.Combine(appDataPath, Path.Combine("Windodifier", "Backups"));
            if (!Directory.Exists(backupDirectory))
                return null;

            return Directory.GetDirectories(backupDirectory)
                .OrderByDescending(path => Path.GetFileName(path), StringComparer.Ordinal)
                .FirstOrDefault();
        }

        static string CopyDirectory(string sourceDir, string destDir)
        {
            var dir = new DirectoryInfo(sourceDir);
            if (!dir.Exists)
                throw new DirectoryNotFoundException($"Source not found: {dir.FullName}");

            string appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (string.IsNullOrEmpty(appDataPath))
                throw new IOException("The AppData folder could not be located, so existing files cannot be backed up.");

            string backupRoot = Path.Combine(appDataPath, Path.Combine("Windodifier", Path.Combine("Backups", DateTime.Now.ToString("yyyyMMdd-HHmmssfff") + "-" + Guid.NewGuid().ToString("N"))));
            bool hasBackups = false;
            BackupExistingFiles(dir, destDir, backupRoot, string.Empty, ref hasBackups);

            CopyDirectoryContents(dir, destDir);
            return hasBackups ? backupRoot : null;
        }

        static void BackupExistingFiles(DirectoryInfo sourceDir, string destDir, string backupRoot, string relativePath, ref bool hasBackups)
        {
            foreach (FileInfo file in sourceDir.GetFiles())
            {
                string destinationPath = Path.Combine(destDir, file.Name);
                if (File.Exists(destinationPath))
                {
                    string relativeFilePath = Path.Combine(relativePath, file.Name);
                    string backupPath = Path.Combine(backupRoot, relativeFilePath);
                    Directory.CreateDirectory(Path.GetDirectoryName(backupPath));
                    File.Copy(destinationPath, backupPath, overwrite: false);
                    hasBackups = true;
                }
            }

            foreach (DirectoryInfo sub in sourceDir.GetDirectories())
            {
                string subRelativePath = Path.Combine(relativePath, sub.Name);
                BackupExistingFiles(sub, Path.Combine(destDir, sub.Name), backupRoot, subRelativePath, ref hasBackups);
            }
        }

        static void CopyDirectoryContents(DirectoryInfo sourceDir, string destDir)
        {
            Directory.CreateDirectory(destDir);

            foreach (FileInfo file in sourceDir.GetFiles())
                file.CopyTo(Path.Combine(destDir, file.Name), overwrite: true);

            foreach (DirectoryInfo sub in sourceDir.GetDirectories())
                CopyDirectoryContents(sub, Path.Combine(destDir, sub.Name));
        }

        private void button3_Click(object sender, EventArgs e)
        {
            var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            if (!principal.IsInRole(WindowsBuiltInRole.Administrator))
            {
                MessageBox.Show("You must be an administrator to restore a backup.", "Permission Denied", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string backupPath;
            try
            {
                backupPath = GetLatestBackupPath();
            }
            catch (IOException ex)
            {
                MessageBox.Show("The backup could not be located. " + ex.Message, "Restore Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (backupPath == null)
            {
                MessageBox.Show("No backups were found.", "Restore Backup", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var confirmation = MessageBox.Show("Restore the latest backup from:\r\n" + backupPath + "?", "Confirm Restore", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirmation != DialogResult.Yes)
                return;

            try
            {
                CopyDirectoryContents(new DirectoryInfo(backupPath), "C:\\");
            }
            catch (IOException ex)
            {
                MessageBox.Show("The backup could not be restored. " + ex.Message, "Restore Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            catch (UnauthorizedAccessException ex)
            {
                MessageBox.Show("The backup could not be restored. " + ex.Message, "Restore Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            catch (System.Security.SecurityException ex)
            {
                MessageBox.Show("The backup could not be restored. " + ex.Message, "Restore Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            MessageBox.Show("The latest backup was restored successfully.", "Restore Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void checkBox1_CheckedChanged(object sender, EventArgs e)
        {
            bgOnly = checkBox1.Checked;
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            bgOnly = checkBox1.Checked;
            modPath = string.Empty;
        }

        private void button1_MouseHover(object sender, EventArgs e)
        {
            ToolTip toolTip = new ToolTip();
            toolTip.SetToolTip(button1, "Left click to select a mod folder.\nShift + Left click to select a background image.");
        }

        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Shift)
            {
                button1.Text = "Select BG image";
            }
        }

        private void Form1_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Shift)
            {
                button1.Text = "Select mod folder";
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (Control.ModifierKeys == Keys.Shift)
            {
                button1.Text = "Select BG image";
                FileDialog fileDialog = new OpenFileDialog();
                fileDialog.InitialDirectory = AppDomain.CurrentDomain.BaseDirectory;
                fileDialog.Title = "Select background image";
                if (fileDialog.ShowDialog() == DialogResult.OK)
                {
                    string fitType = "Fill"; // Default fit type
                    switch (comboBox1.SelectedItem?.ToString())
                    {
                        case "Center":
                            fitType = "Center";
                            break;
                        case "Tile":
                            fitType = "Tile";
                            break;
                        case "Stretch":
                            fitType = "Stretch";
                            break;
                        case "Fit":
                            fitType = "Fit";
                            break;
                        case "Fill":
                            fitType = "Fill";
                            break;
                        case "Span":
                            fitType = "Span";
                            break;
                    }
                    SetModWallpaper(modPath, fitType);
                }
                button1.Text = "Select mod folder";
            }
            else
            {
                FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog();
                folderBrowserDialog.SelectedPath = AppDomain.CurrentDomain.BaseDirectory;
                if (folderBrowserDialog.ShowDialog() == DialogResult.OK)
                {
                    modPath = folderBrowserDialog.SelectedPath;
                    GetModName(modPath);
                    GetModImage(modPath);
                    PromptToApplyTheme(modPath);
                }
            }
        }
    }
}

using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;

namespace Windodifier
{
    public static class Wallpaper
    {
        const int SPI_SETDESKWALLPAPER = 0x14;
        const int SPIF_UPDATEINIFILE = 0x01;
        const int SPIF_SENDWININICHANGE = 0x02;

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        static extern int SystemParametersInfo(int uAction, int uParam,
                                               string lpvParam, int fuWinIni);

        public static void Set(string imagePath, string fitType = "Fill")
        {
            if (Environment.OSVersion.Version.Major < 6)
            {
                // Convert to BMP (XP requirement)
                string bmpPath = Path.Combine(Path.GetTempPath(), "wallpaper_" + Guid.NewGuid() + ".bmp");
                using (Image img = Image.FromFile(Path.GetFullPath(imagePath)))
                    img.Save(bmpPath, ImageFormat.Bmp);

                // Set style in registry
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop", true))
                {
                    switch (fitType)
                    {
                        case "Tile":
                            key.SetValue("WallpaperStyle", "0");
                            key.SetValue("TileWallpaper", "1");
                            break;
                        case "Center":
                            key.SetValue("WallpaperStyle", "0");
                            key.SetValue("TileWallpaper", "0");
                            break;
                        case "Stretch":
                            key.SetValue("WallpaperStyle", "2");
                            key.SetValue("TileWallpaper", "0");
                            break;
                        default:
                            key.SetValue("WallpaperStyle", "2");
                            key.SetValue("TileWallpaper", "0");
                            break;
                    }
                }

                // Apply
                SystemParametersInfo(0x14, 0, bmpPath, 0x01 | 0x02);
            }
            else
            {
                // 1. Set wallpaper style in registry
                RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    @"Control Panel\Desktop", writable: true);
                switch (fitType)
                {
                    case "Center":
                        key?.SetValue("WallpaperStyle", "0");
                        key?.SetValue("TileWallpaper", "0");
                        break;
                    case "Tile":
                        key?.SetValue("WallpaperStyle", "0");
                        key?.SetValue("TileWallpaper", "1");
                        break;
                    case "Stretch":
                        key?.SetValue("WallpaperStyle", "2");
                        key?.SetValue("TileWallpaper", "0");
                        break;
                    case "Fit":
                        key?.SetValue("WallpaperStyle", "6");
                        key?.SetValue("TileWallpaper", "0");
                        break;
                    case "Fill":
                        key?.SetValue("WallpaperStyle", "10");
                        key?.SetValue("TileWallpaper", "0");
                        break;
                    case "Span":
                        key?.SetValue("WallpaperStyle", "22");
                        key?.SetValue("TileWallpaper", "0");
                        break;
                    default:
                        key?.SetValue("WallpaperStyle", "10");
                        break;
                }

                // 2. Apply the wallpaper
                SystemParametersInfo(SPI_SETDESKWALLPAPER, 0, imagePath,
                    SPIF_UPDATEINIFILE | SPIF_SENDWININICHANGE);
            }
        }
    }
}

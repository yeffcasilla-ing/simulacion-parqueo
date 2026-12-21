using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

namespace Parqueo.Helpers
{
    public static class AssetGenerator
    {
        private static readonly (string Name, Color Body, Color Roof)[] CarPalettes =
        {
            ("car_blue.png",    Color.FromArgb(37, 99, 235),  Color.FromArgb(29, 78, 216)),
            ("car_red.png",     Color.FromArgb(220, 38, 38),  Color.FromArgb(153, 27, 27)),
            ("car_emerald.png", Color.FromArgb(16, 185, 129), Color.FromArgb(4, 120, 87)),
            ("car_amber.png",   Color.FromArgb(245, 158, 11), Color.FromArgb(180, 83, 9)),
            ("car_purple.png",  Color.FromArgb(139, 92, 246), Color.FromArgb(91, 33, 182)),
        };

        public static Dictionary<string, Bitmap> EnsureAndLoadCarAssets()
        {
            string assetsDir = Path.Combine(AppContext.BaseDirectory, "Assets");
            Directory.CreateDirectory(assetsDir);

            var loaded = new Dictionary<string, Bitmap>();
            foreach (var palette in CarPalettes)
            {
                string path = Path.Combine(assetsDir, palette.Name);
                if (!File.Exists(path))
                {
                    GenerateCarSprite(path, palette.Body, palette.Roof);
                }

                byte[] data = File.ReadAllBytes(path);
                using var ms = new MemoryStream(data);
                using var temp = Image.FromStream(ms);
                loaded[palette.Name] = new Bitmap(temp);
            }

            return loaded;
        }

        private static void GenerateCarSprite(string path, Color bodyColor, Color roofColor)
        {
            using var bmp = new Bitmap(76, 42);
            using var g = Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            // Ruedas
            using (var wheelBrush = new SolidBrush(Color.FromArgb(24, 24, 27)))
            {
                g.FillRectangle(wheelBrush, 12, 1, 14, 5);
                g.FillRectangle(wheelBrush, 50, 1, 14, 5);
                g.FillRectangle(wheelBrush, 12, 36, 14, 5);
                g.FillRectangle(wheelBrush, 50, 36, 14, 5);
            }

            // Chasis principal
            using (var bodyBrush = new SolidBrush(bodyColor))
            using (var bodyPath = CreateRoundedRect(new RectangleF(4, 5, 68, 32), 9))
            {
                g.FillPath(bodyBrush, bodyPath);
            }

            // Techo
            using (var roofBrush = new SolidBrush(roofColor))
            using (var roofPath = CreateRoundedRect(new RectangleF(18, 9, 34, 24), 6))
            {
                g.FillPath(roofBrush, roofPath);
            }

            // Parabrisas delantero y trasero (orientado hacia la derecha)
            using (var glassBrush = new SolidBrush(Color.FromArgb(186, 230, 253)))
            {
                g.FillRectangle(glassBrush, 49, 10, 8, 22);
                g.FillRectangle(glassBrush, 13, 11, 6, 20);
            }

            // Luces delanteras y traseras
            using (var frontLight = new SolidBrush(Color.FromArgb(254, 240, 138)))
            {
                g.FillEllipse(frontLight, 68, 8, 5, 7);
                g.FillEllipse(frontLight, 68, 27, 5, 7);
            }
            using (var rearLight = new SolidBrush(Color.FromArgb(248, 113, 113)))
            {
                g.FillRectangle(rearLight, 3, 8, 3, 7);
                g.FillRectangle(rearLight, 3, 27, 3, 7);
            }

            bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }

        private static GraphicsPath CreateRoundedRect(RectangleF bounds, float radius)
        {
            float d = radius * 2f;
            var path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}

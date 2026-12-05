using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;

namespace JewelryStore
{
    // Даёт картинку для украшения: берёт файл из папки Images,
    // а если файла нет — рисует красивую заглушку.
    public static class ImageProvider
    {
        private static readonly Dictionary<string, Bitmap> cache = new();

        private static string ImagesFolder =>
            Path.Combine(AppContext.BaseDirectory, "Images");

        public static Image Get(JewelryItem item, int width, int height, bool faded = false)
        {
            string key = $"{item.Id}|{item.ImageFile}|{width}|{height}|{faded}";

            if (cache.TryGetValue(key, out var cached))
                return cached;

            string path = Path.Combine(ImagesFolder, item.ImageFile ?? "");

            Bitmap bitmap = !string.IsNullOrWhiteSpace(item.ImageFile) && File.Exists(path)
                ? LoadCropped(path, width, height)
                : DrawPlaceholder(item, width, height);

            if (faded)
                bitmap = Fade(bitmap);

            cache[key] = bitmap;

            return bitmap;
        }

        // Загружает фото и обрезает по центру под нужный размер
        private static Bitmap LoadCropped(string path, int width, int height)
        {
            using var source = Image.FromFile(path);

            var result = new Bitmap(width, height);

            using var g = Graphics.FromImage(result);

            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = SmoothingMode.HighQuality;

            float scale = Math.Max(
                (float)width / source.Width,
                (float)height / source.Height);

            float w = source.Width * scale;
            float h = source.Height * scale;

            g.DrawImage(source, (width - w) / 2f, (height - h) / 2f, w, h);

            return result;
        }

        // Обесцвеченная версия для товара, которого нет в наличии
        private static Bitmap Fade(Bitmap source)
        {
            var result = new Bitmap(source.Width, source.Height);

            using var g = Graphics.FromImage(result);

            ControlPaint.DrawImageDisabled(g, source, 0, 0, Color.FromArgb(255, 241, 241));

            source.Dispose();

            return result;
        }

        private static Bitmap DrawPlaceholder(JewelryItem item, int w, int h)
        {
            var (c1, c2) = item.MaterialName switch
            {
                "Золото" => (Color.FromArgb(253, 244, 214), Color.FromArgb(222, 184, 98)),
                "Срібло" => (Color.FromArgb(244, 246, 249), Color.FromArgb(176, 186, 200)),
                "Платина" => (Color.FromArgb(238, 242, 247), Color.FromArgb(140, 158, 182)),
                _ => (Color.FromArgb(247, 235, 224), Color.FromArgb(184, 134, 96))
            };

            var bitmap = new Bitmap(w, h);

            using var g = Graphics.FromImage(bitmap);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;

            using (var background = new LinearGradientBrush(
                new Rectangle(0, 0, w, h), c1, c2, 55f))
            {
                g.FillRectangle(background, 0, 0, w, h);
            }

            float s = Math.Min(w, h);
            float cx = w / 2f;
            float cy = h / 2f;

            Color dark = ControlPaint.Dark(c2, 0.25f);

            using var pen = new Pen(dark, s * 0.035f)
            {
                LineJoin = LineJoin.Round,
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };

            using var thin = new Pen(dark, s * 0.012f) { LineJoin = LineJoin.Round };
            using var gem = new SolidBrush(Color.FromArgb(225, 255, 255, 255));

            switch (item.TypeName)
            {
                case "Каблучки":
                    g.DrawEllipse(pen, cx - s * 0.19f, cy - s * 0.10f, s * 0.38f, s * 0.38f);

                    var ringGem = new[]
                    {
                        new PointF(cx - s * 0.09f, cy - s * 0.17f),
                        new PointF(cx - s * 0.05f, cy - s * 0.26f),
                        new PointF(cx + s * 0.05f, cy - s * 0.26f),
                        new PointF(cx + s * 0.09f, cy - s * 0.17f),
                        new PointF(cx,             cy - s * 0.07f)
                    };

                    g.FillPolygon(gem, ringGem);
                    g.DrawPolygon(thin, ringGem);
                    break;

                case "Сережки":
                    foreach (float dx in new[] { -s * 0.15f, s * 0.15f })
                    {
                        g.DrawEllipse(thin, cx + dx - s * 0.025f, cy - s * 0.26f, s * 0.05f, s * 0.05f);
                        g.DrawLine(thin, cx + dx, cy - s * 0.21f, cx + dx, cy - s * 0.14f);

                        var drop = new RectangleF(cx + dx - s * 0.06f, cy - s * 0.14f, s * 0.12f, s * 0.22f);

                        g.FillEllipse(gem, drop);
                        g.DrawEllipse(pen, drop);
                    }
                    break;

                case "Браслети":
                    g.DrawEllipse(pen, cx - s * 0.27f, cy - s * 0.17f, s * 0.54f, s * 0.34f);
                    g.DrawEllipse(thin, cx - s * 0.22f, cy - s * 0.12f, s * 0.44f, s * 0.24f);
                    break;

                default:   // Підвіска
                    g.DrawLine(thin, cx - s * 0.24f, cy - s * 0.30f, cx, cy - s * 0.02f);
                    g.DrawLine(thin, cx + s * 0.24f, cy - s * 0.30f, cx, cy - s * 0.02f);

                    var pendant = new[]
                    {
                        new PointF(cx,             cy - s * 0.02f),
                        new PointF(cx + s * 0.10f, cy + s * 0.09f),
                        new PointF(cx,             cy + s * 0.24f),
                        new PointF(cx - s * 0.10f, cy + s * 0.09f)
                    };

                    g.FillPolygon(gem, pendant);
                    g.DrawPolygon(pen, pendant);
                    break;
            }

            using var font = new Font("Segoe UI", Math.Max(7f, s * 0.03f), FontStyle.Bold);
            using var textBrush = new SolidBrush(Color.FromArgb(150, dark));
            using var format = new StringFormat { Alignment = StringAlignment.Center };

            g.DrawString("J E W E L R Y S T O R E", font, textBrush,
                new RectangleF(0, h - s * 0.11f, w, s * 0.08f), format);

            return bitmap;
        }
    }
}
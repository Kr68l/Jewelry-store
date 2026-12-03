using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

using Color = System.Drawing.Color;

namespace JewelryStore
{
    public static class UiHelper
    {
        // Панель со скруглёнными углами
        public static Panel CreatePanel(Color color, int radius)
        {
            var panel = new Panel
            {
                BackColor = color,
                Margin = new Padding(0)
            };

            panel.Resize += (s, e) =>
            {
                if (panel.Width > 0 && panel.Height > 0)
                {
                    panel.Region = CreateRoundedRegion(
                        panel.Width,
                        panel.Height,
                        radius);
                }
            };

            return panel;
        }

        public static Region CreateRoundedRegion(int width, int height, int radius)
        {
            var path = new GraphicsPath();

            int d = Math.Min(radius * 2, Math.Min(width, height));

            path.AddArc(0, 0, d, d, 180, 90);
            path.AddArc(width - d, 0, d, d, 270, 90);
            path.AddArc(width - d, height - d, d, d, 0, 90);
            path.AddArc(0, height - d, d, d, 90, 90);
            path.CloseFigure();

            return new Region(path);
        }
    }
}
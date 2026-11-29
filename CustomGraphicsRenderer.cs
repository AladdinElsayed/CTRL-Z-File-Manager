using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

namespace File_Manager
{
    public static class CustomGraphicsRenderer
    {
        public static void DrawBrandLogo(Graphics g, int width, int height)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (LinearGradientBrush bgBrush = new LinearGradientBrush(
                new Rectangle(0, 0, width, height),
                Color.FromArgb(251, 191, 36),
                Color.FromArgb(217, 119, 6), 45F))
            {
                g.FillEllipse(bgBrush, 1, 1, width - 3, height - 3);
            }

            using (Pen iconPen = new Pen(Color.FromArgb(30, 39, 56), 2.5f))
            {
                g.DrawRectangle(iconPen, 11, 14, 20, 14);
                g.DrawLine(iconPen, 11, 14, 16, 10);
                g.DrawLine(iconPen, 16, 10, 22, 10);
                g.DrawLine(iconPen, 22, 10, 24, 14);
            }
        }

        public static void DrawFileDetailIcon(Graphics g, bool isFolder, string extensionBadge)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color primaryColor = isFolder ? Color.FromArgb(245, 158, 11) : Color.FromArgb(37, 99, 235);

            if (isFolder)
            {
                using (SolidBrush back = new SolidBrush(Color.FromArgb(217, 119, 6)))
                using (SolidBrush front = new SolidBrush(primaryColor))
                {
                    g.FillRectangle(back, 6, 14, 22, 10);
                    g.FillRectangle(front, 6, 20, 46, 36);
                }
            }
            else
            {
                Point[] pagePoints =
                {
                    new Point(8, 6), new Point(38, 6),
                    new Point(50, 18), new Point(50, 62), new Point(8, 62)
                };

                using (SolidBrush pageBrush = new SolidBrush(Color.FromArgb(241, 245, 249)))
                using (Pen borderPen = new Pen(Color.FromArgb(148, 163, 184), 1.5f))
                using (SolidBrush bannerBrush = new SolidBrush(primaryColor))
                using (Font badgeFont = new Font("Segoe UI", 8.5F, FontStyle.Bold))
                {
                    g.FillPolygon(pageBrush, pagePoints);
                    g.DrawPolygon(borderPen, pagePoints);
                    g.FillRectangle(bannerBrush, 8, 38, 42, 18);

                    StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    string text = extensionBadge.Length > 4 ? extensionBadge.Substring(0, 4) : extensionBadge;
                    g.DrawString(text, badgeFont, Brushes.White, new RectangleF(8, 38, 42, 18), sf);
                }
            }
        }

        public static void DrawDiskUsageBar(Graphics g, int width, int height, int usedPercent)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle fullRect = new Rectangle(0, 1, width - 1, height - 3);

            using (SolidBrush track = new SolidBrush(Color.FromArgb(203, 213, 225)))
            {
                g.FillRectangle(track, fullRect);
            }

            int fillWidth = (int)(fullRect.Width * (usedPercent / 100.0));
            if (fillWidth > 0)
            {
                Color c1 = usedPercent > 85 ? Color.FromArgb(239, 68, 68) : Color.FromArgb(34, 197, 94);
                Color c2 = usedPercent > 85 ? Color.FromArgb(185, 28, 28) : Color.FromArgb(22, 163, 74);
                using (LinearGradientBrush fill = new LinearGradientBrush(fullRect, c1, c2, 0F))
                {
                    g.FillRectangle(fill, 0, 1, fillWidth, fullRect.Height);
                }
            }
        }

        public static void DrawDrivesChart(Graphics g, List<DriveInfo> drives)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Font titleFont = new Font("Segoe UI", 10F, FontStyle.Bold))
            using (Font labelFont = new Font("Segoe UI", 8.5F, FontStyle.Bold))
            {
                g.DrawString("Storage Usage Overview (GDI+ Graphics)", titleFont, Brushes.MidnightBlue, 12, 10);
                int y = 40;
                foreach (DriveInfo d in drives)
                {
                    if (y > 130) break;
                    double total = d.TotalSize / (1024.0 * 1024 * 1024);
                    double used = (d.TotalSize - d.TotalFreeSpace) / (1024.0 * 1024 * 1024);
                    int pct = (int)Math.Round((used / total) * 100);

                    g.DrawString($"{d.Name} ({pct}%)", labelFont, Brushes.Black, 12, y);
                    g.FillRectangle(Brushes.LightGray, 110, y + 2, 260, 14);
                    Color barColor = pct > 85 ? Color.Crimson : Color.FromArgb(34, 197, 94);
                    using (SolidBrush b = new SolidBrush(barColor))
                    {
                        g.FillRectangle(b, 110, y + 2, (int)(260 * (pct / 100.0)), 14);
                    }
                    g.DrawString($"{used:F1} / {total:F0} GB", labelFont, Brushes.DimGray, 380, y);
                    y += 28;
                }
            }
        }
    }
}
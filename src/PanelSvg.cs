#if TIZEN55 || PANEL_TESTS
using System;
using System.Globalization;
using System.Text;
using Spec = System.Collections.Generic.Dictionary<string, object>;

namespace TizenNotifier
{
    // Geometry shared by the TV and the offline tests. Only packed RGBA values reach the markup.
    internal static class PanelSvg
    {
        static double Clamp(double x, double min, double max) => Math.Max(min, Math.Min(max, x));
        static string Num(double n) => n.ToString("0.###", CultureInfo.InvariantCulture);
        static void Rect(StringBuilder b, double x, double y, double w, double h, double r, uint rgba, double alpha)
        {
            if (w <= 0 || h <= 0 || alpha <= 0) return;
            string rad = Num(Clamp(r, 0, Math.Min(w, h) / 2));
            b.Append($"<rect x='{Num(x)}' y='{Num(y)}' width='{Num(w)}' height='{Num(h)}' rx='{rad}' ry='{rad}' " +
                     $"fill='#{rgba >> 8:x6}' fill-opacity='{Num(alpha)}'/>");
        }

        public static (string svg, int pad) Draw(int w, int h, double radius, uint bg, Spec shadow, uint color)
        {
            if (w < 1 || h < 1 || w > 1920 || h > 1080) throw new ArgumentOutOfRangeException("panel size");
            double x = Clamp(Json.N(shadow, "x", 0), -96, 96);
            double y = Clamp(Json.N(shadow, "y", 6), -96, 96);
            double spread = Clamp(Json.N(shadow, "spread", 0), -32, 40);
            double blur = Clamp(Json.N(shadow, "blur", 20), 0, 48);
            int pad = shadow == null ? 0 : (int)Math.Ceiling(Math.Max(Math.Abs(x), Math.Abs(y)) + blur + Math.Abs(spread)) + 1;
            int width = w + 2 * pad, height = h + 2 * pad;
            var b = new StringBuilder($"<svg xmlns='http://www.w3.org/2000/svg' width='{width}' height='{height}' viewBox='0 0 {width} {height}'>");
            if (shadow != null)
            {
                // Approximate blur with concentric shapes. Each layer contributes part of the target alpha.
                int count = blur > 0 ? 12 : 1;
                double opacity = 1 - Math.Pow(1 - (color & 255) / 255.0, 1.0 / count);
                for (int i = 0; i < count; i++)
                {
                    double grow = spread + blur * (0.9 - 1.6 * (i + 0.5) / count);
                    Rect(b, pad + x - grow, pad + y - grow, w + 2 * grow, h + 2 * grow, radius + grow, color, opacity);
                }
            }
            Rect(b, pad, pad, w, h, radius, bg, (bg & 255) / 255.0);
            return (b.Append("</svg>").ToString(), pad);
        }
    }
}
#endif

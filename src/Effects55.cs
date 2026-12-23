#if TIZEN55
using System;
using System.Collections.Generic;
using System.Reflection;
using Tizen.NUI;
using Tizen.NUI.BaseComponents;
using Spec = System.Collections.Generic.Dictionary<string, object>;

namespace TizenNotifier
{
    // The 5.5 TV runtime exposes more NUI members than the tizen50 reference assemblies.
    internal static class Effects55
    {
        static readonly PropertyInfo Box = typeof(View).GetProperty("BoxShadow");
        static float N(Spec s, string key, double def) => (float)Math.Max(-96, Math.Min(96, Json.N(s, key, def)));

        public static void TextShadow(TextLabel t, Spec s)
        {
            var c = Build.Col(Json.Get(s, "color") ?? "#000000");
            var map = new PropertyMap()
                .Add("color", new PropertyValue(new Vector4(c.R, c.G, c.B, c.A)))
                .Add("offset", new PropertyValue(new Vector2(N(s, "x", 2), N(s, "y", 2))))
                .Add("blurRadius", new PropertyValue(Math.Max(0f, N(s, "blur", 2))));
            var p = typeof(TextLabel).GetProperty("Shadow");
            if (p?.CanWrite != true) throw new NotSupportedException("no TextLabel.Shadow");
            p.SetValue(t, map);
        }

        public static void BoxShadow(View v, Spec s)
        {
            if (Box?.CanWrite != true) throw new NotSupportedException("no View.BoxShadow");
            // On the Q82T this is a parameterless Shadow with Color, Offset and Scale.
            var shadow = Activator.CreateInstance(Box.PropertyType);
            void Set(string name, object value)
            {
                var p = Box.PropertyType.GetProperty(name);
                if (p?.CanWrite != true) throw new NotSupportedException("no Shadow." + name);
                p.SetValue(shadow, value);
            }
            Set("Color", Build.Col(Json.Get(s, "color") ?? "#000000aa"));
            Set("Offset", new Vector2(N(s, "x", 0), N(s, "y", 6)));
            Set("Scale", new Vector2(1f, 1f));
            Box.SetValue(v, shadow);
        }

        static uint Pack(Color c)
        {
            uint Channel(float x) => (uint)Math.Round(255 * Math.Max(0f, Math.Min(1f, x)));
            return (Channel(c.R) << 24) | (Channel(c.G) << 16) | (Channel(c.B) << 8) | Channel(c.A);
        }

        public static void WatchSvg(Note note, ImageView image)
        {
            var ready = note.Entrance?.Track();
            if (ready != null) image.ResourceReady += (sender, args) => ready();
        }

        public static void Panel(Note n, View parent, Spec s, int w, int h, double radius, Spec shadow)
        {
            var (svg, pad) = PanelSvg.Draw(w, h, radius, Pack(Build.Col(Json.Get(s, "bg"))),
                shadow, Pack(Build.Col(Json.Get(shadow, "color") ?? "#000000aa")));
            var file = Media.Resolve(Svg.DataUri(svg), n.Files, false);
            var image = new ImageView { Position = Build.Ps(-pad, -pad), Size = Build.Sz(w + 2 * pad, h + 2 * pad) };
            WatchSvg(n, image);
            Build.SetImage(image, file, new Spec { ["fit"] = "fill" });
            parent.Add(image);
        }

        // Draw a static background below the content. Leave interactive backgrounds, gradients
        // and image clipping wrappers on the existing path so they can still change independently.
        public static Spec Decorate(Note n, View v, Spec s, int w, int h, List<object> warn)
        {
            double radius = Math.Max(0, Json.N(s, "radius", 0));
            var shadow = Json.O(s, "shadow");
            if (radius == 0 && shadow == null) return s;
            if (s.ContainsKey("gradient") || s.ContainsKey("__image_wrap") || s.ContainsKey("action")) return s;
            var animations = Json.A(s, "animate");
            if (animations != null && animations.Exists(a => Json.S(a, "prop") == "bg")) return s;
            bool hard = shadow != null && Json.N(shadow, "blur", 20) == 0 && Json.N(shadow, "spread", 0) == 0;
            // The runtime can expose BoxShadow but lack one of its setters.
            var style = new Spec(s);
            if (radius == 0 && hard && Box?.CanWrite == true)
            {
                try
                {
                    v.BackgroundColor = Build.Col(Json.Get(s, "bg"));
                    BoxShadow(v, shadow);
                    style.Remove("bg");
                    style.Remove("shadow");
                    style.Remove("radius");
                    return style;
                }
                catch (Exception e) { warn.Add("shadow: using SVG: " + e.GetBaseException().Message); }
            }
            try
            {
                Panel(n, v, s, w, h, radius, shadow);
                v.BackgroundColor = Color.Transparent;
                style.Remove("bg");
                style.Remove("radius");
                style.Remove("shadow");
                return style;
            }
            catch (Exception e)
            {
                warn.Add("panel: " + e.GetBaseException().Message);
                return s;
            }
        }
    }
}
#endif

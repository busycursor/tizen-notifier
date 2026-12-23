using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace TizenNotifier
{
    public class PanelSvgTests
    {
        [Fact]
        public void RadiusFitsTheShortSideAndAlphaIsLast()
        {
            var (svg, pad) = PanelSvg.Draw(240, 40, 100, 0x12345680, null, 0);
            var face = XElement.Parse(svg).Elements().Single();
            Assert.Equal(0, pad);
            Assert.Equal("20", (string)face.Attribute("rx"));
            Assert.Equal("20", (string)face.Attribute("ry"));
            Assert.Equal("#123456", (string)face.Attribute("fill"));
            Assert.Equal("0.502", (string)face.Attribute("fill-opacity"));
        }

        [Fact]
        public void HardShadowHasOneLayerAndLeavesRoomForNegativeOffsets()
        {
            var shadow = new Dictionary<string, object> { ["x"] = -11d, ["y"] = 3d, ["blur"] = 0d };
            var (svg, pad) = PanelSvg.Draw(80, 60, 10, 0xffffffff, shadow, 0x001122ff);
            var doc = XElement.Parse(svg);
            var layers = doc.Elements().ToArray();
            Assert.Equal(2, layers.Length);
            Assert.Equal(80 + 2 * pad, (int)doc.Attribute("width"));
            Assert.True(pad >= 11);
            Assert.Equal(pad - 11, (int)layers[0].Attribute("x"));
            Assert.Equal(pad + 3, (int)layers[0].Attribute("y"));
            Assert.Equal("#001122", (string)layers[0].Attribute("fill"));
            Assert.Equal(pad, (int)layers[1].Attribute("x"));
        }

        [Fact]
        public void SoftShadowIsBoundedAndUsesInvariantNumbers()
        {
            var previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
                var shadow = new Dictionary<string, object> { ["blur"] = 5000d, ["x"] = 100000d };
                var (svg, pad) = PanelSvg.Draw(320, 200, 8.5, 0x112233ff, shadow, 0x000000aa);
                var layers = XElement.Parse(svg).Elements().ToArray();
                Assert.InRange(pad, 1, 150);
                Assert.Equal(13, layers.Length);
                Assert.Equal("8.5", (string)layers.Last().Attribute("rx"));
                double transmission = 1;
                foreach (var layer in layers.Take(12))
                    transmission *= 1 - (double)layer.Attribute("fill-opacity");
                Assert.InRange(1 - transmission, 0.66, 0.67);
            }
            finally { CultureInfo.CurrentCulture = previous; }
        }

        [Theory]
        [InlineData(0, 40)]
        [InlineData(1920, 1081)]
        public void InvalidSizesAreRejected(int w, int h) =>
            Assert.Throws<ArgumentOutOfRangeException>(() => PanelSvg.Draw(w, h, 5, 0, null, 0));
    }
}

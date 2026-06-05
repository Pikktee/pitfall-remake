using NUnit.Framework;
using Pitfall.EditorTools;
using UnityEngine;

namespace Pitfall.Tests
{
    /// <summary>
    /// Prüft die deterministischen Stil-Helfer von <see cref="PixelCanvas"/>
    /// (Cel-Shading, Rim-Light, Körnung, Glüh). Reine Pixel-Operationen, daher als
    /// schnelle EditMode-Tests prüfbar (Editor-only Assembly, via InternalsVisibleTo).
    /// </summary>
    public class PixelCanvasTests
    {
        [Test]
        public void ShadeRect_FaerbtNurDeckendePixel()
        {
            var c = new PixelCanvas(4, 4);
            c.Rect(0, 0, 3, 1, Color.white); // untere zwei Reihen deckend, oben transparent

            c.ShadeRect(0, 0, 3, 3, Color.black, 1f);

            // Deckender Pixel -> auf Zielton gezogen, Alpha erhalten.
            Color shaded = c.GetAlphaSafe(1, 0);
            Assert.AreEqual(0f, shaded.r, 1e-4f);
            Assert.AreEqual(1f, shaded.a, 1e-4f);
            // Transparenter Pixel -> unberührt.
            Assert.AreEqual(0f, c.GetAlphaSafe(1, 3).a, 1e-4f);
        }

        [Test]
        public void RadialGradient_MitteNaeherAmInnenton()
        {
            var c = new PixelCanvas(8, 8);
            c.RadialGradient(3.5f, 3.5f, 3f, Color.red, Color.blue);

            Color mid = c.GetAlphaSafe(4, 4);
            Assert.Greater(mid.a, 0f);
            Assert.Greater(mid.r, mid.b); // Mitte = innen (rot) dominiert
        }

        [Test]
        public void RimLight_SetztOberstenDeckendenPixel()
        {
            var c = new PixelCanvas(4, 6);
            c.Rect(0, 0, 3, 3, new Color(0.5f, 0.5f, 0.5f)); // y 0..3 deckend

            c.RimLight(Color.white, 1);

            Assert.AreEqual(1f, c.GetAlphaSafe(1, 3).r, 1e-4f); // Oberkante aufgehellt
            Assert.AreEqual(0.5f, c.GetAlphaSafe(1, 2).r, 1e-4f); // darunter unverändert
        }

        [Test]
        public void Grain_IstDeterministisch()
        {
            var a = new PixelCanvas(8, 8);
            a.Rect(0, 0, 7, 7, new Color(0.5f, 0.5f, 0.5f));
            a.Grain(0, 0, 7, 7, Color.black, Color.white, 0.5f, 42);

            var b = new PixelCanvas(8, 8);
            b.Rect(0, 0, 7, 7, new Color(0.5f, 0.5f, 0.5f));
            b.Grain(0, 0, 7, 7, Color.black, Color.white, 0.5f, 42);

            var pa = a.PixelsLinear;
            var pb = b.PixelsLinear;
            for (int i = 0; i < pa.Length; i++)
            {
                Assert.AreEqual(pa[i].r, pb[i].r, 1e-6f);
                Assert.AreEqual(pa[i].g, pb[i].g, 1e-6f);
                Assert.AreEqual(pa[i].b, pb[i].b, 1e-6f);
            }
        }

        [Test]
        public void Grain_LaesstTransparentePixelUnberuehrt()
        {
            var c = new PixelCanvas(4, 4); // komplett transparent
            c.Grain(0, 0, 3, 3, Color.black, Color.white, 1f, 1);

            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    Assert.AreEqual(0f, c.GetAlphaSafe(x, y).a, 1e-4f);
        }
    }
}

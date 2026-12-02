using System;
using System.Collections.Generic;

using Godot;

namespace BodyCheck.Look;

/// <summary>
/// The palette of colours that the look snaps the world to. <see cref="CreateImage"/> makes it as an image, and
/// <see cref="ToOklab"/> converts that image to Oklab. The colour pass's shader, <c>mode_x.gdshader</c>, reads both.
/// The palette is generated in code for now; once it is final, it is to become an asset.
/// </summary>
public static class Palette
{
    private const int Width = 4; // Change this to increase or decrease the number of colors
    // The rows that CreateImage fills: two grey rows, then one row for each hue, with 6, 12 and 12 hues. Change this
    // only together with the hue counts.
    private const int Height = 32;

    /// <summary>
    /// Converts a fraction of the CIE L* lightness scale to the luminance with that lightness. The hued rows use it
    /// with evenly spaced L* values, because evenly spaced luminance left too few colours in the dark, where dithered
    /// areas came out too bright.
    /// </summary>
    private static float ValueRamp(float v)
    {
        float l = v * 100.0f;
        return l <= 8.0f ? l / 903.3f : MathF.Pow((l + 16.0f) / 116.0f, 3.0f);
    }

    /// <summary>
    /// Creates the palette as a Width*Height sRGB image, with one colour per pixel. The colours are defined in HSV.
    /// The first two rows are greys, from black to white. Each later row is one hue, at one of three saturations, with
    /// its lightness rising across the row.
    /// </summary>
    public static Image CreateImage()
    {
        // Bytes are written directly, because Image.SetPixel rounds each channel down, whereas Color.R8 and the others
        // round to nearest.
        byte[] data = new byte[Width * Height * 3];
        int index = 0;
        void Add(Color color)
        {
            data[index++] = (byte)color.R8;
            data[index++] = (byte)color.G8;
            data[index++] = (byte)color.B8;
        }

        // The greys are spaced evenly in value. The hued rows are not, because they use ValueRamp.
        for (int value = 0; value < Width * 2; value++)
        {
            Add(Color.FromHsv(0, 0, (float)value / (Width * 2 - 1)));
        }
        foreach ((int saturation, int hues) in new[] { (1, 6), (2, 12), (3, 12) })
        {
            for (int hue = 0; hue < hues; hue++)
            {
                // Values 0 (black) and 1 (quite dark) are left out of each hue row.
                int maxValue = 2 + Width - 1;
                for (int value = 2; value <= maxValue; value++)
                {
                    Add(Color.FromHsv((float)hue / hues, MathF.Pow(saturation / 3f, 1.5f), ValueRamp((float)value / maxValue)));
                }
            }
        }
        return Image.CreateFromData(Width, Height, false, Image.Format.Rgb8, data);
    }

    /// <summary>
    /// Converts a palette image, as made by <see cref="CreateImage"/>, to Oklab. The result has the same size. Each
    /// pixel contains lightness in red, and the a and b components in green and blue.
    /// </summary>
    public static Image ToOklab(Image palette)
    {
        var image = Image.CreateEmpty(palette.GetWidth(), palette.GetHeight(), false, Image.Format.Rgbaf);
        for (int y = 0; y < palette.GetHeight(); y++)
        {
            for (int x = 0; x < palette.GetWidth(); x++)
            {
                image.SetPixel(x, y, LinearToOklab(palette.GetPixel(x, y).SrgbToLinear()));
            }
        }
        return image;
    }

    /// <summary>
    /// Returns 0.75 times the mean lightness step from each colour to its nearest neighbour in lightness, so that it
    /// can set how far lightness is dithered. A neighbour differs in lightness, and its distance in a and b is less
    /// than half that difference. Returns zero if no colour has a neighbour.
    /// </summary>
    /// <param name="lab">An Oklab image, as made by <see cref="ToOklab"/>.</param>
    public static float LightnessSpread(Image lab)
    {
        var colors = new List<Color>();
        for (int y = 0; y < lab.GetHeight(); y++)
        {
            for (int x = 0; x < lab.GetWidth(); x++)
            {
                colors.Add(lab.GetPixel(x, y));
            }
        }

        float sum = 0;
        int count = 0;
        foreach (Color color in colors)
        {
            float step = float.MaxValue;
            foreach (Color other in colors)
            {
                float lightness = Mathf.Abs(other.R - color.R);
                float chroma = new Vector2(other.G - color.G, other.B - color.B).Length();
                // A neighbour is a colour whose distance in a and b is less than half its lightness difference. The
                // distance can be large even when chroma is the same, as between two hues.
                if (lightness > 0 && chroma < 0.5f * lightness)
                {
                    step = Mathf.Min(step, lightness);
                }
            }
            if (step < float.MaxValue)
            {
                sum += step;
                count++;
            }
        }
        // The 0.75 matches the values chosen by eye for two palettes, 0.07 and 0.12.
        return count > 0 ? 0.75f * sum / count : 0;
    }

    /// <summary>
    /// Converts a linear RGB colour to Oklab, except that lightness has Ottosson's toe applied, as in Okhsl. Lightness
    /// is in red, and the a and b components are in green and blue. Must match <c>linear_to_oklab</c> in
    /// <c>mode_x.gdshader</c>, because the shader compares its pixels with these colours.
    /// </summary>
    private static Color LinearToOklab(Color c)
    {
        // Linear RGB to cone responses, then cube roots, then Oklab's matrix.
        float l = MathF.Cbrt(0.4122214708f * c.R + 0.5363325363f * c.G + 0.0514459929f * c.B);
        float m = MathF.Cbrt(0.2119034982f * c.R + 0.6806995451f * c.G + 0.1073969566f * c.B);
        float s = MathF.Cbrt(0.0883024619f * c.R + 0.2817188376f * c.G + 0.6299787005f * c.B);

        float lightness = 0.2104542553f * l + 0.7936177850f * m - 0.0040720468f * s;
        float a = 1.9779984951f * l - 2.4285922050f * m + 0.4505937099f * s;
        float b = 0.0259040371f * l + 0.7827717662f * m - 0.8086757660f * s;

        // Ottosson's toe, which bends lightness near black so that equal steps look more equal.
        const float k1 = 0.206f;
        const float k2 = 0.03f;
        const float k3 = (1 + k1) / (1 + k2);
        float x = k3 * lightness - k1;
        return new Color(0.5f * (x + MathF.Sqrt(x * x + 4 * k2 * k3 * lightness)), a, b);
    }
}

using Godot;

namespace BodyCheck.Look;

/// <summary>
/// Snaps each colour drawn so far in its viewport, including the 3D world and canvas layers below this one, to the
/// nearest colour of the <see cref="Palette"/>, so that the world looks as if it were drawn with the palette. Canvas
/// layers above it, such as the pause menu, are not recoloured. Add it to the viewport that contains the world.
/// </summary>
public partial class ColorPass : CanvasLayer
{
    private readonly ShaderMaterial _material = new() { Shader = GD.Load<Shader>("res://bodycheck/look/mode_x.gdshader") };

    /// <summary>
    /// Shows the palette's colours across the whole screen, in place of the game, when <see cref="PaletteShown"/> is
    /// set.
    /// </summary>
    private readonly TextureRect _paletteCard = new()
    {
        StretchMode = TextureRect.StretchModeEnum.Scale,
        TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        MouseFilter = Control.MouseFilterEnum.Ignore,
        Visible = false,
    };

    private bool _dither;
    private float _lightnessSpread; // Calculated from the palette
    private float _chromaSpread = 0.015f; // Set by hand, from experimentation

    public ColorPass()
    {
        Layer = (int)CanvasRole.PostProcess;

        Image palette = Palette.CreateImage();
        // The nearest colour is found in Oklab, where distances match perceived differences.
        Image paletteLab = Palette.ToOklab(palette);

        ImageTexture paletteTexture = ImageTexture.CreateFromImage(palette);
        ImageTexture paletteLabTexture = ImageTexture.CreateFromImage(paletteLab);

        _paletteCard.Texture = paletteTexture;
        _paletteCard.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_paletteCard);

        _material.SetShaderParameter("palette", paletteTexture);
        _material.SetShaderParameter("palette_lab", paletteLabTexture);
        Dither = _dither;
        LightnessSpread = Palette.LightnessSpread(paletteLab);
        ChromaSpread = _chromaSpread;

        // Added after the palette card, so the pass draws over the card.
        var rect = new ColorRect { Material = _material, MouseFilter = Control.MouseFilterEnum.Ignore };
        rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(rect);
    }

    /// <summary>
    /// Whether the palette card is shown. While it is, the game can't be seen. The card is under the colour pass, so
    /// the colours shown are the palette after the pass has recoloured them, as in the game. They are also dithered if
    /// <see cref="Dither"/> is set.
    /// </summary>
    public bool PaletteShown
    {
        get => _paletteCard.Visible;
        set => _paletteCard.Visible = value;
    }

    /// <summary>
    /// Whether to dither. Dithering adds an ordered pattern to each pixel's colour before the pixel is snapped, so that
    /// colours between palette colours show as a mix of them. Off by default, which leaves solid bands.
    /// </summary>
    public bool Dither
    {
        get => _dither;
        set
        {
            _dither = value;
            _material.SetShaderParameter("dither", value);
        }
    }

    /// <summary>
    /// The scale of the lightness dithering offsets, in Oklab lightness. The offsets span three quarters of it. On a
    /// palette that formed a lattice, it would be one step of the lattice. It starts at
    /// <see cref="Palette.LightnessSpread"/> of the palette, and <see cref="LookSwitches"/> tunes it from there. Too
    /// small leaves bands, and too large mixes colours that are far apart. Negative values are set to zero. Only used
    /// when <see cref="Dither"/> is set.
    /// </summary>
    public float LightnessSpread
    {
        get => _lightnessSpread;
        set
        {
            _lightnessSpread = Mathf.Max(value, 0);
            _material.SetShaderParameter("lightness_spread", _lightnessSpread);
        }
    }

    /// <summary>
    /// The scale of the dithering offsets applied to each of Oklab's a and b, separately. The offsets span three
    /// quarters of it. On a palette that formed a lattice, it would be one step of the lattice. It starts at a value
    /// found by experiment, and <see cref="LookSwitches"/> tunes it from there. Too small leaves bands, and too large
    /// mixes colours that are far apart. Negative values are set to zero. Only used when <see cref="Dither"/> is set.
    /// </summary>
    public float ChromaSpread
    {
        get => _chromaSpread;
        set
        {
            _chromaSpread = Mathf.Max(value, 0);
            _material.SetShaderParameter("chroma_spread", _chromaSpread);
        }
    }
}

using System;
using System.Numerics;

namespace AetherVoice;

internal readonly record struct GameThemePalette(Vector4 Background, Vector4 Surface, Vector4 Highlight,
    Vector4 Text, Vector4 Border)
{
    public static GameThemePalette Create(byte theme, Vector4 gameText)
    {
        var (background, surface, highlight, border) = theme switch
        {
            0 => (Rgb(0.10f, 0.10f, 0.12f), Rgb(0.19f, 0.19f, 0.21f), Rgb(0.38f, 0.33f, 0.23f), Rgb(0.48f, 0.43f, 0.34f)),
            1 => (Rgb(0.88f, 0.86f, 0.81f), Rgb(0.76f, 0.73f, 0.67f), Rgb(0.76f, 0.70f, 0.62f), Rgb(0.50f, 0.46f, 0.39f)),
            2 => (Rgb(0.07f, 0.13f, 0.29f), Rgb(0.11f, 0.21f, 0.40f), Rgb(0.22f, 0.37f, 0.59f), Rgb(0.55f, 0.58f, 0.66f)),
            3 => (Rgb(0.08f, 0.15f, 0.23f), Rgb(0.14f, 0.25f, 0.35f), Rgb(0.25f, 0.40f, 0.53f), Rgb(0.42f, 0.54f, 0.62f)),
            4 => (Rgb(0.88f, 0.89f, 0.88f), Rgb(0.76f, 0.79f, 0.79f), Rgb(0.65f, 0.70f, 0.70f), Rgb(0.49f, 0.54f, 0.54f)),
            5 => (Rgb(0.10f, 0.19f, 0.15f), Rgb(0.16f, 0.28f, 0.22f), Rgb(0.26f, 0.42f, 0.33f), Rgb(0.43f, 0.55f, 0.47f)),
            6 => (Rgb(0.16f, 0.17f, 0.18f), Rgb(0.25f, 0.26f, 0.27f), Rgb(0.39f, 0.40f, 0.41f), Rgb(0.54f, 0.55f, 0.56f)),
            7 => (Rgb(0.92f, 0.84f, 0.88f), Rgb(0.84f, 0.74f, 0.79f), Rgb(0.76f, 0.65f, 0.71f), Rgb(0.60f, 0.47f, 0.53f)),
            _ => throw new ArgumentOutOfRangeException(nameof(theme), theme, "Unknown game UI theme."),
        };
        gameText.W = 1f;
        return new GameThemePalette(background, surface, highlight, gameText, border);
    }

    private static Vector4 Rgb(float r, float g, float b) => new(r, g, b, 1f);
}

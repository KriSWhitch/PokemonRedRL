using System.Numerics;

namespace PokemonRedRL.Vision;

public static class VisualNoveltySignature
{
    public const string Version = "dhash64-center-9x8-luma601-v1";

    public static ulong Compute(Frame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);

        Span<byte> luminance = stackalloc byte[72];
        var pixels = frame.Rgb.Span;
        for (var y = 0; y < 8; y++)
        {
            var sourceY = (int)Math.Min(frame.Height - 1L, ((2L * y + 1) * frame.Height) / 16);
            for (var x = 0; x < 9; x++)
            {
                var sourceX = (int)Math.Min(frame.Width - 1L, ((2L * x + 1) * frame.Width) / 18);
                var offset = (sourceY * frame.Width + sourceX) * 3;
                luminance[y * 9 + x] = (byte)((77 * pixels[offset] + 150 * pixels[offset + 1] +
                    29 * pixels[offset + 2] + 128) >> 8);
            }
        }

        ulong signature = 0;
        for (var y = 0; y < 8; y++)
        for (var x = 0; x < 8; x++)
        {
            if (luminance[y * 9 + x] > luminance[y * 9 + x + 1])
                signature |= 1UL << (y * 8 + x);
        }

        return signature;
    }

    public static int Distance(ulong left, ulong right) => BitOperations.PopCount(left ^ right);
}

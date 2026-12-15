using UnityEngine;

/// <summary>
/// Soft ink colors for Eternal Atlas accents — readable on dark panels, not neon.
/// </summary>
public static class AtlasCategoryPalette
{
    public static Color For(CardCategory category)
    {
        switch (category)
        {
            case CardCategory.Science: return Hex(0x6EC8FF);
            case CardCategory.History: return Hex(0xE2B56F);
            case CardCategory.Geography: return Hex(0x6FDBA8);
            case CardCategory.Arts: return Hex(0xE39AD4);
            case CardCategory.Nature: return Hex(0x8FCF6A);
            case CardCategory.Technology: return Hex(0x7AD7E8);
            case CardCategory.Mythology: return Hex(0xC9A6FF);
            case CardCategory.Literature: return Hex(0xF0C27A);
            case CardCategory.Music: return Hex(0xFF9E9E);
            default: return Hex(0xA8B7D4);
        }
    }

    public static Color Dim(CardCategory category, float alpha = 0.35f)
    {
        Color c = For(category);
        c.a = alpha;
        return c;
    }

    private static Color Hex(int rgb)
    {
        float r = ((rgb >> 16) & 0xFF) / 255f;
        float g = ((rgb >> 8) & 0xFF) / 255f;
        float b = (rgb & 0xFF) / 255f;
        return new Color(r, g, b, 1f);
    }
}

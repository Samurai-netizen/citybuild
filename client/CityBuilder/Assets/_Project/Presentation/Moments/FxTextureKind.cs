#nullable enable

namespace CityBuilder.Client.Presentation.Moments
{
    /// <summary>
    /// Accepted Era I effect textures under <c>Art/Resources/Fx/</c> used by <see cref="BillboardFxPool"/> (M1-08 part B).
    /// </summary>
    public enum FxTextureKind
    {
        /// <summary>Construction and completion dust puff (<c>fx_dust</c>).</summary>
        Dust,

        /// <summary>Upgrade, goal, and research sparkle (<c>fx_sparkle</c>).</summary>
        Sparkle,

        /// <summary>Coin glint burst (<c>fx_coin_glint</c>).</summary>
        CoinGlint,

        /// <summary>Drifting leaf (<c>fx_leaf</c>).</summary>
        Leaf,

        /// <summary>Mill or bakery flour puff (<c>fx_flour</c>).</summary>
        Flour,

        /// <summary>Woodcutter or sawmill wood chips (<c>fx_chips</c>).</summary>
        Chips,
    }
}

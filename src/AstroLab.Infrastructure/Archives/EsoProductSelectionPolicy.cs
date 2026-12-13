namespace AstroLab.Infrastructure.Archives;

/// <summary>
/// Picks the single best downloadable product from an ESO DataLink product list, restricted to
/// FITS-looking filenames/formats (as <see cref="MastProductSelectionPolicy"/> does for MAST) and
/// scored by public data rights, the primary (<c>#this</c>) product semantic, and calibration
/// level, in that order of weight.
/// </summary>
public static class EsoProductSelectionPolicy
{
    private const string PublicDataRights = "PUBLIC";
    private const string PrimaryProductSemantics = "#this";
    private const string FitsExtension = ".fits";
    private const string FitsFormatToken = "fits";
    private const int PublicDataRightsScore = 1000;
    private const int PrimaryProductScore = 100;
    private const int CalibrationLevelScoreMultiplier = 10;

    public static EsoProduct? SelectBest(IReadOnlyList<EsoProduct> products)
    {
        EsoProduct? best = null;
        var bestScore = int.MinValue;

        foreach (var product in products)
        {
            if (!LooksLikeFits(product))
            {
                continue;
            }

            var score = Score(product);

            if (score <= bestScore)
            {
                continue;
            }

            bestScore = score;

            best = product;
        }

        return best;
    }

    private static int Score(EsoProduct product)
    {
        var score = 0;

        if (string.Equals(product.DataRights, PublicDataRights, StringComparison.OrdinalIgnoreCase))
        {
            score += PublicDataRightsScore;
        }

        if (string.Equals(product.ProductType, PrimaryProductSemantics, StringComparison.OrdinalIgnoreCase))
        {
            score += PrimaryProductScore;
        }

        score += (product.CalibrationLevel ?? 0) * CalibrationLevelScoreMultiplier;

        return score;
    }

    private static bool LooksLikeFits(EsoProduct product)
    {
        if (product.Format?.Contains(FitsFormatToken, StringComparison.OrdinalIgnoreCase) == true)
        {
            return true;
        }

        var name = product.FileName ?? product.DataUri;

        return name.EndsWith(FitsExtension, StringComparison.OrdinalIgnoreCase);
    }
}

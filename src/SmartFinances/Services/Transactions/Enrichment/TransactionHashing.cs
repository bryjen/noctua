using System.Text.RegularExpressions;
using SmartFinances.Models.Transactions;

namespace SmartFinances.Services.Transactions.Enrichment;

// YO IF YOU'RE GOING TO MODIFY THE RULES, DON'T FORGET TO INCREMENT `NormalizerVersion`

/// Functionality related to hashing transactions for the enrichment cache. A normalized form of a transaction description,
/// programatically stripping as much noise as possible.
public static partial class TransactionHashing
{
    /// Version of the normalization rules. Stored on cache rows (`EnrichmentCache.NormalizerVersion`).
    /// Any change to the rules MUST bump <see cref="NormalizerVersion"/> so cached rows produced by older rules can be invalidated.
    public const int NormalizerVersion = 1;
    private const int MaxKeyLength = 128;

    public static string GetDescriptor(this Transaction transaction) => 
        Normalize(transaction.Description);

    /// Normalizes a raw description into a descriptor key. Returns an empty string for null/blank input.
    public static string Normalize(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        var upper = raw.Trim().ToUpperInvariant();

        // order matters: phone numbers first, otherwise the generic digit-run rule would mangle them piecemeal
        var s = PhoneRegex().Replace(upper, " ");   // 855-123-4567, (855) 123 4567
        s = StoreNumberRegex().Replace(s, " ");          // #1700, # 0775
        s = ReferenceCodeRegex().Replace(s, " ");        // mixed letters + digits: T86KDKX0Y5, MJ3LO9AN2
        s = DigitRunRegex().Replace(s, " ");             // standalone digit runs of 3+ (never the first token)
        s = WhitespaceRegex().Replace(s, " ").Trim();

        if (s.Length == 0)
        {
            s = upper;
        }

        return s.Length <= MaxKeyLength ? s : s[..MaxKeyLength];
    }

    [GeneratedRegex(@"\(?\b\d{3}\)?[\s.-]?\d{3}[\s.-]?\d{4}\b")]
    private static partial Regex PhoneRegex();

    [GeneratedRegex(@"#\s*\d+")]
    private static partial Regex StoreNumberRegex();

    // 6+ char alphanumeric token containing at least one digit and one letter
    [GeneratedRegex(@"\b(?=[A-Z0-9]*\d)(?=[A-Z0-9]*[A-Z])[A-Z0-9]{6,}\b")]
    private static partial Regex ReferenceCodeRegex();

    // (?<!^) keeps a leading number that is part of the name, e.g. "99 RANCH", "7-ELEVEN"
    [GeneratedRegex(@"(?<!^)\b\d{3,}\b")]
    private static partial Regex DigitRunRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}

namespace SmartFinances.Web.Pages.Finances.Transactions.Components.Filter;

public static class TextUtils
{
    public static bool HasTrailingColon(string input)
    {
        if (string.IsNullOrEmpty(input)) return false;

        for (int i = input.Length - 1; i >= 0; i--)
        {
            char c = input[i];

            if (c == ':') return true;
            if (c == ' ') return false;
        }

        return false;
    }

    public static string GetCurrentToken(string fullInput)
    {
        if (string.IsNullOrWhiteSpace(fullInput))
            return string.Empty;

        ReadOnlySpan<char> span = fullInput.AsSpan();
        int lastSpaceIndex = span.LastIndexOf(' ');
        return lastSpaceIndex == -1
            ? fullInput
            : span.Slice(lastSpaceIndex + 1).ToString();
    }

    public static string RemoveCurrentToken(string fullInput)
    {
        if (string.IsNullOrEmpty(fullInput))
            return string.Empty;
        int lastDelimiterIndex = fullInput.LastIndexOfAny([' ', ':']);
        if (lastDelimiterIndex == -1)
            return string.Empty;
        return fullInput.Substring(0, lastDelimiterIndex + 1);
    }
}
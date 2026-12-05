using System.Globalization;
using System.Text;
using VoidCore.Model.Functional;

namespace VoidCore.Model.Text;

public static partial class TextHelpers
{
    /// <summary>
    /// Turn a string, such as an article title, into a slug.
    /// Removes all accents, special characters, additional spaces.
    /// Replaces spaces with hyphens and lowercases it.
    /// Adapted from https://www.c-sharpcorner.com/blogs/make-url-slugs-in-asp-net-using-c-sharp2
    /// </summary>
    /// <param name="phrase">The original string</param>
    /// <param name="maxLength">Max number of characters for the final slug</param>
    /// <param name="splitOnWord">When true, partial words after truncation will be removed. A single word longer than the max length is cut instead.</param>
    /// <exception cref="ArgumentOutOfRangeException">The max length is negative</exception>
    public static string Slugify(this string? phrase, int? maxLength = null, bool splitOnWord = false)
    {
        if (maxLength < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxLength), maxLength, "The max length can't be negative.");
        }

        if (string.IsNullOrWhiteSpace(phrase))
        {
            return string.Empty;
        }

        var output = Collapse(phrase.RemoveAccents().ToLowerInvariant());

        // Shorten if needed
        if (maxLength.HasValue && output.Length > maxLength)
        {
            var fullLengthOutput = output;

            // Shorten to max length then remove trailing hyphen if any.
            output = output[..maxLength.Value].TrimEnd('-');

            if (splitOnWord)
            {
                // Check to see if the character after truncation is a hyphen
                var isLastWordIncomplete = fullLengthOutput[output.Length] != '-';

                if (isLastWordIncomplete)
                {
                    // A single long word has no word break to cut at, so keep the hard cut.
                    var lastHyphen = output.LastIndexOf('-');
                    output = lastHyphen > 0 ? output[..lastHyphen] : output;
                }
            }
        }

        return output;
    }

    // Keeps ASCII letters and digits, and the transliteration of letters that have no accent to remove. Runs of whitespace and hyphens
    // become one hyphen, and special characters are dropped. No hyphen starts or ends the result. A single pass, so it can't backtrack
    // or time out on any input.
    private static string Collapse(string text)
    {
        var builder = new StringBuilder(text.Length);
        var pendingHyphen = false;

        foreach (var c in text)
        {
            var transliterated = char.IsAscii(c) ? null : Transliterate(c);

            if (transliterated is not null || char.IsAsciiLetterOrDigit(c))
            {
                if (pendingHyphen && builder.Length > 0)
                {
                    builder.Append('-');
                }

                pendingHyphen = false;

                if (transliterated is null)
                {
                    builder.Append(c);
                }
                else
                {
                    builder.Append(transliterated);
                }
            }
            else if (c == '-' || char.IsWhiteSpace(c))
            {
                pendingHyphen = true;
            }
        }

        return builder.ToString();
    }

    // Lowercase letters that don't decompose into a base letter and an accent, so RemoveAccents leaves them alone. Returns null for any other character.
    private static string? Transliterate(char c)
    {
        return c switch
        {
            'ß' => "ss",
            'æ' => "ae",
            'œ' => "oe",
            'þ' => "th",
            'ø' => "o",
            'ł' => "l",
            'đ' => "d",
            'ð' => "d",
            'ħ' => "h",
            'ı' => "i",
            _ => null,
        };
    }

    /// <summary>
    /// Removes all accents from the input string.
    /// </summary>
    /// <param name="text">The input string.</param>
    private static string RemoveAccents(this string text)
    {
        text = text.Normalize(NormalizationForm.FormD);

        // Remove modifier characters
        var chars = text
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray();

        return new string(chars).Normalize(NormalizationForm.FormC);
    }
}

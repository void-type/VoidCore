using System.Globalization;
using VoidCore.Model.Guards;

namespace VoidCore.Model.Text;

public static partial class TextHelpers
{
    // Characters that are invalid in a file name on at least one platform, so a name is safe to move between Windows and Linux.
    private static readonly char[] _invalidFileNameChars = [.. Path.GetInvalidFileNameChars()
        .Concat(Enumerable.Range(0, 32).Select(i => (char)i))
        .Concat("<>:\"/\\|?*")
        .Distinct()];

    private static readonly HashSet<string> _reservedFileNames = new(
        new[] { "CON", "PRN", "AUX", "NUL", "CONIN$", "CONOUT$" }
            .Concat(Enumerable.Range(0, 10).SelectMany(i => new[] { string.Create(CultureInfo.InvariantCulture, $"COM{i}"), string.Create(CultureInfo.InvariantCulture, $"LPT{i}") })),
        StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Makes a string safe to use as a single file name on Windows and Linux. Replaces characters that are invalid in a file name
    /// (including path separators and ':'), "..", and trailing dots and spaces. Names that Windows reserves for devices (CON, NUL,
    /// COM1, and so on, with or without an extension) are prefixed with the replacement. A name that would otherwise be empty
    /// becomes the replacement (or "_" when the replacement is blank or only dots and spaces), so the result is never blank. If the
    /// replacement itself contains invalid characters or "..", those are removed from it. This doesn't make a path safe: use it on
    /// the file name only, then combine it with a trusted folder.
    /// </summary>
    /// <param name="fileName">File name</param>
    /// <param name="replacement">Replacement for illegal characters</param>
    public static string GetSafeFileName(this string fileName, string replacement = "_")
    {
        fileName.EnsureNotNull();
        replacement = CleanReplacement(replacement.EnsureNotNull(), _invalidFileNameChars);

        var safeName = RemoveRepeatedDots(string.Join(replacement, fileName.Split(_invalidFileNameChars)), replacement)
            .TrimEnd('.', ' ');

        // A blank or dots-only replacement would make an empty, whitespace, or "." name, so those fall back to an underscore.
        var fallback = replacement.Trim().TrimEnd('.', ' ');

        if (fallback.Length == 0)
        {
            fallback = "_";
        }

        if (safeName.Length == 0)
        {
            return fallback;
        }

        var stem = safeName.Split('.')[0].TrimEnd();

        return _reservedFileNames.Contains(stem)
            ? fallback + safeName
            : safeName;
    }

    /// <summary>
    /// Replaces invalid characters and ".." in a path to a file. This is not a sandbox: absolute and rooted paths are left intact, so
    /// always check that the path starts with your expected location, and use <see cref="GetSafeFileName"/> on user-supplied file names
    /// before combining them with a folder.
    /// </summary>
    /// <param name="filePath">File path</param>
    /// <param name="replacement">Replacement for illegal characters. Invalid characters and ".." in it are removed.</param>
    public static string GetSafeFilePath(this string filePath, string replacement = "_")
    {
        filePath.EnsureNotNull();
        var invalidChars = Path.GetInvalidPathChars();
        replacement = CleanReplacement(replacement.EnsureNotNull(), invalidChars);

        return RemoveRepeatedDots(string.Join(replacement, filePath.Split(invalidChars)), replacement);
    }

    // A replacement with invalid characters or ".." would put back what is being removed, so it is cleaned instead of rejected.
    private static string CleanReplacement(string replacement, char[] invalidChars)
    {
        return RemoveRepeatedDots(string.Concat(replacement.Where(c => Array.IndexOf(invalidChars, c) < 0)), string.Empty);
    }

    // Replacing ".." once can leave a new one behind, for example "...." or ". ." around a replacement of ".".
    private static string RemoveRepeatedDots(string value, string replacement)
    {
        while (value.Contains("..", StringComparison.Ordinal))
        {
            value = value.Replace("..", replacement, StringComparison.Ordinal);
        }

        return value;
    }
}

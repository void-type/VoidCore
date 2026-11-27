using System.Net;
using VoidCore.Model.Guards;

namespace VoidCore.Model.Text;

public static partial class TextHelpers
{
    /// <summary>
    /// Make an anchor tag string. The caption and URL are HTML-encoded, so they can't inject markup or attributes. The URL itself isn't
    /// checked: validate a URL that comes from user input (for example, allow only http and https) before you link to it, because a
    /// scheme like "javascript:" runs script when it's clicked.
    /// </summary>
    /// <param name="caption">The text shown to the user. It is HTML-encoded.</param>
    /// <param name="urlSegments">A series of url segments to be joined with "/"</param>
    public static string Link(string caption, params string[] urlSegments)
    {
        caption.EnsureNotNull();
        urlSegments.EnsureNotNull();

        var url = string.Join("/", urlSegments);

        return $"<a href=\"{WebUtility.HtmlEncode(url)}\">{WebUtility.HtmlEncode(caption)}</a>";
    }
}

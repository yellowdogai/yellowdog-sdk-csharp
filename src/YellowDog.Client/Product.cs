using System;
using System.Text.RegularExpressions;

namespace YellowDog.Client;

/// <summary>
/// Identifies an application in the User-Agent header that the SDK sends. The SDK adds it after its own version and
/// the .NET version, such as <c>yd/1.1.0 yellowdog-sdk-csharp/0.1.0 dotnet/10.0.1 my-app/1.2.0</c>.
/// </summary>
/// <remarks>
/// The name and version should each be a token, as defined in
/// <see href="https://www.rfc-editor.org/info/rfc9110/#section-5.6.2">RFC 9110 section 5.6.2</see>. That is one or
/// more ASCII letters, digits or any of <c>!#$%&amp;'*+-.^_`|~</c>. If either isn't, a token is sent in its place.
/// Whitespace at either end is removed, and other whitespace becomes <c>_</c>. A slash becomes <c>#</c>. Other control
/// characters are removed, and any other character that isn't allowed becomes <c>_</c>. A name or version left empty
/// is sent as <c>unknown</c>.
/// </remarks>
public sealed partial record Product
{
    /// <summary>
    /// Creates a product with the given name and version.
    /// </summary>
    /// <param name="name">The application's name, such as its package or assembly name.</param>
    /// <param name="version">The application's version.</param>
    /// <exception cref="ArgumentNullException">The name or version is null.</exception>
    public Product(string name, string version)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(version);
        Name = Sanitise(name);
        Version = Sanitise(version);
    }

    /// <summary>
    /// The application's name, as a token.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// The application's version, as a token.
    /// </summary>
    public string Version { get; }

    // Java's Character.isWhitespace characters, as in the Python SDK. .NET's own whitespace differs: it includes
    // U+0085 and the non-breaking spaces U+00A0, U+2007 and U+202F, and leaves out U+001C to U+001F.
    private const string JavaWhitespace =
            "\t\n\v\f\r\u001C\u001D\u001E\u001F \u1680\u2000\u2001\u2002\u2003\u2004\u2005\u2006\u2008\u2009"
            + "\u200A\u2028\u2029\u205F\u3000";

    private static readonly char[] JavaWhitespaceCharacters = JavaWhitespace.ToCharArray();

    // Matches the Java and Python SDKs, so every SDK sends the same token for the same value.
    private static string Sanitise(string value)
    {
        if (Token().IsMatch(value))
        {
            return value;
        }

        string sanitised = Whitespace().Replace(value.Trim(JavaWhitespaceCharacters), "_").Replace('/', '#');
        sanitised = NotTokenCharacter().Replace(Control().Replace(sanitised, ""), "_");
        return sanitised.Length == 0 ? "unknown" : sanitised;
    }

    [GeneratedRegex(@"\A[!#$%&'*+\-.^_`|~0-9A-Za-z]+\z")]
    private static partial Regex Token();

    [GeneratedRegex("[" + JavaWhitespace + "]")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"\p{Cc}")]
    private static partial Regex Control();

    [GeneratedRegex(@"[^!#$%&'*+\-.^_`|~0-9A-Za-z]")]
    private static partial Regex NotTokenCharacter();
}

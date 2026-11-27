using System.Diagnostics.CodeAnalysis;
using System.Text;
using VoidCore.Model.Functional;
using VoidCore.Model.Guards;

namespace VoidCore.Model.Responses.Files;

/// <summary>
/// The contents of a file.
/// </summary>
public class FileContent : ValueObject
{
    /// <summary>
    /// Create a new file contents using bytes.
    /// </summary>
    /// <param name="content">The content of the file.</param>
    public FileContent(byte[] content)
    {
        content.EnsureNotNull();
        AsBytes = content;
    }

    /// <summary>
    /// Create a new file contents using a string. Will be decoded from UTF8 to bytes internally.
    /// </summary>
    /// <param name="content">The content of the file.</param>
    public FileContent(string content)
    {
        content.EnsureNotNull();
        AsBytes = Encoding.UTF8.GetBytes(content);
    }

    /// <summary>
    /// Returns the contents of the file in bytes.
    /// </summary>
    public byte[] AsBytes { get; }

    /// <summary>
    /// Returns the contents encoded as a UTF8 string.
    /// </summary>
    public override string ToString() => Encoding.UTF8.GetString(AsBytes);

    /// <inheritdoc/>
    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return new BytesComponent(AsBytes);
    }

    // Compares the bytes directly. Equality, hashing, and ordering don't copy or convert a possibly large file to another form first.
    [SuppressMessage("Major Code Smell", "S1210:Equals and the comparison operators should be overridden when implementing IComparable", Justification = "Private component that is only compared through ValueObject.")]
    [SuppressMessage("Design", "MA0097:A class that implements IComparable<T> or IComparable should override comparison operators", Justification = "Private component that is only compared through ValueObject.")]
    private sealed class BytesComponent : IComparable, IEquatable<BytesComponent>
    {
        private readonly byte[] _bytes;

        public BytesComponent(byte[] bytes)
        {
            _bytes = bytes;
        }

        public bool Equals(BytesComponent? other)
        {
            return other is not null && _bytes.AsSpan().SequenceEqual(other._bytes);
        }

        public override bool Equals(object? obj)
        {
            return Equals(obj as BytesComponent);
        }

        public override int GetHashCode()
        {
            var hash = new HashCode();
            hash.AddBytes(_bytes);
            return hash.ToHashCode();
        }

        public int CompareTo(object? obj)
        {
            return obj is BytesComponent other
                ? _bytes.AsSpan().SequenceCompareTo(other._bytes)
                : 1;
        }
    }
}

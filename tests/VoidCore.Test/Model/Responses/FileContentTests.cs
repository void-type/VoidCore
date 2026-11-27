using VoidCore.Model.Responses.Files;
using Xunit;

namespace VoidCore.Test.Model.Responses;

public class FileContentTests
{
    [Fact]
    public void Contents_with_the_same_bytes_are_equal_and_share_a_hash()
    {
        var a = new FileContent(new byte[] { 1, 2, 3 });
        var b = new FileContent(new byte[] { 1, 2, 3 });

        Assert.True(a == b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.Equal(new FileContent("same"), new FileContent("same"));
    }

    [Fact]
    public void Contents_with_different_bytes_are_not_equal()
    {
        Assert.True(new FileContent(new byte[] { 1, 2, 3 }) != new FileContent(new byte[] { 1, 2, 4 }));
        Assert.True(new FileContent(new byte[] { 1, 2 }) != new FileContent(new byte[] { 1, 2, 0 }));
    }

    [Fact]
    public void Contents_order_by_their_bytes()
    {
        Assert.True(new FileContent(new byte[] { 1, 2 }) < new FileContent(new byte[] { 1, 3 }));
        Assert.True(new FileContent(new byte[] { 1, 2 }) < new FileContent(new byte[] { 1, 2, 0 }));
        Assert.True(new FileContent(new byte[] { 9 }) > new FileContent(new byte[] { 1, 2, 3 }));
    }
}

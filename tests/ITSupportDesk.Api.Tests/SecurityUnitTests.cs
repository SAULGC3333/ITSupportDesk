using ITSupportDesk.Api.Security;

namespace ITSupportDesk.Api.Tests;

public class SecurityUnitTests
{
    [Fact]
    public void Hash_IsSaltedAndVerifiable()
    {
        var first = PasswordHasher.Hash("secreto-123");
        var second = PasswordHasher.Hash("secreto-123");

        Assert.NotEqual(first, second); // sal aleatoria distinta
        Assert.DoesNotContain("secreto-123", first);
        Assert.True(PasswordHasher.Verify("secreto-123", first));
        Assert.True(PasswordHasher.Verify("secreto-123", second));
    }

    [Fact]
    public void Verify_RejectsWrongPasswordsAndMissingOrMalformedHashes()
    {
        var hash = PasswordHasher.Hash("secreto-123");

        Assert.False(PasswordHasher.Verify("otra", hash));
        Assert.False(PasswordHasher.Verify("secreto-123", null));
        Assert.False(PasswordHasher.Verify("secreto-123", "no-es-un-hash"));
    }

    [Fact]
    public void GeneratedPasswords_HaveRequestedLengthAndAreNotRepeated()
    {
        var a = PasswordGenerator.Create();
        var b = PasswordGenerator.Create();

        Assert.Equal(14, a.Length);
        Assert.Equal(20, PasswordGenerator.Create(20).Length);
        Assert.NotEqual(a, b);
    }
}

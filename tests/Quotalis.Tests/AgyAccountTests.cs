using Quotalis.Core.Providers.Gemini;

namespace Quotalis.Tests;

public sealed class AgyAccountTests
{
    [Theory]
    [InlineData("Signed in as someone@example.com (Google OAuth).\n", "someone@example.com")]
    [InlineData("\r\nSigned in as someone@example.com.\r\n", "someone@example.com")]
    [InlineData("Signed in as Some One (Google OAuth).", "Some One")]
    public void Login_status_names_the_account(string output, string expected) =>
        Assert.Equal(expected, AgyCli.ParseAccount(output));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Not signed in.")]
    [InlineData("Signed in as  (Google OAuth).")]
    public void No_account_when_the_answer_names_none(string? output) =>
        Assert.Null(AgyCli.ParseAccount(output));
}

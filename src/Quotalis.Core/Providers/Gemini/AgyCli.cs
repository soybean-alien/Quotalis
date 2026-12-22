using System.Diagnostics;
using Quotalis.Core.Diagnostics;

namespace Quotalis.Core.Providers.Gemini;

/// <summary>
/// Runs the Antigravity CLI (<c>agy usage --json</c>) hidden and returns what it printed. It shares the Antigravity
/// app's Google sign-in, and asks Google for the same plan figures the app shows in Settings, Models &amp; Usage.
/// Null when the CLI is not installed, fails or takes too long.
/// </summary>
public static class AgyCli
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan StatusTimeout = TimeSpan.FromSeconds(15);

    /// <summary>Where the installer puts it (<c>%LOCALAPPDATA%\agy\bin\agy.exe</c>), else the first <c>agy.exe</c> on PATH.</summary>
    public static string? Find()
    {
        var standard = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "agy", "bin", "agy.exe");
        if (File.Exists(standard))
        {
            return standard;
        }

        foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            try
            {
                var candidate = Path.Combine(dir.Trim('"'), "agy.exe");
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
            catch (ArgumentException)
            {
                // A malformed PATH entry.
            }
        }

        return null;
    }

    /// <summary>What <c>agy usage --json</c> printed, or null when it is missing, fails or takes too long.</summary>
    public static async Task<string?> ReadUsageAsync(CancellationToken cancellationToken) =>
        (await RunAsync(["usage", "--json"], Timeout, "agy usage", cancellationToken).ConfigureAwait(false))?.Output;

    /// <summary>
    /// The CLI's Google sign-in, from <c>agy login --status</c> (exit 0 signed in, 1 signed out). Its output names the
    /// account ("Signed in as … (Google OAuth)."), which is shown in Settings and never logged.
    /// </summary>
    public static async Task<AgyAccount> GetAccountAsync(CancellationToken cancellationToken)
    {
        if (Find() is null)
        {
            return new AgyAccount(AgySignInState.Missing, null);
        }

        var result = await RunAsync(["login", "--status"], StatusTimeout, "agy login --status", cancellationToken).ConfigureAwait(false);
        return result switch
        {
            { ExitCode: 0 } r => new AgyAccount(AgySignInState.SignedIn, ParseAccount(r.Output)),
            { ExitCode: 1 } => new AgyAccount(AgySignInState.SignedOut, null),
            _ => new AgyAccount(AgySignInState.Unknown, null),
        };
    }

    /// <summary>The account name in <c>login --status</c>'s answer, or null when it names none.</summary>
    public static string? ParseAccount(string? output)
    {
        const string Prefix = "Signed in as ";
        var line = (output ?? string.Empty).Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.StartsWith(Prefix, StringComparison.Ordinal));
        if (line is null)
        {
            return null;
        }

        var name = line[Prefix.Length..];
        var end = name.IndexOf(" (", StringComparison.Ordinal);
        name = (end >= 0 ? name[..end] : name).TrimEnd('.').Trim();
        return name.Length == 0 ? null : name;
    }

    /// <summary>
    /// Starts <c>agy login</c> in its own console window, which opens Google's sign-in page in the browser. The window
    /// stays visible so anything agy asks is answered there; Quotalis never sees the password or the token.
    /// </summary>
    public static bool StartSignIn()
    {
        if (Find() is not { } exe)
        {
            return false;
        }

        try
        {
            using var process = Process.Start(new ProcessStartInfo(exe)
            {
                ArgumentList = { "login" },
                UseShellExecute = true,
                WorkingDirectory = Path.GetDirectoryName(exe)!,
            });
            return process is not null;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Log.Warn("gemini", "agy login could not start", new { error = ex.GetType().Name });
            return false;
        }
    }

    /// <summary>Runs <c>agy logout</c>, which clears the CLI's saved Google sign-in on this PC.</summary>
    public static async Task<bool> SignOutAsync(CancellationToken cancellationToken) =>
        (await RunAsync(["logout"], StatusTimeout, "agy logout", cancellationToken).ConfigureAwait(false))?.ExitCode == 0;

    private static async Task<(int ExitCode, string Output)?> RunAsync(string[] arguments, TimeSpan limit, string what, CancellationToken cancellationToken)
    {
        var exe = Find();
        if (exe is null)
        {
            return null;
        }

        using var process = new Process
        {
            StartInfo = new ProcessStartInfo(exe)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                WorkingDirectory = Path.GetDirectoryName(exe)!,
            },
        };
        foreach (var argument in arguments)
        {
            process.StartInfo.ArgumentList.Add(argument);
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(limit);
        try
        {
            process.Start();
            var output = process.StandardOutput.ReadToEndAsync(timeout.Token);
            _ = process.StandardError.ReadToEndAsync(timeout.Token);
            await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
            return (process.ExitCode, await output.ConfigureAwait(false));
        }
        catch (OperationCanceledException)
        {
            TryKill(process);
            if (!cancellationToken.IsCancellationRequested)
            {
                Log.Warn("gemini", what + " timed out");
            }

            return null;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
        {
            Log.Warn("gemini", what + " failed", new { error = ex.GetType().Name, ex.Message });
            return null;
        }
    }

    private static void TryKill(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
        }
    }
}

/// <summary>The Antigravity CLI's Google sign-in, as Settings shows it.</summary>
public enum AgySignInState
{
    Checking,

    /// <summary>No <c>agy.exe</c> in its install folder or on PATH.</summary>
    Missing,
    SignedOut,

    /// <summary>The <c>agy login</c> window is open; waiting for Google's page to finish.</summary>
    SigningIn,
    SignedIn,

    /// <summary>The CLI did not answer (timed out or failed).</summary>
    Unknown,
}

/// <param name="Account">The signed-in account's name (shown in Settings, never logged), when agy names one.</param>
public sealed record AgyAccount(AgySignInState State, string? Account);

using Quotalis.Core.Providers.Gemini;
using Microsoft.UI.Dispatching;

namespace Quotalis;

/// <summary>
/// Gemini plan usage's Google sign-in, which belongs to Antigravity's CLI (<c>agy</c>): Settings shows its state and
/// starts <c>agy login</c> or runs <c>agy logout</c>. Quotalis never sees the password or the token; it only asks
/// agy whether it is signed in.
/// </summary>
internal sealed class GeminiSignIn : IDisposable
{
    private static readonly TimeSpan SignInCheck = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan SignInGiveUp = TimeSpan.FromMinutes(5);

    private readonly DispatcherQueueTimer _timer;
    private readonly CancellationTokenSource _shutdown = new();
    private DateTimeOffset _signInStarted;
    private bool _checking;
    private bool _disposed;

    public GeminiSignIn(DispatcherQueue dispatcher)
    {
        _timer = dispatcher.CreateTimer();
        _timer.IsRepeating = false;
        _timer.Tick += (_, _) => _ = CheckAsync();
    }

    public event Action? Changed;

    /// <summary>Raised once a sign-in finishes (read plan usage now) and after a sign-out (forget the readings).</summary>
    public event Action<bool>? SignedInChanged;

    public AgySignInState State { get; private set; } = AgySignInState.Checking;

    /// <summary>The signed-in Google account as agy names it; shown in Settings only, never logged.</summary>
    public string? Account { get; private set; }

    public async Task CheckAsync()
    {
        if (_disposed || _checking)
        {
            return;
        }

        _checking = true;
        try
        {
            var account = await AgyCli.GetAccountAsync(_shutdown.Token);
            if (_disposed)
            {
                return;
            }

            var wasSignedIn = State == AgySignInState.SignedIn;
            if (State == AgySignInState.SigningIn && account.State != AgySignInState.SignedIn
                && DateTimeOffset.UtcNow - _signInStarted < SignInGiveUp)
            {
                // Still waiting for Google's page: check again shortly.
                _timer.Interval = SignInCheck;
                _timer.Start();
                return;
            }

            State = account.State;
            Account = account.Account;
            Changed?.Invoke();
            if (State == AgySignInState.SignedIn && !wasSignedIn)
            {
                SignedInChanged?.Invoke(true);
            }
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            _checking = false;
        }
    }

    /// <summary>Opens <c>agy login</c> in its own window and watches for the sign-in to finish.</summary>
    public bool StartSignIn()
    {
        if (!AgyCli.StartSignIn())
        {
            return false;
        }

        _signInStarted = DateTimeOffset.UtcNow;
        State = AgySignInState.SigningIn;
        Changed?.Invoke();
        _timer.Interval = SignInCheck;
        _timer.Start();
        return true;
    }

    public async Task SignOutAsync()
    {
        _timer.Stop();
        var done = await AgyCli.SignOutAsync(_shutdown.Token);
        if (_disposed)
        {
            return;
        }

        if (done)
        {
            SignedInChanged?.Invoke(false);
        }

        State = AgySignInState.Checking;
        await CheckAsync();
    }

    public void Dispose()
    {
        _disposed = true;
        _timer.Stop();
        _shutdown.Cancel();
        _shutdown.Dispose();
    }
}

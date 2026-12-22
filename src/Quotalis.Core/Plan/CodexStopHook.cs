namespace Quotalis.Core.Plan;

/// <summary>Recognize old registrations so upgrades can remove them and cached invocations exit quietly.</summary>
public static class CodexStopHook
{
    public const string Argument = "--quotalis-codex-stop-hook";
}

using System.Text.Json;
using System.Text.Json.Nodes;

namespace Quotalis.Core.Plan;

/// <summary>
/// <c>Quotalis.exe --quotalis-hooks connect|disconnect</c>, run by the installer and uninstaller.
/// Connect sets up the Claude status line. Both install paths retire Codex reporting hooks.
/// The passive Codex reader needs no hook.
/// Disconnect removes only the entries that run this executable, so a development
/// build's hooks survive uninstalling the installed copy. Other settings and hooks are never touched, and
/// each file is backed up before it is written (see <see cref="ClaudeStatusLineSetup"/>).
/// </summary>
public static class HookInstaller
{
    public const string Argument = "--quotalis-hooks";

    public static string CodexHooksPath(string? codexHome = null)
    {
        var dir = codexHome ?? Environment.GetEnvironmentVariable("CODEX_HOME");
        if (string.IsNullOrWhiteSpace(dir))
        {
            dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".codex");
        }

        return Path.Combine(dir, "hooks.json");
    }

    public static void Connect(string claudeSettings, string codexHooks, string executable)
    {
        if (Repoint(claudeSettings, executable) is not null)
        {
            LegacyClaudeStopHook.Remove(claudeSettings);
            ClaudeStatusLineSetup.Connect(claudeSettings, executable);
        }

        RemoveCodexReports(codexHooks);
    }

    public static void Repoint(string claudeSettings, string codexHooks, string executable)
    {
        Repoint(claudeSettings, executable);
        RemoveCodexReports(codexHooks);
    }

    private static void RemoveCodexReports(string path)
    {
        JsonObject? root;
        try
        {
            root = ClaudeStatusLineSetup.ReadSettings(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return;
        }

        if (root?["hooks"] is not JsonObject hooks || hooks["Stop"] is not JsonArray stop) return;
        var changed = false;
        foreach (var group in stop.OfType<JsonObject>().ToList())
        {
            if (group["hooks"] is not JsonArray commands) continue;
            var before = commands.Count;
            foreach (var item in commands.OfType<JsonObject>().Where(h => IsOurs(Command(h), CodexStopHook.Argument)).ToList())
                commands.Remove(item);
            if (before == commands.Count) continue;
            changed = true;
            if (commands.Count == 0) stop.Remove(group);
        }
        if (!changed) return;
        if (stop.Count == 0) hooks.Remove("Stop");
        ClaudeStatusLineSetup.Write(path, root);
    }

    public static void Disconnect(string claudeSettings, string codexHooks, string executable)
    {
        foreach (var path in new[] { claudeSettings, codexHooks })
        {
            JsonObject? root;
            try
            {
                root = ClaudeStatusLineSetup.ReadSettings(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                continue;
            }

            if (root is null)
            {
                continue;
            }

            var changed = false;
            if (Command(root["statusLine"]) is { } line && Runs(line, executable) && ClaudeStatusLineSetup.IsOurs(line))
            {
                root.Remove("statusLine");
                changed = true;
            }

            if (root["hooks"]?["Stop"] is JsonArray stop)
            {
                foreach (var group in stop.OfType<JsonObject>().ToList())
                {
                    if (group["hooks"] is not JsonArray inner)
                    {
                        continue;
                    }

                    foreach (var hook in inner.OfType<JsonObject>().Where(h => Command(h) is { } c && Runs(c, executable) && IsQuotalis(c)).ToList())
                    {
                        inner.Remove(hook);
                        changed = true;
                    }

                    if (inner.Count == 0)
                    {
                        stop.Remove(group);
                    }
                }

                if (stop.Count == 0)
                {
                    ((JsonObject)root["hooks"]!).Remove("Stop");
                }
            }

            if (changed)
            {
                ClaudeStatusLineSetup.Write(path, root);
            }
        }
    }

    /// <summary>Rewrites every Quotalis command in the file to run <paramref name="executable"/>; null when unreadable.</summary>
    private static JsonObject? Repoint(string path, string executable)
    {
        JsonObject root;
        try
        {
            root = ClaudeStatusLineSetup.ReadSettings(path) ?? new JsonObject();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }

        var changed = false;
        if (root["statusLine"] is JsonObject statusLine && Command(statusLine) is { } line && ClaudeStatusLineSetup.IsOurs(line))
        {
            changed |= Set(statusLine, ClaudeStatusLineSetup.CommandFor(executable));
        }

        if (changed)
        {
            ClaudeStatusLineSetup.Write(path, root);
        }

        return root;
    }

    private static bool Set(JsonObject hook, string command)
    {
        if (Command(hook) == command)
        {
            return false;
        }

        hook["command"] = command;
        return true;
    }

    private static bool IsOurs(string? command, string argument) =>
        command is not null && LegacyNames.HasArgument(command.Split(' ', StringSplitOptions.RemoveEmptyEntries), argument);

    private static bool IsQuotalis(string command) =>
        IsOurs(command, LegacyClaudeStopHook.Argument) || IsOurs(command, CodexStopHook.Argument);

    private static bool Runs(string command, string executable) => command.Contains(executable, StringComparison.OrdinalIgnoreCase);

    private static string? Command(JsonNode? hook) =>
        hook?["command"] is JsonValue value && value.GetValueKind() == JsonValueKind.String ? value.GetValue<string>() : null;
}

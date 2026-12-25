using System.Text.Json;
using Quotalis.Core.Diagnostics;

namespace Quotalis.Core.Providers.Claude;

/// <summary>
/// Finds the project folder of the session open in the Claude desktop app. The app's window title is the session's name
/// ("My session — Claude"); its session files (<c>claude-code-sessions/…/local_*.json</c>) hold each name with its folder.
/// Only the name, the folder and the time it was last opened are read; reading a file stops as soon as it has them.
/// </summary>
public sealed class ClaudeDesktopSessions
{
    private const string SessionsFolder = "claude-code-sessions";
    private const int FirstRead = 16 * 1024;

    private readonly Func<IEnumerable<string>> _folders;
    private readonly object _gate = new();
    private readonly Dictionary<string, (DateTime Written, Entry? Entry)> _files = new(StringComparer.OrdinalIgnoreCase);

    /// <param name="folders">The <c>claude-code-sessions</c> folders to look in (default: where the app keeps them).</param>
    public ClaudeDesktopSessions(Func<IEnumerable<string>>? folders = null) => _folders = folders ?? DefaultFolders;

    /// <summary>"My session — Claude" gives "My session"; null for a window that shows no session.</summary>
    public static string? SessionName(string? windowTitle)
    {
        const string suffix = " — Claude";
        return windowTitle is not null && windowTitle.EndsWith(suffix, StringComparison.Ordinal) && windowTitle.Length > suffix.Length
            ? windowTitle[..^suffix.Length].Trim()
            : null;
    }

    /// <summary>The folder of the session with this name; with several, the one opened last. Reads files: not for the UI thread.</summary>
    public string? FindFolder(string sessionName)
    {
        lock (_gate)
        {
            Refresh();
            return _files.Values
                .Where(f => f.Entry is { } e && string.Equals(e.Name, sessionName, StringComparison.Ordinal))
                .OrderByDescending(f => f.Entry!.OpenedAt)
                .FirstOrDefault().Entry?.Folder;
        }
    }

    private void Refresh()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (var folder in _folders().Where(Directory.Exists))
            {
                foreach (var file in new DirectoryInfo(folder).EnumerateFiles("local_*.json", SearchOption.AllDirectories))
                {
                    seen.Add(file.FullName);
                    var written = file.LastWriteTimeUtc;
                    if (_files.TryGetValue(file.FullName, out var known) && known.Written == written)
                    {
                        continue;
                    }

                    // Caught in the middle of a write: keep what was known, and read it again next time.
                    _files[file.FullName] = TryRead(file.FullName, out var entry) ? (written, entry) : (DateTime.MinValue, known.Entry);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Debug("provider", "Claude's session list is unavailable", new { error = ex.GetType().Name });
            return;
        }

        foreach (var gone in _files.Keys.Where(k => !seen.Contains(k)).ToList())
        {
            _files.Remove(gone);
        }
    }

    private static bool TryRead(string path, out Entry? entry)
    {
        entry = null;
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            var buffer = new byte[(int)Math.Min(FirstRead, Math.Max(1, stream.Length))];
            var length = 0;
            while (true)
            {
                length += stream.ReadAtLeast(buffer.AsSpan(length), buffer.Length - length, throwOnEndOfStream: false);
                var atEnd = length < buffer.Length || stream.Position >= stream.Length;
                if (Parse(buffer.AsSpan(0, length), atEnd, out entry))
                {
                    return true;
                }

                if (atEnd)
                {
                    return false;
                }

                Array.Resize(ref buffer, buffer.Length * 4);
            }
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Reads the three top-level fields; false when the data ends before they are all found.</summary>
    private static bool Parse(ReadOnlySpan<byte> json, bool isWhole, out Entry? entry)
    {
        entry = null;
        string? name = null, folder = null;
        long? opened = null;
        var reader = new Utf8JsonReader(json, isWhole, default);
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject && reader.CurrentDepth == 0)
            {
                entry = name is not null && folder is not null ? new Entry(name, folder, opened ?? 0) : null;
                return true;
            }

            if (reader.TokenType != JsonTokenType.PropertyName || reader.CurrentDepth != 1)
            {
                continue;
            }

            var field = reader.ValueTextEquals("title"u8) ? 1 : reader.ValueTextEquals("cwd"u8) ? 2 : reader.ValueTextEquals("lastFocusedAt"u8) ? 3 : 0;
            if (field == 0)
            {
                continue;
            }

            if (!reader.Read())
            {
                return false;
            }

            switch (field)
            {
                case 1 when reader.TokenType == JsonTokenType.String: name = reader.GetString(); break;
                case 2 when reader.TokenType == JsonTokenType.String: folder = reader.GetString(); break;
                case 3 when reader.TokenType == JsonTokenType.Number && reader.TryGetInt64(out var ms): opened = ms; break;
            }

            if (name is not null && folder is not null && opened is not null)
            {
                entry = new Entry(name, folder, opened.Value);
                return true;
            }
        }

        return false;
    }

    /// <summary><c>%LOCALAPPDATA%\Claude-Data\claude_*</c>, and <c>%APPDATA%\Claude</c> of installs that keep it there.</summary>
    private static IEnumerable<string> DefaultFolders()
    {
        var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Claude-Data");
        if (Directory.Exists(data))
        {
            foreach (var profile in Directory.EnumerateDirectories(data, "claude*"))
            {
                yield return Path.Combine(profile, SessionsFolder);
            }
        }

        yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Claude", SessionsFolder);
    }

    private sealed record Entry(string Name, string Folder, long OpenedAt);
}

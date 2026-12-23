using System.Text;
using System.Text.RegularExpressions;

namespace Quotalis.Core.Git;

/// <summary>
/// Sorts a repository's uncommitted files into real changes and routine ones: changes a tool makes again and
/// again, which the Git panel folds away instead of counting. Works in every repository with no setup. A change
/// is routine when any of these holds:
/// <list type="number">
/// <item>the repository marks the file generated (<c>linguist-generated</c> in .gitattributes, as GitHub does);</item>
/// <item>only spacing or line endings changed;</item>
/// <item>in a document or image-like file (.md, .svg, .html, .txt, .csv, .xml), only numbers, dates or colours
/// changed: regenerated stats, cache stamps. Never in code or config, where a changed number is the change;</item>
/// <item>the file's last three commits all carry the same subject (a scheduled tool's "chore: sync …").</item>
/// </list>
/// Untracked files and conflicts are always real, except when marked generated.
/// </summary>
public static partial class GitRoutineChanges
{
    /// <summary>Commits read for rule 4.</summary>
    public const int HistoryDepth = 300;

    /// <summary>Commits in a row with one subject before a file counts as a scheduled tool's.</summary>
    public const int RepeatRun = 3;

    /// <summary>Files whose diff rule 3 reads at most, so a huge change can't stall a refresh.</summary>
    public const int MaxDiffFiles = 200;

    public const string GeneratedReason = "marked generated";
    public const string SpacingReason = "spacing or line endings only";
    public const string NumbersReason = "numbers, dates or colours only";

    private static readonly HashSet<string> NumbersOnlyExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".md", ".markdown", ".svg", ".html", ".htm", ".txt", ".csv", ".tsv", ".xml",
    };

    /// <summary>Tracked files with unstaged or staged content edits (M), the only ones rules 2 to 4 judge.</summary>
    public static bool IsTrackedEdit(GitChangedFile f) => f.Code == "M";

    /// <summary>Rule 3 candidates: tracked edits to document or image-like files.</summary>
    public static bool IsNumbersCandidate(GitChangedFile f) =>
        IsTrackedEdit(f) && NumbersOnlyExtensions.Contains(Path.GetExtension(f.Path));

    /// <summary>Applies the reasons to a status: <see cref="GitRepoStatus.Files"/> keeps the real changes, the rest
    /// move to <see cref="GitRepoStatus.RoutineFiles"/>, and every count is taken again from the real ones.</summary>
    public static GitRepoStatus Apply(GitRepoStatus status, IReadOnlyDictionary<string, string> reasons)
    {
        if (reasons.Count == 0)
        {
            return status;
        }

        var real = new List<GitChangedFile>();
        var routine = new List<GitChangedFile>();
        foreach (var f in status.Files)
        {
            if (reasons.TryGetValue(f.Path, out var why)) routine.Add(f with { RoutineReason = why });
            else real.Add(f);
        }

        if (routine.Count == 0)
        {
            return status;
        }

        return status with
        {
            Files = real,
            RoutineFiles = routine,
            Staged = real.Count(f => f.IsStaged),
            Modified = real.Count(f => f.IsUnstaged && f.Code is not ("?" or "U")),
            Overlap = real.Count(f => f.IsStaged && f.IsUnstaged),
            Untracked = real.Count(f => f.Code == "?"),
            Conflicts = real.Count(f => f.Code == "U"),
        };
    }

    /// <summary>Combines the four rules. Each input may be null when its git command didn't run or failed.</summary>
    /// <param name="generated">Paths git check-attr reports as linguist-generated.</param>
    /// <param name="contentChanged">Paths in <c>git diff HEAD -w --ignore-cr-at-eol --numstat</c>; a tracked edit
    /// missing from it changed only spacing.</param>
    /// <param name="numbersOnly">Paths whose diff changed only numbers, dates or colours.</param>
    /// <param name="history">Each path's newest commit subjects, from <see cref="ParseHistory"/>.</param>
    public static Dictionary<string, string> Classify(IReadOnlyList<GitChangedFile> files, ISet<string>? generated,
        ISet<string>? contentChanged, ISet<string>? numbersOnly, IReadOnlyDictionary<string, List<string>>? history)
    {
        var reasons = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var f in files)
        {
            if (generated?.Contains(f.Path) == true)
            {
                reasons[f.Path] = GeneratedReason;
            }
            else if (!IsTrackedEdit(f))
            {
                continue;
            }
            else if (contentChanged is not null && !contentChanged.Contains(f.Path))
            {
                reasons[f.Path] = SpacingReason;
            }
            else if (numbersOnly?.Contains(f.Path) == true)
            {
                reasons[f.Path] = NumbersReason;
            }
            else if (history is not null && history.TryGetValue(f.Path, out var subjects) && subjects.Count >= RepeatRun
                     && subjects.Take(RepeatRun).Distinct(StringComparer.Ordinal).Count() == 1 && !IsHandWrittenDefault(subjects[0]))
            {
                reasons[f.Path] = $"only committed as \u201C{subjects[0]}\u201D";
            }
        }

        return reasons;
    }

    /// <summary>GitHub's web editor names every commit "Update README.md": a person's edits, not a tool's.</summary>
    private static bool IsHandWrittenDefault(string subject) =>
        subject.StartsWith("Update ", StringComparison.Ordinal) || subject.StartsWith("Create ", StringComparison.Ordinal)
        || subject.StartsWith("Merge ", StringComparison.Ordinal);

    /// <summary>Parses <c>git check-attr -z linguist-generated -- paths</c>: "path\0attr\0value\0" triples.</summary>
    public static HashSet<string> ParseGenerated(string output)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        var parts = output.Split('\0');
        for (var i = 0; i + 2 < parts.Length; i += 3)
        {
            var value = parts[i + 2];
            if (value is "set" or "true") set.Add(parts[i]);
        }

        return set;
    }

    /// <summary>Parses <c>git diff --numstat -z</c> (with --no-renames): "added\tdeleted\tpath\0" records.</summary>
    public static HashSet<string> ParseNumstat(string output)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        foreach (var record in output.Split('\0'))
        {
            var fields = record.TrimStart('\n', '\r').Split('\t', 3);
            if (fields.Length == 3 && fields[2].Length > 0) set.Add(fields[2]);
        }

        return set;
    }

    /// <summary>
    /// Parses <c>git -c core.quotePath=false log --no-renames --format=%x1e%s --name-only</c>: each path's commit
    /// subjects, newest first, the first <see cref="RepeatRun"/> only.
    /// </summary>
    public static Dictionary<string, List<string>> ParseHistory(string output)
    {
        var map = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        string? subject = null;
        foreach (var raw in output.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            if (line.StartsWith('\u001e'))
            {
                subject = line[1..];
                continue;
            }

            if (subject is null || line.Length == 0) continue;
            if (!map.TryGetValue(line, out var list)) map[line] = list = new List<string>(RepeatRun);
            if (list.Count < RepeatRun) list.Add(subject);
        }

        return map;
    }

    /// <summary>
    /// Parses <c>git diff HEAD --no-renames --no-color -U0 -- paths</c> and returns the files where every removed
    /// line matches its added line once digits and #colours are masked and spacing is ignored.
    /// </summary>
    public static HashSet<string> ParseNumbersOnly(string output)
    {
        var result = new HashSet<string>(StringComparer.Ordinal);
        string? path = null;
        var removed = new List<string>();
        var added = new List<string>();
        var ok = true;

        void Finish()
        {
            if (path is not null && ok && (removed.Count > 0 || added.Count > 0) && removed.Count == added.Count
                && removed.SequenceEqual(added, StringComparer.Ordinal))
            {
                result.Add(path);
            }

            path = null;
            removed.Clear();
            added.Clear();
            ok = true;
        }

        var inHeader = false;
        foreach (var raw in output.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            if (line.StartsWith("diff --git ", StringComparison.Ordinal))
            {
                Finish();
                inHeader = true;
                continue;
            }

            if (line.StartsWith("@@", StringComparison.Ordinal))
            {
                inHeader = false;
                continue;
            }

            if (inHeader)
            {
                // "--- a/x", "+++ b/x", "index …", and the lines that make a file not a plain text edit.
                if (line.StartsWith("+++ ", StringComparison.Ordinal))
                {
                    path = line[4..].StartsWith("b/", StringComparison.Ordinal) ? line[6..] : null;
                    if (path is { Length: > 1 } && path[0] == '"' && path[^1] == '"') path = path[1..^1];
                }
                else if (line.StartsWith("Binary files ", StringComparison.Ordinal) || line.StartsWith("old mode", StringComparison.Ordinal)
                         || line.StartsWith("deleted file", StringComparison.Ordinal) || line.StartsWith("new file", StringComparison.Ordinal))
                {
                    ok = false;
                }

                continue;
            }

            if (line.StartsWith('-')) removed.Add(Mask(line[1..]));
            else if (line.StartsWith('+')) added.Add(Mask(line[1..]));
        }

        Finish();
        return result;
    }

    /// <summary>Masks #colours, month names and every run of digits (with , . : - / separators inside), and drops
    /// spacing.</summary>
    internal static string Mask(string line)
    {
        var masked = Colour().Replace(line, "#C");
        masked = Month().Replace(masked, "Mon");
        masked = Number().Replace(masked, "0");
        var sb = new StringBuilder(masked.Length);
        foreach (var c in masked)
        {
            if (!char.IsWhiteSpace(c)) sb.Append(c);
        }

        return sb.ToString();
    }

    [GeneratedRegex(@"#[0-9A-Fa-f]{3,8}\b")]
    private static partial Regex Colour();

    [GeneratedRegex(@"\b(?:jan(?:uary)?|feb(?:ruary)?|mar(?:ch)?|apr(?:il)?|may|june?|july?|aug(?:ust)?|sep(?:t|tember)?|oct(?:ober)?|nov(?:ember)?|dec(?:ember)?)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Month();

    [GeneratedRegex(@"\d+(?:[.,:/\-]\d+)*")]
    private static partial Regex Number();
}

using Quotalis.Core.Git;

namespace Quotalis.Tests;

public class GitRoutineChangesTests
{
    private static GitChangedFile M(string path) => new("M", path) { IsStaged = false, IsUnstaged = true };

    [Fact]
    public void Numbers_dates_and_colours_only_count_as_routine()
    {
        const string diff = """
            diff --git a/assets/card.svg b/assets/card.svg
            index 1111111..2222222 100644
            --- a/assets/card.svg
            +++ b/assets/card.svg
            @@ -4 +4 @@
            -<text>49,414,156 tokens</text>
            +<text>75,220,097 tokens</text>
            @@ -9 +9 @@
            -<rect fill="#0e4429" /><a href="x.svg?v=1795505735">
            +<rect fill="#39d353" /><a href="x.svg?v=1797937206">
            @@ -12 +12 @@
            -<text>used through Nov 21, 2026</text>
            +<text>used through Dec 22, 2026</text>
            diff --git a/README.md b/README.md
            index 1111111..2222222 100644
            --- a/README.md
            +++ b/README.md
            @@ -1 +1 @@
            -Updated 12/21/2026
            +Updated 12/22/2026 by hand
            """;

        var result = GitRoutineChanges.ParseNumbersOnly(diff);

        Assert.Contains("assets/card.svg", result);
        Assert.DoesNotContain("README.md", result);
    }

    [Fact]
    public void A_removed_line_starting_with_dashes_is_content_not_a_header()
    {
        const string diff = """
            diff --git a/notes.md b/notes.md
            --- a/notes.md
            +++ b/notes.md
            @@ -1,2 +1,2 @@
            --- rule 3
            +-- rule 4
            """;

        Assert.Contains("notes.md", GitRoutineChanges.ParseNumbersOnly(diff));
    }

    [Fact]
    public void A_changed_label_is_real_even_beside_new_numbers()
    {
        const string diff = """
            diff --git a/card.svg b/card.svg
            --- a/card.svg
            +++ b/card.svg
            @@ -1 +1 @@
            -<text>TOKENS USED</text><text>49,414,156</text>
            +<text>OUTPUT TOKENS USED</text><text>75,220,097</text>
            """;

        Assert.Empty(GitRoutineChanges.ParseNumbersOnly(diff));
    }

    [Fact]
    public void A_line_added_or_removed_is_never_numbers_only()
    {
        const string diff = """
            diff --git a/a.md b/a.md
            --- a/a.md
            +++ b/a.md
            @@ -1 +1,2 @@
            -count 1
            +count 2
            +count 3
            """;

        Assert.Empty(GitRoutineChanges.ParseNumbersOnly(diff));
    }

    [Fact]
    public void Parses_check_attr_numstat_and_history()
    {
        Assert.Equal(["gen.txt"], GitRoutineChanges.ParseGenerated("gen.txt\0linguist-generated\0set\0ws.txt\0linguist-generated\0unspecified\0"));
        Assert.Equal(["src/a b.cs", "x.md"], GitRoutineChanges.ParseNumstat("1\t1\tsrc/a b.cs\0-\t-\tx.md\0").Order());

        var history = GitRoutineChanges.ParseHistory("\u001echore: sync\n\ndata/t.json\n\n\u001echore: sync\n\ndata/t.json\nREADME.md\n");
        Assert.Equal(["chore: sync", "chore: sync"], history["data/t.json"]);
        Assert.Equal(["chore: sync"], history["README.md"]);
    }

    [Fact]
    public void Classify_applies_each_rule_and_keeps_code_real()
    {
        var files = new List<GitChangedFile>
        {
            M("gen/api.g.cs"), M("crlf.txt"), M("card.svg"), M("data/t.json"), M("README.md"), M("src/Limits.cs"),
            new("?", "new.txt"), new("U", "clash.cs"),
        };
        var generated = new HashSet<string> { "gen/api.g.cs" };
        var content = new HashSet<string> { "gen/api.g.cs", "card.svg", "data/t.json", "README.md", "src/Limits.cs" };
        var numbers = new HashSet<string> { "card.svg" };
        var history = new Dictionary<string, List<string>>
        {
            ["data/t.json"] = ["chore: sync token counts", "chore: sync token counts", "chore: sync token counts"],
            ["README.md"] = ["Update README.md", "Update README.md", "Update README.md"],
            ["src/Limits.cs"] = ["Fix", "Tidy", "Fix"],
        };

        var reasons = GitRoutineChanges.Classify(files, generated, content, numbers, history);

        Assert.Equal(GitRoutineChanges.GeneratedReason, reasons["gen/api.g.cs"]);
        Assert.Equal(GitRoutineChanges.SpacingReason, reasons["crlf.txt"]);
        Assert.Equal(GitRoutineChanges.NumbersReason, reasons["card.svg"]);
        Assert.StartsWith("only committed as", reasons["data/t.json"]);
        Assert.False(reasons.ContainsKey("README.md"));   // GitHub's web editor default: a person's edits.
        Assert.False(reasons.ContainsKey("src/Limits.cs"));
        Assert.False(reasons.ContainsKey("new.txt"));
        Assert.False(reasons.ContainsKey("clash.cs"));
    }

    [Fact]
    public void A_failed_git_call_hides_nothing()
    {
        var reasons = GitRoutineChanges.Classify([M("a.md")], null, null, null, null);
        Assert.Empty(reasons);
    }

    [Fact]
    public void Apply_moves_routine_files_out_of_every_count()
    {
        var status = GitStatusParser.ParseStatus("r", """
            # branch.head main
            1 .M N... 100644 100644 100644 abc abc assets/card.svg
            1 M. N... 100644 100644 100644 abc abc src/a.cs
            1 MM N... 100644 100644 100644 abc abc src/b.cs
            ? new.txt
            """);
        Assert.Equal(4, status.Changed);

        var applied = GitRoutineChanges.Apply(status, new Dictionary<string, string> { ["assets/card.svg"] = GitRoutineChanges.NumbersReason });

        Assert.Equal(3, applied.Changed);
        Assert.Equal(["src/a.cs", "src/b.cs", "new.txt"], applied.Files.Select(f => f.Path));
        var routine = Assert.Single(applied.RoutineFiles);
        Assert.Equal(GitRoutineChanges.NumbersReason, routine.RoutineReason);
        Assert.Equal((2, 1, 1, 1), (applied.Staged, applied.Modified, applied.Overlap, applied.Untracked));

        var all = GitRoutineChanges.Apply(status, status.Files.ToDictionary(f => f.Path, _ => "x"));
        Assert.True(all.IsClean);
        Assert.Equal(4, all.RoutineFiles.Count);
    }
}

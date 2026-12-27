using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ExerciseApp.Core.Models;

namespace ExerciseApp.Core.Services;

public enum ExportFormat { Text, Markdown, Html, Json }

/// <summary>Turns routines and plans into shareable file contents.</summary>
public static class RoutineExporter
{
    public static string Extension(ExportFormat f) => f switch
    {
        ExportFormat.Text => ".txt",
        ExportFormat.Markdown => ".md",
        ExportFormat.Html => ".html",
        _ => ".json",
    };

    public static string Export(Routine r, ExportFormat format) => format switch
    {
        ExportFormat.Text => ToText(r),
        ExportFormat.Markdown => ToMarkdown(r),
        ExportFormat.Html => ToHtml(r),
        ExportFormat.Json => ToJson(r),
        _ => throw new ArgumentOutOfRangeException(nameof(format)),
    };

    /// <summary>A single-day plan exports exactly like a routine; a week exports every day in order.</summary>
    public static string Export(WorkoutPlan p, ExportFormat format)
    {
        if (p.Days.Count == 1) return Export(p.Days[0], format);
        return format switch
        {
            ExportFormat.Text => PlanText(p),
            ExportFormat.Markdown => PlanMarkdown(p),
            ExportFormat.Html => PlanHtml(p),
            ExportFormat.Json => PlanJson(p),
            _ => throw new ArgumentOutOfRangeException(nameof(format)),
        };
    }

    /// <summary>A safe file name (no extension).</summary>
    public static string SuggestedFileName(string title)
    {
        var sb = new StringBuilder();
        foreach (var ch in title)
            sb.Append(char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : '-');
        var name = string.Join('-', sb.ToString().Split('-', StringSplitOptions.RemoveEmptyEntries));
        return name.Length == 0 ? "workout" : name;
    }

    public static string SuggestedFileName(Routine r) => SuggestedFileName(r.FullTitle);
    public static string SuggestedFileName(WorkoutPlan p) => SuggestedFileName(p.Title);

    // ---------------------------------------------------------------- text

    public static string ToText(Routine r)
    {
        var sb = new StringBuilder();
        sb.AppendLine(r.FullTitle).AppendLine($"Estimated time: about {r.EstimatedMinutes} min").AppendLine();
        sb.AppendLine("WARM-UP");
        foreach (var w in r.WarmUp) sb.AppendLine($"  - {w}");
        sb.AppendLine().AppendLine("WORKOUT");
        var i = 1;
        foreach (var e in r.Exercises)
        {
            sb.AppendLine($"  {i++}. {e.Exercise.Name} — {e.Prescription}, {e.RestText.ToLowerInvariant()}");
            sb.AppendLine($"     {e.Exercise.PrimaryText} ({e.Exercise.EquipmentText})");
            sb.AppendLine($"     {e.Exercise.Instructions}");
        }
        sb.AppendLine().AppendLine("COOL-DOWN");
        foreach (var c in r.CoolDown) sb.AppendLine($"  - {c}");
        if (r.Notes.Count > 0)
        {
            sb.AppendLine().AppendLine("NOTES");
            foreach (var n in r.Notes) sb.AppendLine($"  - {n}");
        }
        return sb.ToString();
    }

    private static string PlanText(WorkoutPlan p)
    {
        var sb = new StringBuilder();
        sb.AppendLine(p.Title.ToUpperInvariant()).AppendLine();
        foreach (var n in p.Notes) sb.AppendLine($"  - {n}");
        foreach (var d in p.Days)
            sb.AppendLine().AppendLine(new string('=', 60)).AppendLine().Append(ToText(d));
        return sb.ToString();
    }

    // ------------------------------------------------------------ markdown

    public static string ToMarkdown(Routine r, int level = 1)
    {
        string H(int n) => new string('#', level + n);
        var sb = new StringBuilder();
        sb.AppendLine($"{H(0)} {r.FullTitle}").AppendLine();
        sb.AppendLine($"*{r.Exercises.Count} exercises · about {r.EstimatedMinutes} min*").AppendLine();
        sb.AppendLine($"{H(1)} Warm-up");
        foreach (var w in r.WarmUp) sb.AppendLine($"- {w}");
        sb.AppendLine().AppendLine($"{H(1)} Workout").AppendLine();
        sb.AppendLine("| # | Exercise | Sets × reps | Rest | Targets | Equipment |");
        sb.AppendLine("|---|----------|-------------|------|---------|-----------|");
        var i = 1;
        foreach (var e in r.Exercises)
            sb.AppendLine($"| {i++} | {e.Exercise.Name} | {e.Prescription} | {e.RestSeconds} s | {e.Exercise.PrimaryText} | {e.Exercise.EquipmentText} |");
        sb.AppendLine().AppendLine($"{H(2)} Form cues");
        foreach (var e in r.Exercises) sb.AppendLine($"- **{e.Exercise.Name}** — {e.Exercise.Instructions}");
        sb.AppendLine().AppendLine($"{H(1)} Cool-down");
        foreach (var c in r.CoolDown) sb.AppendLine($"- {c}");
        if (r.Notes.Count > 0)
        {
            sb.AppendLine().AppendLine($"{H(1)} Notes");
            foreach (var n in r.Notes) sb.AppendLine($"- {n}");
        }
        return sb.ToString();
    }

    private static string PlanMarkdown(WorkoutPlan p)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# {p.Title}").AppendLine();
        foreach (var n in p.Notes) sb.AppendLine($"- {n}");
        foreach (var d in p.Days) sb.AppendLine().Append(ToMarkdown(d, level: 1 + 1));
        return sb.ToString();
    }

    // ---------------------------------------------------------------- html

    private const string HtmlHead = """
        <style>
        :root { color-scheme: light dark; }
        body { font: 1.125rem/1.55 system-ui, sans-serif; max-width: 52rem; margin: 2rem auto; padding: 0 1rem; }
        h1 { margin-bottom: .2rem; } .meta { opacity: .75; margin-top: 0; }
        table { border-collapse: collapse; width: 100%; }
        th, td { border-bottom: 1px solid #8886; padding: .5rem .4rem; text-align: left; vertical-align: top; }
        .rx { white-space: nowrap; font-weight: 700; }
        .cue { margin: .15rem 0 0; opacity: .85; }
        section.day { margin-top: 2.5rem; }
        @media print { body { margin: 0; font-size: 11pt; } tr { break-inside: avoid; } section.day { break-before: page; } section.day:first-of-type { break-before: auto; } }
        </style>
        """;

    private static string H(string s) => WebUtility.HtmlEncode(s);

    private static void HtmlList(StringBuilder sb, IEnumerable<string> items)
    {
        sb.AppendLine("<ul>");
        foreach (var s in items) sb.AppendLine($"<li>{H(s)}</li>");
        sb.AppendLine("</ul>");
    }

    private static void HtmlPage(StringBuilder sb, string title, Action body)
    {
        sb.AppendLine("<!DOCTYPE html>").AppendLine("<html lang=\"en\">").AppendLine("<head>");
        sb.AppendLine("<meta charset=\"utf-8\">");
        sb.AppendLine("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">");
        sb.AppendLine($"<title>{H(title)}</title>").AppendLine(HtmlHead);
        sb.AppendLine("</head>").AppendLine("<body>").AppendLine("<main>");
        body();
        sb.AppendLine("</main>").AppendLine("</body>").AppendLine("</html>");
    }

    private static void HtmlDay(StringBuilder sb, Routine r, int level)
    {
        var h = $"h{level}";
        var h2 = $"h{level + 1}";
        sb.AppendLine($"<{h}>{H(r.FullTitle)}</{h}>");
        sb.AppendLine($"<p class=\"meta\">{r.Exercises.Count} exercises · about {r.EstimatedMinutes} min</p>");
        sb.AppendLine($"<{h2}>Warm-up</{h2}>"); HtmlList(sb, r.WarmUp);
        sb.AppendLine($"<{h2}>Workout</{h2}>");
        sb.AppendLine("<table>").AppendLine("<thead><tr><th scope=\"col\">#</th><th scope=\"col\">Exercise</th><th scope=\"col\">Sets × reps</th><th scope=\"col\">Rest</th></tr></thead>").AppendLine("<tbody>");
        var i = 1;
        foreach (var e in r.Exercises)
        {
            sb.AppendLine("<tr>");
            sb.AppendLine($"<td>{i++}</td>");
            sb.AppendLine($"<td><strong>{H(e.Exercise.Name)}</strong><br><small>{H(e.Exercise.PrimaryText)} · {H(e.Exercise.EquipmentText)}</small><p class=\"cue\">{H(e.Exercise.Instructions)}</p></td>");
            sb.AppendLine($"<td class=\"rx\">{H(e.Prescription)}</td><td>{e.RestSeconds} s</td>");
            sb.AppendLine("</tr>");
        }
        sb.AppendLine("</tbody>").AppendLine("</table>");
        sb.AppendLine($"<{h2}>Cool-down</{h2}>"); HtmlList(sb, r.CoolDown);
        if (r.Notes.Count > 0) { sb.AppendLine($"<{h2}>Notes</{h2}>"); HtmlList(sb, r.Notes); }
    }

    public static string ToHtml(Routine r)
    {
        var sb = new StringBuilder();
        HtmlPage(sb, r.FullTitle, () => HtmlDay(sb, r, 1));
        return sb.ToString();
    }

    private static string PlanHtml(WorkoutPlan p)
    {
        var sb = new StringBuilder();
        HtmlPage(sb, p.Title, () =>
        {
            sb.AppendLine($"<h1>{H(p.Title)}</h1>");
            HtmlList(sb, p.Notes);
            foreach (var d in p.Days)
            {
                sb.AppendLine("<section class=\"day\">");
                HtmlDay(sb, d, 2);
                sb.AppendLine("</section>");
            }
        });
        return sb.ToString();
    }

    // ---------------------------------------------------------------- json

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private static object DayObject(Routine r) => new
    {
        Title = r.FullTitle,
        r.EstimatedMinutes,
        r.WarmUp,
        Exercises = r.Exercises.Select(e => new
        {
            e.Exercise.Name,
            e.Exercise.Primary,
            e.Exercise.Secondary,
            Equipment = e.Exercise.EquipmentText,
            e.Sets,
            e.Reps,
            e.RestSeconds,
            e.Exercise.Instructions,
        }),
        r.CoolDown,
        r.Notes,
    };

    public static string ToJson(Routine r) => JsonSerializer.Serialize(DayObject(r), JsonOptions);

    private static string PlanJson(WorkoutPlan p) =>
        JsonSerializer.Serialize(new { p.Title, p.Notes, Days = p.Days.Select(DayObject) }, JsonOptions);
}

using System.Text.Json;
using ExerciseApp.Core.Models;
using ExerciseApp.Core.Services;

namespace ExerciseApp.Tests;

public class RoutineExporterTests
{
    private static Routine Sample(string title = "Chest — Strength Workout", string instructions = "Press <up> & lower.")
    {
        var ex = new Exercise("Push-Up", [MuscleGroup.Chest], [MuscleGroup.Triceps], Equipment.None, FitnessLevel.Beginner, true, instructions);
        return new Routine(title, [MuscleGroup.Chest], Goal.Strength, ["Warm up"], [new RoutineExercise(ex, 3, "8-12", 60)], ["Stretch"], 30, ["Be safe"]);
    }

    [Theory]
    [InlineData(ExportFormat.Text, ".txt")]
    [InlineData(ExportFormat.Markdown, ".md")]
    [InlineData(ExportFormat.Html, ".html")]
    [InlineData(ExportFormat.Json, ".json")]
    public void EveryFormat_ProducesContentAndExtension(ExportFormat f, string ext)
    {
        Assert.Contains("Push-Up", RoutineExporter.Export(Sample(), f));
        Assert.Equal(ext, RoutineExporter.Extension(f));
    }

    [Fact]
    public void Html_EscapesContent()
    {
        var html = RoutineExporter.ToHtml(Sample("<script>alert(1)</script>"));
        Assert.DoesNotContain("<script>", html);
        Assert.Contains("&lt;up&gt; &amp; lower", html);
        Assert.Contains("lang=\"en\"", html);
    }

    [Fact]
    public void Json_IsValidAndRoundTripsKeyFields()
    {
        using var doc = JsonDocument.Parse(RoutineExporter.ToJson(Sample()));
        var ex = doc.RootElement.GetProperty("Exercises")[0];
        Assert.Equal("Push-Up", ex.GetProperty("Name").GetString());
        Assert.Equal(3, ex.GetProperty("Sets").GetInt32());
        Assert.Equal("Chest", ex.GetProperty("Primary")[0].GetString());
    }

    [Fact]
    public void Markdown_HasTable() =>
        Assert.Contains("| 1 | Push-Up | 3 × 8-12 | 60 s |", RoutineExporter.ToMarkdown(Sample()));

    [Theory]
    [InlineData("Chest — Strength Workout", "chest-strength-workout")]
    [InlineData("???", "workout")]
    [InlineData("6-Muscle Focus / Test: A", "6-muscle-focus-test-a")]
    public void SuggestedFileName_IsSafe(string title, string expected) =>
        Assert.Equal(expected, RoutineExporter.SuggestedFileName(Sample(title)));
}

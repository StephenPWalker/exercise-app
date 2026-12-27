using ExerciseApp.Core.Models;

namespace ExerciseApp.Controls;

public enum BodySide { Front, Back }

public enum BodyMode { Train, Injury }

/// <summary>
/// Vector outlines for the body diagram. Everything is drawn in a 200 × 420 space and only
/// the left half (x ≤ 100) is described; the control mirrors each shape across x = 100.
/// </summary>
public static class BodyRegions
{
    public const double Width = 200;
    public const double Height = 420;

    /// <summary>Non-interactive silhouette parts (left half; mirrored).</summary>
    public static readonly string[] Silhouette =
    [
        // torso + hips
        "M 100,56 L 74,62 C 62,66 58,80 58,96 L 60,170 C 60,190 68,204 100,208 Z",
        // arm
        "M 62,68 C 46,66 36,78 34,96 L 28,140 L 20,190 C 20,196 24,200 30,200 L 40,198 C 46,196 48,190 50,184 L 58,130 L 64,92 Z",
        // leg
        "M 100,196 C 80,196 62,200 60,214 C 58,240 60,262 66,282 L 64,300 C 60,320 62,340 66,362 L 64,376 C 62,384 66,388 74,388 L 86,388 C 90,384 88,378 86,372 L 88,340 C 90,320 90,300 92,284 C 96,262 98,240 100,226 Z",
    ];

    public static readonly (MuscleGroup Muscle, string Path)[] Front =
    [
        (MuscleGroup.Shoulders, "M 70,66 C 58,64 46,70 42,86 L 44,102 C 54,98 62,94 68,88 Z"),
        (MuscleGroup.Chest, "M 98,76 L 98,112 C 86,118 72,116 64,106 C 62,96 66,88 72,80 C 82,76 90,74 98,76 Z"),
        (MuscleGroup.Biceps, "M 42,92 C 38,108 36,122 36,134 L 48,136 C 52,124 54,110 54,100 Z"),
        (MuscleGroup.Forearms, "M 34,140 C 30,158 26,174 24,188 L 34,190 C 40,176 46,160 50,142 Z"),
        (MuscleGroup.Abs, "M 98,120 L 98,180 L 82,180 C 80,164 80,144 80,124 C 88,124 94,122 98,120 Z"),
        (MuscleGroup.Obliques, "M 78,122 C 70,128 66,142 66,160 L 66,178 L 79,178 L 79,126 Z"),
        (MuscleGroup.Quads, "M 98,194 L 98,262 C 92,282 82,290 76,288 C 66,270 62,240 64,208 C 76,202 90,196 98,194 Z"),
        (MuscleGroup.Calves, "M 74,298 C 68,318 66,338 68,356 L 80,356 C 84,338 86,318 84,298 Z"),
    ];

    public static readonly (MuscleGroup Muscle, string Path)[] Back =
    [
        (MuscleGroup.Traps, "M 100,56 L 100,100 C 88,96 76,86 68,72 C 78,66 90,60 100,56 Z"),
        (MuscleGroup.Shoulders, "M 70,66 C 58,64 46,70 42,86 L 44,102 C 54,98 62,94 68,88 Z"),
        (MuscleGroup.Triceps, "M 42,92 C 38,108 36,122 36,134 L 48,136 C 52,124 54,110 54,100 Z"),
        (MuscleGroup.Forearms, "M 34,140 C 30,158 26,174 24,188 L 34,190 C 40,176 46,160 50,142 Z"),
        (MuscleGroup.Lats, "M 98,104 L 98,150 L 82,168 C 72,152 64,128 66,106 C 78,110 90,108 98,104 Z"),
        (MuscleGroup.LowerBack, "M 98,152 L 98,188 L 84,188 C 82,176 82,164 84,156 Z"),
        (MuscleGroup.Glutes, "M 98,190 L 98,224 C 86,232 70,230 64,216 C 64,200 76,192 98,190 Z"),
        (MuscleGroup.Hamstrings, "M 98,228 L 98,264 C 94,276 86,284 76,284 C 66,262 62,242 64,224 C 76,232 90,232 98,228 Z"),
        (MuscleGroup.Calves, "M 74,290 C 66,308 66,330 70,352 L 82,352 C 86,330 86,308 82,290 Z"),
    ];
}

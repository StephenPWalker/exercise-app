using ExerciseApp.Core.Models;
using static ExerciseApp.Core.Models.Equipment;
using static ExerciseApp.Core.Models.FitnessLevel;
using static ExerciseApp.Core.Models.MuscleGroup;

namespace ExerciseApp.Core.Data;

public static class ExerciseLibrary
{
    public static IReadOnlyList<Exercise> All { get; } = Build();

    private static readonly Dictionary<string, Exercise> ByNameIndex =
        All.ToDictionary(e => e.Name, StringComparer.OrdinalIgnoreCase);

    public static Exercise? Find(string name) => ByNameIndex.GetValueOrDefault(name);

    private static Exercise C(string name, MuscleGroup[] p, MuscleGroup[] s, Equipment eq, FitnessLevel lvl, string how) =>
        new(name, p, s, eq, lvl, Compound: true, how);

    private static Exercise I(string name, MuscleGroup[] p, MuscleGroup[] s, Equipment eq, FitnessLevel lvl, string how) =>
        new(name, p, s, eq, lvl, Compound: false, how);

    private static Exercise T(string name, MuscleGroup[] p, MuscleGroup[] s, Equipment eq, FitnessLevel lvl, bool compound, string how) =>
        new(name, p, s, eq, lvl, compound, how, Timed: true);

    private static List<Exercise> Build() =>
    [
        // ---------- Chest ----------
        C("Push-Up", [Chest], [Shoulders, Triceps, Abs], None, Beginner, "Hands slightly wider than shoulders, body in a straight line. Lower your chest to the floor, then press back up."),
        C("Incline Push-Up", [Chest], [Shoulders, Triceps], Bench, Beginner, "Hands on a bench or sturdy box, body straight. Lower your chest to the edge, then press away. An easier push-up."),
        C("Decline Push-Up", [Chest, Shoulders], [Triceps], Bench, Intermediate, "Feet on a bench, hands on the floor. Lower under control until your chest nearly touches the floor, then press up."),
        C("Archer Push-Up", [Chest], [Shoulders, Triceps, Obliques], None, Advanced, "Wide hand position. Shift your weight to one arm as you lower, keeping the other arm straight, then alternate sides."),
        C("Dumbbell Bench Press", [Chest], [Shoulders, Triceps], Dumbbells | Bench, Beginner, "Lie on the bench with dumbbells at chest level. Press up until your arms are straight, then lower slowly."),
        C("Incline Dumbbell Press", [Chest, Shoulders], [Triceps], Dumbbells | Bench, Intermediate, "Bench at 30–45°. Press the dumbbells up and slightly together, then lower to upper-chest level."),
        I("Dumbbell Fly", [Chest], [Shoulders], Dumbbells | Bench, Intermediate, "With soft elbows, open your arms wide in an arc until you feel a chest stretch, then squeeze back together."),
        C("Barbell Bench Press", [Chest], [Shoulders, Triceps], Barbell | Bench, Intermediate, "Shoulder blades pinched, feet planted. Lower the bar to mid-chest, then drive it up. Use a spotter or safety arms."),
        C("Machine Chest Press", [Chest], [Shoulders, Triceps], Machine, Beginner, "Set the seat so the handles are at mid-chest. Press forward until your arms are nearly straight, then return slowly."),
        I("Cable Crossover", [Chest], [Shoulders], Machine, Intermediate, "Cables set high. With a slight forward lean, sweep your hands down and together in front of your hips, squeezing the chest."),
        C("Band Chest Press", [Chest], [Shoulders, Triceps], Bands, Beginner, "Anchor the band behind you at chest height. Press both hands forward until your arms are straight, then return with control."),

        // ---------- Shoulders ----------
        C("Pike Push-Up", [Shoulders], [Triceps, Chest], None, Intermediate, "Hips high in an inverted V. Bend your elbows to lower your head toward the floor, then press back up."),
        C("Dumbbell Shoulder Press", [Shoulders], [Triceps, Traps], Dumbbells, Beginner, "Dumbbells at shoulder height. Press overhead until your arms are straight, then lower under control. Keep your ribs down."),
        C("Arnold Press", [Shoulders], [Triceps], Dumbbells, Intermediate, "Start with palms facing you. Rotate your palms outward as you press overhead, then reverse on the way down."),
        C("Barbell Overhead Press", [Shoulders], [Triceps, Traps, Abs], Barbell, Intermediate, "Bar at collarbone. Squeeze glutes and press the bar straight overhead, moving your head through at the top."),
        C("Machine Shoulder Press", [Shoulders], [Triceps], Machine, Beginner, "Adjust the seat so the handles start at shoulder height. Press up without shrugging, then lower slowly."),
        C("Wall Handstand Push-Up", [Shoulders], [Triceps, Traps], None, Advanced, "Kick up to a handstand facing the wall. Lower your head to the floor with control, then press back up."),
        C("Plank Shoulder Tap", [Shoulders], [Abs, Chest, Obliques], None, Beginner, "From a high plank with feet wide, tap one shoulder with the opposite hand while keeping your hips still. Alternate."),
        I("Dumbbell Lateral Raise", [Shoulders], [Traps], Dumbbells, Beginner, "Slight elbow bend. Raise the dumbbells out to the sides to shoulder height, then lower slowly. Don't swing."),
        I("Band Lateral Raise", [Shoulders], [], Bands, Beginner, "Stand on the band. Raise your arms out to the sides to shoulder height, pause, and lower slowly."),
        I("Dumbbell Front Raise", [Shoulders], [Chest], Dumbbells, Beginner, "Raise the dumbbells straight in front of you to shoulder height, then lower slowly. Keep your torso still."),
        I("Rear Delt Fly", [Shoulders], [Traps, Lats], Dumbbells, Intermediate, "Hinge forward with a flat back. Raise the dumbbells out to the sides, leading with your elbows, squeezing your shoulder blades."),
        I("Band Face Pull", [Shoulders, Traps], [Biceps], Bands, Beginner, "Anchor the band at face height. Pull toward your face, elbows high and wide, and squeeze the rear shoulders."),
        I("Cable Face Pull", [Shoulders, Traps], [Biceps], Machine, Beginner, "Rope at face height. Pull toward your face, splitting the ends apart, elbows high. Pause and return slowly."),

        // ---------- Biceps ----------
        I("Dumbbell Curl", [Biceps], [Forearms], Dumbbells, Beginner, "Elbows pinned to your sides. Curl the dumbbells up while turning your palms up, then lower slowly."),
        I("Hammer Curl", [Biceps, Forearms], [], Dumbbells, Beginner, "Palms facing each other. Curl the dumbbells up without swinging, then lower under control."),
        I("Incline Dumbbell Curl", [Biceps], [], Dumbbells | Bench, Intermediate, "Sit back on an incline bench with arms hanging. Curl up from a full stretch, then lower all the way."),
        I("Barbell Curl", [Biceps], [Forearms], Barbell, Intermediate, "Shoulder-width grip, elbows at your sides. Curl the bar to chest height and lower slowly."),
        I("Cable Curl", [Biceps], [Forearms], Machine, Beginner, "Low pulley with a straight or EZ bar. Curl up, squeezing at the top, then lower with control."),
        I("Band Curl", [Biceps], [Forearms], Bands, Beginner, "Stand on the band with palms forward. Curl to your shoulders, then lower slowly against the tension."),
        C("Chin-Up", [Biceps, Lats], [Forearms, Abs], PullUpBar, Intermediate, "Underhand, shoulder-width grip. Pull your chin over the bar, then lower fully under control."),
        T("Towel Isometric Curl", [Biceps], [Forearms], None, Beginner, false, "Stand on a towel and pull up on both ends as hard as you can without moving. Hold the tension."),

        // ---------- Triceps ----------
        C("Bench Dip", [Triceps], [Chest, Shoulders], Bench, Beginner, "Hands on a bench behind you, legs out front. Bend your elbows to about 90°, then press back up."),
        C("Kneeling Close-Grip Push-Up", [Triceps], [Chest, Shoulders], None, Beginner, "On your knees with hands under your shoulders and elbows brushing your ribs. Lower your chest, then press up."),
        C("Diamond Push-Up", [Triceps], [Chest, Shoulders], None, Intermediate, "Hands together under your chest, forming a diamond. Lower with elbows close to your ribs, then press up."),
        I("Overhead Dumbbell Extension", [Triceps], [], Dumbbells, Beginner, "Hold one dumbbell overhead with both hands. Bend your elbows to lower it behind your head, then extend."),
        I("Skull Crusher", [Triceps], [], Barbell | Bench, Intermediate, "Lying on a bench, bar over your chest. Bend only at the elbows to lower to your forehead, then extend."),
        I("Cable Pushdown", [Triceps], [], Machine, Beginner, "Elbows tucked at your sides. Push the bar or rope down until your arms are straight, then return slowly."),
        I("Band Pushdown", [Triceps], [], Bands, Beginner, "Anchor the band overhead. With elbows at your sides, push down until your arms are straight and return slowly."),
        C("Close-Grip Bench Press", [Triceps], [Chest, Shoulders], Barbell | Bench, Intermediate, "Hands shoulder-width apart. Lower the bar to your lower chest, elbows tucked, then press up."),
        I("Dumbbell Kickback", [Triceps], [], Dumbbells, Beginner, "Hinge forward with your elbow pinned high. Extend your arm straight back, squeeze, and return."),

        // ---------- Forearms ----------
        T("Towel Wring", [Forearms], [Biceps], None, Beginner, false, "Twist a rolled towel as if wringing out water, squeezing hard with both hands. Switch twist direction halfway."),
        I("Dumbbell Wrist Curl", [Forearms], [], Dumbbells, Beginner, "Forearms on your thighs, palms up. Curl the weight with your wrists only, then lower slowly."),
        I("Dumbbell Reverse Wrist Curl", [Forearms], [], Dumbbells, Beginner, "Forearms on your thighs, palms down. Lift the back of your hands toward the ceiling, then lower slowly."),
        I("Barbell Reverse Curl", [Forearms, Biceps], [], Barbell, Intermediate, "Overhand grip. Curl the bar up with your elbows pinned, then lower under control."),
        I("Band Wrist Extension", [Forearms], [], Bands, Beginner, "Hold the band under your foot, forearm supported, palm down. Extend your wrist against the band, then lower slowly."),
        C("Farmer's Carry", [Forearms, Traps], [Abs, Obliques], Dumbbells, Beginner, "Hold heavy dumbbells at your sides. Walk tall with short steps, shoulders back and grip tight."),
        T("Dead Hang", [Forearms], [Lats, Shoulders], PullUpBar, Beginner, false, "Hang from the bar with straight arms and a firm grip. Keep your shoulders active, not shrugged to your ears."),

        // ---------- Abs ----------
        T("Plank", [Abs], [Obliques, Shoulders, LowerBack], None, Beginner, true, "Forearms on the floor, body in a straight line. Brace your abs, squeeze your glutes, and breathe."),
        I("Crunch", [Abs], [], None, Beginner, "On your back with knees bent. Curl your shoulders off the floor, pause, and lower slowly. Don't pull on your neck."),
        I("Reverse Crunch", [Abs], [], None, Beginner, "Lie flat and bring your knees to your chest, lifting your hips slightly off the floor. Lower slowly."),
        I("Dead Bug", [Abs], [Obliques], None, Beginner, "On your back, arms up and knees at 90°. Lower the opposite arm and leg while keeping your lower back flat."),
        C("Mountain Climber", [Abs], [Shoulders, Quads], None, Beginner, "From a high plank, drive your knees toward your chest in alternation at a steady pace, hips low."),
        T("Hollow Hold", [Abs], [Quads], None, Intermediate, false, "On your back, lift your shoulders and legs off the floor with your lower back pressed down. Hold."),
        I("Hanging Knee Raise", [Abs], [Forearms, Obliques], PullUpBar, Intermediate, "Hang from the bar and raise your knees to your chest without swinging, then lower slowly."),
        I("Hanging Leg Raise", [Abs], [Forearms, Obliques], PullUpBar, Advanced, "Hang from the bar and raise straight legs to bar height with control, then lower slowly."),
        I("V-Up", [Abs], [Obliques], None, Advanced, "On your back, reach your hands toward your toes while lifting straight legs, meeting in a V. Lower with control."),
        I("Cable Crunch", [Abs], [Obliques], Machine, Intermediate, "Kneel under a high cable with a rope behind your head. Crunch down by flexing your spine, then return slowly."),

        // ---------- Obliques ----------
        T("Side Plank", [Obliques], [Abs, Shoulders, Glutes], None, Beginner, false, "On one forearm with feet stacked, lift your hips so your body is in a line. Hold, then switch sides."),
        I("Bicycle Crunch", [Abs, Obliques], [], None, Beginner, "Hands behind your head. Bring one elbow toward the opposite knee while extending the other leg, and alternate."),
        I("Russian Twist", [Obliques], [Abs], None, Beginner, "Sit leaning back with your feet lifted or down. Rotate your torso side to side, moving your ribs, not just your arms."),
        C("Suitcase Carry", [Obliques], [Forearms, Traps, Abs], Dumbbells, Beginner, "Carry one heavy dumbbell at your side and walk tall without leaning. Switch hands halfway."),
        I("Dumbbell Side Bend", [Obliques], [], Dumbbells, Beginner, "Hold a dumbbell in one hand. Bend sideways at the waist, then return upright using your obliques."),
        I("Cable Woodchop", [Obliques], [Abs, Shoulders], Machine, Intermediate, "Cable set high. Pull diagonally across your body to the opposite hip, rotating through your torso, then return."),
        I("Band Pallof Press", [Obliques], [Abs, Shoulders], Bands, Beginner, "Stand side-on to the anchored band, hands at your chest. Press straight out and resist the rotation, then return."),

        // ---------- Traps ----------
        I("Dumbbell Shrug", [Traps], [Forearms], Dumbbells, Beginner, "Hold dumbbells at your sides. Lift your shoulders straight up toward your ears, pause, and lower slowly."),
        I("Barbell Shrug", [Traps], [Forearms], Barbell, Intermediate, "Hold the bar at thigh level. Shrug your shoulders straight up without rolling them, then lower slowly."),
        C("Upright Row", [Traps, Shoulders], [Biceps], Barbell, Intermediate, "Narrow grip. Pull the bar up along your body to chest height, elbows leading, then lower with control."),
        I("Prone Y Raise", [Traps], [Shoulders], None, Beginner, "Lie face down with arms overhead in a Y. Lift your arms off the floor by squeezing your upper back, then lower."),
        I("Scapular Pull-Up", [Traps, Lats], [Forearms], PullUpBar, Beginner, "Hang from the bar with straight arms. Pull your shoulder blades down and together to lift slightly, then relax."),
        I("Band Pull-Apart", [Traps, Shoulders], [Lats], Bands, Beginner, "Hold the band at chest height with straight arms. Pull it apart by squeezing your shoulder blades, then return."),

        // ---------- Lats ----------
        C("Pull-Up", [Lats], [Biceps, Forearms, Traps], PullUpBar, Intermediate, "Overhand grip, slightly wider than shoulders. Pull your chest toward the bar, then lower fully under control."),
        C("Negative Pull-Up", [Lats], [Biceps, Forearms], PullUpBar, Beginner, "Jump or step to the top position, then lower yourself as slowly as you can (3–5 seconds)."),
        C("Lat Pulldown", [Lats], [Biceps, Traps], Machine, Beginner, "Grip wider than shoulders. Pull the bar to your upper chest, leading with your elbows, then return slowly."),
        C("Seated Cable Row", [Lats, Traps], [Biceps, LowerBack], Machine, Beginner, "Sit tall. Pull the handle to your belly, squeeze your shoulder blades together, and return slowly."),
        C("One-Arm Dumbbell Row", [Lats], [Biceps, Traps, Forearms], Dumbbells | Bench, Beginner, "One hand and knee on the bench, back flat. Row the dumbbell to your hip, then lower to a full stretch."),
        C("Barbell Bent-Over Row", [Lats, Traps], [Biceps, LowerBack, Forearms], Barbell, Intermediate, "Hinge to about 45° with a flat back. Row the bar to your lower ribs, then lower under control."),
        C("Band Row", [Lats, Traps], [Biceps], Bands, Beginner, "Anchor the band at chest height. Pull your elbows back, squeezing your shoulder blades, then return slowly."),
        C("Band Lat Pulldown", [Lats], [Biceps], Bands, Beginner, "Anchor the band overhead. Kneel and pull your hands down to your chest with elbows leading."),
        I("Straight-Arm Pulldown", [Lats], [Triceps], Machine, Intermediate, "Cable high, arms nearly straight. Sweep the bar down to your thighs using your lats, then return slowly."),
        C("Inverted Row", [Lats, Traps], [Biceps, Abs], None, Beginner, "Lie under a sturdy table or low bar and grip its edge. Keep your body straight and pull your chest up to it."),

        // ---------- Lower back ----------
        I("Superman", [LowerBack], [Glutes, Traps], None, Beginner, "Face down, arms extended. Lift your arms and legs off the floor together, hold a beat, then lower."),
        I("Bird Dog", [LowerBack], [Glutes, Abs], None, Beginner, "On hands and knees, extend the opposite arm and leg until level with your torso. Hold briefly, then switch."),
        I("Back Extension", [LowerBack], [Glutes, Hamstrings], Machine, Beginner, "On the hyperextension bench, hinge down with a flat back, then raise your torso until your body is in a line."),
        C("Good Morning", [LowerBack, Hamstrings], [Glutes], Barbell, Intermediate, "Bar on upper back. Push your hips back with a flat spine until your torso is near parallel, then stand."),
        C("Barbell Deadlift", [LowerBack, Glutes, Hamstrings], [Traps, Forearms, Quads], Barbell, Intermediate, "Bar over mid-foot, flat back. Push the floor away, standing tall with hips and knees locking together."),
        C("Dumbbell Deadlift", [LowerBack, Glutes, Hamstrings], [Traps, Forearms], Dumbbells, Beginner, "Dumbbells at your sides. Hinge at the hips with a flat back until they reach mid-shin, then stand up."),

        // ---------- Glutes ----------
        C("Glute Bridge", [Glutes], [Hamstrings, LowerBack], None, Beginner, "On your back with knees bent. Drive through your heels to lift your hips, squeeze at the top, and lower."),
        C("Single-Leg Glute Bridge", [Glutes], [Hamstrings, Abs], None, Intermediate, "One foot on the floor, the other leg extended. Drive up through the planted heel and keep your hips level."),
        C("Band Glute Bridge", [Glutes], [Hamstrings], Bands, Beginner, "Band above your knees. Lift your hips while pressing your knees out against the band, then lower."),
        C("Dumbbell Hip Thrust", [Glutes], [Hamstrings], Dumbbells | Bench, Beginner, "Upper back on the bench, dumbbell on your hips. Drive through your heels until your hips are fully extended."),
        C("Barbell Hip Thrust", [Glutes], [Hamstrings], Barbell | Bench, Intermediate, "Upper back on the bench, bar on your hips. Thrust up to full hip extension, chin tucked, then lower under control."),
        C("Bulgarian Split Squat", [Quads, Glutes], [Hamstrings, Abs], Dumbbells | Bench, Intermediate, "Rear foot on the bench, front foot forward. Lower until your back knee nearly touches the floor, then drive up."),
        I("Donkey Kick", [Glutes], [Hamstrings], None, Beginner, "On hands and knees, kick one heel up toward the ceiling with a bent knee, squeeze your glute, and lower."),
        I("Band Lateral Walk", [Glutes], [Quads], Bands, Beginner, "Band around your thighs, knees slightly bent. Step sideways with control, keeping tension throughout."),
        C("Step-Up", [Glutes, Quads], [Hamstrings, Calves], Bench, Beginner, "Place one foot on a box or bench. Drive through that heel to stand tall, then step down slowly."),
        C("Cable Pull-Through", [Glutes, Hamstrings], [LowerBack], Machine, Intermediate, "Facing away from a low cable, hinge at the hips and then thrust forward, squeezing your glutes at the top."),
        C("Sumo Squat", [Glutes, Quads], [Hamstrings, Calves], Dumbbells, Beginner, "Wide stance, toes out, one dumbbell held between your legs. Squat deep with an upright chest, then stand."),
        C("Reverse Lunge", [Glutes, Quads], [Hamstrings], None, Beginner, "Step back and lower until both knees are about 90°, then push through your front heel to return."),

        // ---------- Quads ----------
        C("Bodyweight Squat", [Quads, Glutes], [Hamstrings, Calves], None, Beginner, "Feet shoulder-width apart. Sit your hips back and down, keeping your chest tall, then stand."),
        C("Goblet Squat", [Quads, Glutes], [Abs, Hamstrings], Dumbbells, Beginner, "Hold a dumbbell at your chest. Squat as deep as you can with an upright torso, then stand."),
        C("Barbell Back Squat", [Quads, Glutes], [Hamstrings, LowerBack, Abs], Barbell, Intermediate, "Bar on your upper back. Brace, sit down between your hips to at least parallel, then drive up."),
        C("Barbell Front Squat", [Quads], [Glutes, Abs, LowerBack], Barbell, Advanced, "Bar racked on your front shoulders, elbows high. Squat with a vertical torso, then stand."),
        C("Walking Lunge", [Quads, Glutes], [Hamstrings, Calves], None, Beginner, "Step forward into a lunge, lower your back knee toward the floor, then step through into the next rep."),
        C("Dumbbell Lunge", [Quads, Glutes], [Hamstrings, Calves], Dumbbells, Intermediate, "Hold dumbbells at your sides. Lunge forward, lower until both knees are about 90°, and push back to start."),
        C("Split Squat", [Quads, Glutes], [Hamstrings], None, Beginner, "Stagger your stance and lower straight down until your back knee nearly touches the floor, then rise."),
        C("Leg Press", [Quads, Glutes], [Hamstrings], Machine, Beginner, "Feet shoulder-width on the platform. Lower until your knees reach about 90°, then press without locking out."),
        I("Leg Extension", [Quads], [], Machine, Beginner, "Sit with the pad on your lower shins. Extend your knees fully, squeeze, then lower slowly."),
        T("Wall Sit", [Quads], [Glutes, Calves], None, Beginner, true, "Back against a wall, thighs parallel to the floor, knees over ankles. Hold."),
        C("Jump Squat", [Quads, Glutes], [Calves, Hamstrings], None, Intermediate, "Squat down, then explode upward. Land softly and flow straight into the next rep."),
        C("Pistol Squat", [Quads, Glutes], [Abs, Calves], None, Advanced, "Stand on one leg with the other extended forward. Squat down on the standing leg, then rise. Use support if needed."),
        C("Band Squat", [Quads, Glutes], [Hamstrings], Bands, Beginner, "Stand on the band, holding the ends at your shoulders. Squat deeply and stand against the resistance."),

        // ---------- Hamstrings ----------
        C("Barbell Romanian Deadlift", [Hamstrings, Glutes], [LowerBack, Forearms], Barbell, Intermediate, "Soft knees, flat back. Push your hips back, sliding the bar down your thighs until you feel a hamstring stretch, then stand."),
        C("Dumbbell Romanian Deadlift", [Hamstrings, Glutes], [LowerBack, Forearms], Dumbbells, Beginner, "Soft knees, flat back. Push your hips back with the dumbbells close to your legs, then squeeze up to stand."),
        C("Single-Leg Romanian Deadlift", [Hamstrings, Glutes], [LowerBack, Abs], None, Intermediate, "Balance on one leg and hinge forward, extending the other leg behind. Return upright by squeezing your glute."),
        C("Bodyweight Good Morning", [Hamstrings, Glutes], [LowerBack], None, Beginner, "Hands behind your head, soft knees. Push your hips back with a flat spine until you feel a hamstring stretch, then stand."),
        I("Lying Leg Curl", [Hamstrings], [Calves], Machine, Beginner, "Lie face down with the pad above your heels. Curl your heels to your glutes, then lower slowly."),
        I("Band Hamstring Curl", [Hamstrings], [Calves], Bands, Beginner, "Anchor the band low, loop it around your ankle. Curl your heel toward your glutes, then return slowly."),
        I("Towel Hamstring Curl", [Hamstrings], [Glutes, Calves], None, Intermediate, "On your back with heels on towels on a smooth floor. Lift your hips and slide your heels in, then out."),
        I("Nordic Curl", [Hamstrings], [Calves, Glutes], None, Advanced, "Kneel with your feet anchored. Lower your torso forward as slowly as you can, catching yourself with your hands."),

        // ---------- Calves ----------
        I("Standing Calf Raise", [Calves], [], None, Beginner, "Stand tall, ideally with your toes on a step. Rise onto your toes, pause, and lower into a full stretch."),
        I("Single-Leg Calf Raise", [Calves], [], None, Intermediate, "Balance on one foot. Raise your heel as high as you can, pause, and lower slowly through a full range."),
        I("Dumbbell Calf Raise", [Calves], [], Dumbbells, Beginner, "Hold dumbbells at your sides and rise onto your toes. Pause at the top, then lower slowly."),
        I("Seated Calf Raise", [Calves], [], Machine, Beginner, "Pad on your lower thighs. Press up through the balls of your feet, pause, and lower into a deep stretch."),
        I("Barbell Calf Raise", [Calves], [], Barbell, Intermediate, "Bar on your upper back, toes on a plate or step. Rise high onto your toes, then lower slowly."),
    ];

    /// <summary>Dynamic warm-up moves per muscle group.</summary>
    public static IReadOnlyDictionary<MuscleGroup, string> WarmUps { get; } = new Dictionary<MuscleGroup, string>
    {
        [Chest] = "Arm swings across the chest and open (10 each)",
        [Lats] = "Cat-cow and thoracic rotations (8 each)",
        [Quads] = "Bodyweight squats and leg swings (10 each)",
        [Glutes] = "Glute bridges and hip circles (10 each)",
        [Hamstrings] = "Good-morning hinges and leg swings (10 each)",
        [Shoulders] = "Arm circles and band or towel shoulder dislocates (10 each)",
        [Traps] = "Shoulder rolls and shrugs (10 each)",
        [LowerBack] = "Cat-cow and bird dogs (8 each)",
        [Biceps] = "Light elbow flexion swings and arm circles (10 each)",
        [Triceps] = "Overhead triceps reach and light elbow extensions (10 each)",
        [Abs] = "Dead bugs and gentle cat-cow (8 each)",
        [Obliques] = "Standing torso twists and side reaches (10 each side)",
        [Forearms] = "Wrist circles and finger flexes (10 each)",
        [Calves] = "Ankle circles and light calf raises (12 each)",
    };

    /// <summary>Static stretches per muscle group.</summary>
    public static IReadOnlyDictionary<MuscleGroup, string> Stretches { get; } = new Dictionary<MuscleGroup, string>
    {
        [Chest] = "Doorway chest stretch — 30 s each side",
        [Lats] = "Hanging or kneeling overhead lat stretch — 30 s each side",
        [Quads] = "Standing quad stretch — 30 s each leg",
        [Glutes] = "Figure-four stretch — 30 s each side",
        [Hamstrings] = "Seated forward fold — 30–45 s",
        [Shoulders] = "Cross-body shoulder stretch — 30 s each arm",
        [Traps] = "Ear-to-shoulder neck stretch — 30 s each side",
        [LowerBack] = "Child's pose — 45 s",
        [Biceps] = "Wall biceps stretch — 30 s each arm",
        [Triceps] = "Overhead triceps stretch — 30 s each arm",
        [Abs] = "Cobra or upward-facing stretch — 30 s",
        [Obliques] = "Standing side bend — 30 s each side",
        [Forearms] = "Wrist flexor and extensor stretch — 30 s each",
        [Calves] = "Wall calf stretch — 30 s each leg",
    };
}

// Reference solutions per stage (found with "run.sh search" / "run.sh rules", kept as regression checks).
// add(stageId, launchTime, angleDeg, power, burnTime (-1 = none), anchor x, anchor y, ...)
// Where two are listed, the second is the widest 3-star route the rule check found (centred inputs).
using System;

public static class ReferenceSolutions
{
    public static void Register(Action<string, double, float, float, float, float[]> add)
    {
        add("1-1", 0.0, 65.84f, 0.999f, -1f, new float[0]);
        add("2-1", 0.0, 60.77f, 0.417f, -1f, new[] { 1.428f, 1.406f });
        add("3-1", 0.0, 6.31f, 0.912f, 8.257f, new float[0]);
        add("4-1", 5.784, 335.76f, 0.877f, -1f, new float[0]);
        add("4-1", 6.207, 344.59f, 1.000f, -1f, new float[0]);
        add("5-1", 0.0, 12.00f, 0.603f, 4.561f, new float[0]);
        add("5-1", 0.0, 177.41f, 0.898f, 6.229f, new float[0]);
        // 5-H1: pass just behind Ares (0.76 away) at 1.35 s, burn at 2.08 s to correct the course.
        add("5-H1", 5.440, 329.60f, 0.994f, 2.079f, new float[0]);
        // 5-H2 v3: gentle sideways launch around the binary into the lower mouth, no anchor.
        add("5-H2", 7.853, 5.36f, 0.360f, -1f, new float[0]);
    }
}

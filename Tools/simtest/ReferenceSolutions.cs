// Reference solutions per stage (found with "run.sh search", kept as regression checks).
// add(stageId, launchTime, angleDeg, power, burnTime (-1 = none), anchor x, anchor y, ...)
using System;

public static class ReferenceSolutions
{
    public static void Register(Action<string, double, float, float, float, float[]> add)
    {
        add("1-1", 0.0, 65.84f, 0.999f, -1f, new float[0]);
        add("2-1", 0.0, 60.77f, 0.417f, -1f, new[] { 1.428f, 1.406f });
        add("3-1", 0.0, 6.31f, 0.912f, 8.257f, new float[0]);
        add("4-1", 5.784, 335.76f, 0.877f, -1f, new float[0]);
        add("5-1", 0.0, 12.00f, 0.603f, 4.561f, new float[0]);
        add("5-H1", 5.440, 329.60f, 0.994f, 2.079f, new float[0]);
        add("5-H2", 2.625, 308.5f, 0.10f, -1f, new float[0]);
        add("5-H2", 2.913, 165.65f, 0.351f, -1f, new[] { 3.577f, -4.682f });
    }
}

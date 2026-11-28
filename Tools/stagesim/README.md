# stagesim

Python port of the GRAVITO ball physics (same constants as `GravityManager`, `BallController`,
`BallSpawner` defaults: base gravity (0,-2.5), softening 0.6, inverse square, range fade 75–100 %,
max accel 40, max speed 14, dt 0.02, initial velocity (0,-0.5), radius 0.22).

- `sim.run()` – obstacle contact = stop (conservative)
- `sim.run_bounce()` – simple restitution 0.45 bounce (closer to Unity's Rigidbody2D result)
- `tune2.single(stage)` – grid search over one player source

Used to check that each stage fails without player sources and has solving placements.
It approximates Box2D collision; final tuning must be done in Unity.

```
cd Tools/stagesim && python3 -c "from tune2 import *; print(single('Stage01'))"
```

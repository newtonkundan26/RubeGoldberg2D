# Rube Goldberg 2D (Unity 6000.3.31f1)

1. Unity Hub > Add > Add project from disk > this folder. Open with 6000.3.31f1.
   (First open installs the Input System package; accept a restart if Unity asks.)
2. The scene builds itself on first open. If not: Tools > Build Rube Goldberg Scene.
3. Press Play. Only the red ball moves at first; each object wakes the next.

Chain: Ball 1 > ramp > dominoes > yellow Ball 2 > Seesaw (Hinge) > Spring pad (Spring)
> ramp > Pendulum (Distance) > Crate (Fixed + Friction) > Cart (Wheel)
> Block (Slider) > Follower (Relative) > Balloon (Target).

Yellow ball: PlayerMove + AddForce scripts. WASD / arrows to move, Space to jump.
AddForce force = 0 (a start kick would pull the ball off before the dominoes arrive).

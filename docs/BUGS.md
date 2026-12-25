# Bug log

Format for each entry: date, commit or tag, steps to reproduce, expected result, actual result, severity (blocker / major / minor).

## Open

- **Cross-platform determinism (minor, not reproduced).** `MathF.Sin` and `MathF.Cos` may differ in the last bits between a Windows client and a Linux server. Decide in Step 5: reconcile with a tolerance, or quantize yaw. Never compare `PlayerState` with exact equality across machines.

## Fixed in Step 1 (found by review)

- Non-finite or huge movement input permanently corrupted the player (critical).
- Velocity into a wall was kept, so the player stuck to walls (major).
- Wall sliding speed depended on world direction (major).
- Acceleration was up to 41% faster on diagonals (major).

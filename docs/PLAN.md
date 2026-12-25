# Plan

Ordered build plan. Each step ends with a "Done when" checklist and a git tag.

0. Environment and repository (tag `v0.0.1`)
1. Simulation core: tick loop, movement, collision rules, unit tests
2. Local first-person prototype on a blockout map (`v0.1.0-local`)
3. Weapons and combat rules in `sim/` (`v0.2.0-combat`)
4. Local combat prototype: hit feedback, bots, respawn (`v0.2.x`)
5. Networking: headless dedicated server, client prediction, lag compensation (`v0.3.0-online`)
6. Match flow: lobby, teams, scoring, end screen (`v0.4.0-match`)
7. Robot builder: parts with stat effects (`v0.5.0-robots`)
8. Maps and competitive polish (`v0.6.0-maps`)
9. Steam integration (`v0.7.0-steam`)
10. Final art, audio, release prep (`v1.0.0`)

Rules: one branch per step, merge only when the step's "Done when" passes, never commit build output, tag each passed step so any step can be restored.

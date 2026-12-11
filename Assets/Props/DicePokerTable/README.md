# Dice poker table (3D)

Octagonal poker table (blue felt, padded black rail, 8 cup holders, black pedestal on a round base) with 5 dice
scattered on the felt. Meshes are built in code (`DicePokerTable.cs`), Standard materials, so `UtsToonify.Apply`
gives the UTS3 toon + bold outline. Each die has an additive outer-glow shell (`Resources/DicePokerGlow.shader`).

## Wiring (3D 맵 thread)
- Billboards.cs `BuildProps`, after the wheel `foreach`:
  `foreach (var it in items) if (it.k == "dicet") Prop(DicePokerTable.Spawn(it.x, it.y).gameObject);`
- Items3.cs `DrawItemRest`: the `case "dicet": { ... }` 2D drawing becomes
  `case "dicet": if (DicePokerTable.Current) DicePokerTable.Current.SetGlow(it.left > 0); Label("주사위 테이블" + (it.left > 0 ? " (" + it.left + "회)" : " (끝)"), x, y + 62, "#fff"); return;`

## API for the roll presentation (DicePokerFx)
- `DicePokerTable.Current` the table in the current room (null when none).
- `dice[0..4]` die Transforms (children of the table, free to move/rotate), `restPos/restRot` local rest poses, `ResetDice()`.
- `SetGlow(bool)`, `SetGlow(i, bool)`, `glowColor`.
- `FaceUp(i, value[, yaw])` turns a die so 1..6 points up. Face directions: `FaceDir(v)` (1 +Y, 6 -Y, 2 +X, 5 -X, 3 +Z, 4 -Z).
- `FeltY` world height of the felt, `DieSize` world edge length.

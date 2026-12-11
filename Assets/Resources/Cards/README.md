# Card faces

Generated, do not hand-edit. Load with `Resources.Load<Texture2D>("Cards/<skin>/<suit><rank>")`. 500x700 PNG, transparent rounded corners.

- `<skin>/<suit><rank>.png`: skin = red | black | normal | negative, suit = S H D C, rank = 2..14 (14 = A), matching `Holding.suit` / `Holding.rank`.
- `<skin>/joker.png` (suit "J"), `<skin>/back.png`, `bluff.png` (suit "B", 뻥카드, same for every skin).
- Editions (holo, rain, gold, glass, ruby, sapph) are enchants drawn on top of these faces, not separate art.

Regenerate: `node card-art/tools/export.js <path to Assets/Resources/Cards>` (source: `card-art/project/Main.dc.html`).

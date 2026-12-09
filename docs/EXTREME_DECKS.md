# Extreme bot decks

Three decks for the Extreme difficulty, built 2026-12-09 from every card up to v1.17 (Bats, Thea, Stalker, Headmaster,
The Test Lab, Bounty Hunter, Wanted, Serene Night, Imposter included). The Extreme bot thinks like the Hard bot; the
decks are what make it extreme. Each one wins in its own way.

Measured against the 8 Hard decks (ranks 1-8), Hard bot on both sides, decks shuffled, 6 games per seat per matchup
(96 games per deck). Turn numbers count both players' turns.

| Deck | Plan | Win rate | Typical win |
|---|---|---|---|
| Midnight Blitz | Win as fast as possible | 75.0% | turn 11 (median) |
| Endless Vigil | Stall until the opponent runs out of cards | 75.0% | turn 88; 70 of 72 wins by deck-out |
| Chaos Workshop | Random crafting with early pressure | 71.9% | turn 13 (median) |

## Midnight Blitz (40)
11 Essence, 2 Evil Hideout, 4 Bats, 4 Dander, 2 Crow, 4 Hellshot Hattori, 2 Kitsune Hattori, 4 Nightmare Claws,
3 Shadow Edge, 2 Adrenaline, 2 Xull's Fury.
Evil Hideout gives Shadow and Wild legends +3 attack. Cheap Katars and Sword legends clear the board and hit you every
turn. Xull's Fury beat Bouncy Bomb (82% vs 77% on Normal).

## Endless Vigil (50)
15 Essence, 4 Leaves From the Vine, 4 Silent Galaxy, 1 Space Time, 4 Kor, 3 Forest Guardian, 4 Spectral Guardian,
2 The Rock, 1 Snowman Kor, 2 Krabby Patty, 2 <3, 2 Serene Night, 2 Snow Globe, 2 Ymir's Breath, 2 Tombstone.
There is no maximum deck size: with 10 more cards than a 40-card deck, the opponent runs out first and loses more HP
each turn after that. Leaves From the Vine stops all legend damage; Silent Galaxy is the second lock (only Cosmic
legends deal damage). Walls keep a legend on the field so you can't be hit. Size tested: 40 (37%), 45 (63%), 50 (67%),
55 (64%), 60 (57%), 70 (46%) on Normal. Weak spots: Silent Commander (its legends are Cosmic) and Mastermind, who locks
the stage on Matrix.

## Chaos Workshop (44)
13 Essence, 3 The Workshop, 4 Chest, 2 Wild Chest, 3 Forgeborne Chest, 3 Dark Duo, 3 Cursed Kunai, 4 Bats, 4 Dander,
2 Crow, 3 Nightmare Claws.
The Workshop crafts a random card every turn instead of drawing, so the deck never runs out, and the chests craft
more. A chest-only version won 44%; the early Bats, Dander and Crows (Katars, so Cursed Kunai's weapons fit) took it
to 77% on Normal.

## Hoarding (Extreme bot)
While Leaves From the Vine is up, the Extreme bot keeps a full hand (15) so it draws nothing and its deck lasts. Its
legends take the missed-draw damage (1, then 1 more per miss in a row) and Leaves heals them 1 a turn; when a legend
would drop below 3 HP after the next miss, it plays one card (Essence first, never a stage) or discards one, so the next
draw comes and the streak starts over. It doesn't hoard with no legend on the field, an empty deck, or 4+ more cards in
its deck than the opponent. This is the trick a player used to beat Endless Vigil (out-waiting its 50 cards).

Endless Vigil, Hard opponents, 8 games per seat per matchup (128 games):

| Opponents | Without hoarding | With hoarding |
|---|---|---|
| Hard bots | 67.2% | 66.4% |
| Bots that hoard too | 52.3% (39 losses by deck-out) | 75.0% (0 losses by deck-out) |

Midnight Blitz (75.0%) and Chaos Workshop (67.2%) are unchanged with the hoarding brain.

## Tried and dropped
- Western Air Temple swapping walls into hitters: 15%.
- Stun lock (Ani Electrode, Spark of Madness, Stalker, Thea, Bounty Hunter): 28-38%.
- Death's Hour with Blood Shard Bats: 59-63%; without Death's Hour 72-77%, but too close to Midnight Blitz.
- Psycho Power Lin Fei ramp: 23%. Mako's Reef with Orbs: 54%.

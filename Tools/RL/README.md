# Extreme bot training

The Extreme bot is a neural network trained by self-play. This folder trains it; the game only ships the result,
`Assets/Resources/BrawlTCG/Bot/brain.bytes`. The game code is in `Assets/BrawlTCG/Core/Neural/`.

## How it plays fair

It only ever gets `Game.FairView`: the opponent's hand and deck are blanks (only their sizes are kept), an Imposter
decoy looks like the legend it copies, and its own deck order is unknown. It guesses the opponent's cards the way a
player would, from the cards they have shown and the decks people play (`DeckGuess`). `rlsim check` tests all of this.

## How it thinks

`NeuralNet` judges a position (the chance to win). `NeuralPlayer` plans the whole turn (beam search), then plays the
best lines on through the opponent's reply and its own next turn against hands the opponent could hold.

## After a balance patch

Retrain when cards change. The game falls back to the old hand-written Extreme logic if the network no longer fits the
card list, so a forgotten retrain can't break a release, but the bot is weaker until it is retrained.

```sh
cd Tools/RL
py -3.13 -m venv .venv && .venv/Scripts/python -m pip install numpy torch --index-url https://download.pytorch.org/whl/cu126   # once
sh build.sh && sh build.sh bin-train    # the simulator, from the game's own code
work/bin/rlsim.exe check                # engine copies and fairness still hold (0 differences, 0 leaks)

# Continue from the last network: a patch takes much less than training from scratch.
.venv/Scripts/python train.py --run patch --init work/final.pt --iters 60 --lr 3e-4

# Check it, then ship it:
work/bin/rlsim.exe duel --a "search:work/patch/net60.bin,TurnsAhead=2,JudgeWeight=12" --b "search:work/final.bin,TurnsAhead=2,JudgeWeight=12" --pairs 300
cp work/patch/net60.bin ../../Assets/Resources/BrawlTCG/Bot/brain.bytes
```

New or removed cards are carried over (`carry_over` in train.py): known cards keep what was learned, new ones start
from the average card. Training stops by itself once it no longer beats its older self (`--min-gain`, `--patience`).

## Learning from the player

Every match against the Extreme bot is saved by the game (Windows: `%USERPROFILE%/AppData/LocalLow/CrossyChainsaw/BrawlTCG/BotGames`,
one text file per match, see `MatchRecord`). `train.py` picks them up by itself (`--human`, `--human-share 0.15`): those games
start partway through one of the player's matches, replayed move by move, and the bot plays on from there against
itself, so it learns the positions the player steers into. Matches that no longer replay (the rules changed) are skipped.

Lookahead: `--search-share 0.3` lets both sides of that share of games plan their turns like the real bot (cheap
settings, `rlsim gen --search`), and a planned position learns half from what the plan expected (`--plan-weight 0.5`):
the network learns to see what the lookahead sees. Those games are about 15 times slower.

Long games: `--stall 0.12` plays the decks built on Leaves From the Vine more often, `--short 0.12` starts games with thin
decks so that running out of cards is close.

## Tools

- `rlsim duel --a X --b Y --pairs N [--decks premade|unseen|file] [--detail 1]`: X and Y are `Easy`..`Extreme` (the old
  bots), `net:file` (one move at a time) or `search:file[,Option=value...]` (the full bot). Every deal is played twice
  with the sides swapped.
- `rlsim gen` / `boot`: training games. `rlsim speed`: timings.

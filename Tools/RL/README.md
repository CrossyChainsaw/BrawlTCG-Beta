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

## Tools

- `rlsim duel --a X --b Y --pairs N [--decks premade|unseen|file] [--detail 1]`: X and Y are `Easy`..`Extreme` (the old
  bots), `net:file` (one move at a time) or `search:file[,Option=value...]` (the full bot). Every deal is played twice
  with the sides swapped.
- `rlsim gen` / `boot`: training games. `rlsim speed`: timings.

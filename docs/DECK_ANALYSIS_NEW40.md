# BrawlTCG deck analysis: 40 new decks (Hard bots)

40 decks built from scratch, each around one or two key cards, played a full round robin with the in-game **Hard** bot on both sides: **31,200 games**, 40 per matchup.

## How this was done

1. **40 decks** were built by hand, 7 Fire, 5 Nature, 5 Cosmic, 4 Magic, 7 Shadow, 5 Wild and 7 Arctic, each with a plan around its key cards (listed per deck below). Every deck is 40 cards with 13–17 Essence.
2. **Tuning:** two passes over all 40 decks. Each pass tried 16 random single-card swaps per deck against the other 39 decks (6 games each, same seeds for every option), and the best swap was kept only if it also won on a fresh set of 16 games per opponent. The key cards were locked at 2–3 copies, and a deck could only add cards of the elements it started with (plus Chest, <3, Orb and Beta Cupcake). Tuning used the **Normal** bot, which is about 13 times faster; 53 swaps were kept.
3. **Round robin:** all 40 tuned decks, 40 games per matchup, each deck going first in half. Both sides are the in-game **Hard** bot, with 50 starting health, shuffled decks and the starting-hand redraw. Each bot decides on a copy of the game where the opponent's hand is hidden, like in a real match. A game still going after 160 turns counts as half a win each.

**Accuracy:** an overall win rate averages 1,560 games and is accurate to about **±2.5 points**. A single matchup (40 games) is only accurate to about ±15 points.

**Tiers:** **S** 70%+, **A** 60–70%, **B** 45–60%, **C** under 45%.

**Overall:** the player going first wins **56.6%**, an average game lasts **33.8 turns**, and **407** games (1.3%) hit the turn limit.

## Key findings

- **Freeze is the strongest new mechanic, maybe too strong.** Three of the top six decks are freeze decks: **Frostbite Blades #1 (72.0%)**, **Ymir's Winter #2 (70.4%)** and **Permafrost Lords #6 (66.4%)**. A frozen legend stays frozen until it's hit, and these decks freeze something every turn.
  - **Frozen Edge on Ninja Spirit** is the problem card pair: Phantom Slash needs no weapon, so a 2-cost legend freezes the opponent's best legend every turn for free. Frostbite Blades wins in 22 turns on average.
  - **Ymir's Winter** locks the board: its games last 53 turns and it has 83 draws. Starfall Fists wins only 4% against it, Snowball Fight 0%.
  - **Mustafar is the counter, if the deck also hits hard.** Molten Kor brings Mustafar (legends can't be frozen), and three of the four decks running it beat Ymir's Winter: **Scorch Axes 82%**, **Last Ember 70%**, **Wildfire Blasters 62%**. Ember Storm runs it too but loses (22%): it can't deal enough damage.
  - **Possible fixes:** Frozen Edge freezes only when the attack burns it; Ymir's Breath freezes for one turn; or freeze thaws at the end of the frozen legend's next turn.
- **Owl Spirit is very efficient at 3 cost.** Tuning added it to **5 decks** (Midnight Orbs, Eclipse Ascendant, Frostbite Blades, Snowball Fight, Bubble Tide), more than any other card. A 5/5 whose Wing Attack needs no weapon is a lot for 3 Essence, and Snow Stalker summons one every turn for free (Owl Parliament #10).
- **Silent Galaxy is still the strongest stage.** **Silent Commander** (Astro Commander + Galaxy) beats **35 of 39** decks, more than any other deck, and tuning added Silent Galaxy to two more Cosmic decks (Knuckle Grove, Lance Constellation).
- **Burn weapons are good on decks that already hit hard.** **Scorch Axes (#4, Flashfire)** is a top deck; **Wildfire Blasters (#20, Blazing Fire)** is average; **Ember Storm (#35, The Firehawk)** is near the bottom. Burn adds 1 HP a turn, and Fire legends are immune, so it's a bonus, not a plan.
- **Full Armor is too expensive.** **Armored Glass** (Full Armor on Jhala and Astro Commander) is C tier (40.5%). Five Essence for two blocked hits is a whole turn, and freeze and stun still stop the armored legend from attacking. A cost of 3 looks right.
- **The expensive cards don't work.** **Final Form Petra (10)** is last (12.6%), **Promotion II (8)** in Enchanted Ward is 39th, **Sozin's Comet (7)** 34th, **Witch Party (6)** 37th, and **Full Eclipse (7)** 27th. By the time they land, the board is usually decided. The same finding as every earlier analysis.
- **Leaves From the Vine causes stalls.** Tuning added it to Ember Storm (burn still ticks while no one can deal damage), and Ember Storm then had the most draws of any deck (84).
- **Going first matters:** 56.6% for the first player overall, and every deck wins more going first.

## Ranking

| # | Deck | Group | Key cards | Win rate | Tier | 1st / 2nd | Avg turns | Beats |
|---|---|---|---|---|---|---|---|---|
| 1 | [Frostbite Blades](#frostbite-blades) | Arctic | Frozen Edge, Ninja Spirit | **72.0%** | S | 78.6% / 65.4% | 24.4 | 34/39 |
| 2 | [Ymir's Winter](#ymirs-winter) | Arctic | Ymir's Breath, Snowman Kor | **70.4%** | S | 76.5% / 64.3% | 53.0 | 33/39 |
| 3 | [Phantom Legion](#phantom-legion) | Shadow | Dullahan Jiro, Ninja Spirit | **69.8%** | A | 76.9% / 62.8% | 31.3 | 32/39 |
| 4 | [Scorch Axes](#scorch-axes) | Fire | Flashfire | **69.4%** | A | 75.4% / 63.3% | 30.0 | 34/39 |
| 5 | [Bifrost Titans](#bifrost-titans) | Cosmic | Aurora Brynn, Bifrost Edge | **69.0%** | A | 78.2% / 59.8% | 24.2 | 33/39 |
| 6 | [Permafrost Lords](#permafrost-lords) | Arctic | Permafrost, Chopsicle, Superfan Brynn | **66.4%** | A | 76.3% / 56.5% | 27.6 | 31/39 |
| 7 | [Silent Commander](#silent-commander) | Cosmic | Astro Commander, Silent Galaxy | **65.7%** | A | 73.7% / 57.8% | 37.5 | 35/39 |
| 8 | [Rock Bottom](#rock-bottom) | Wild | Did Shaw Win Yet?, The Rock | **65.6%** | A | 72.3% / 58.9% | 32.9 | 30/39 |
| 9 | [Cody Control](#cody-control) | Wild | Cody Travis, Tombstone | **63.4%** | A | 69.8% / 56.9% | 38.1 | 27/39 |
| 10 | [Owl Parliament](#owl-parliament) | Arctic | Snow Stalker, Owl Spirit | **62.8%** | A | 66.9% / 58.7% | 33.2 | 28/39 |
| 11 | [Shadow Summit](#shadow-summit) | Shadow | Kitsune Hattori, Dark Duo | **62.1%** | A | 68.8% / 55.4% | 29.1 | 29/39 |
| 12 | [Queen's Court](#queens-court) | Nature | Faerie Queen | **60.6%** | A | 68.8% / 52.4% | 26.8 | 29/39 |
| 13 | [Devourer](#devourer) | Shadow | Raymesis | **56.7%** | B | 63.3% / 50.1% | 27.5 | 23/39 |
| 14 | [Lance Constellation](#lance-constellation) | Cosmic | Orion, Galaxy Lance | **56.2%** | B | 65.6% / 46.7% | 31.8 | 23/39 |
| 15 | [Knuckle Grove](#knuckle-grove) | Nature | Rayman | **56.0%** | B | 62.2% / 49.7% | 30.9 | 25/39 |
| 16 | [Last Ember](#last-ember) | Fire | Fallout, Molten Kor | **55.7%** | B | 61.5% / 49.9% | 47.4 | 22/39 |
| 17 | [Pack Howl](#pack-howl) | Wild | A-Oooooo, Dander | **55.0%** | B | 61.5% / 48.5% | 28.2 | 23/39 |
| 18 | [Arcadia's Bloom](#arcadias-bloom) | Magic | Arcadia, Holy Covenant | **54.2%** | B | 62.6% / 45.9% | 29.1 | 21/39 |
| 19 | [Workshop Meltdown](#workshop-meltdown) | Fire | Ulgrim, Iron Lady | **53.2%** | B | 62.1% / 44.3% | 31.0 | 19/39 |
| 20 | [Wildfire Blasters](#wildfire-blasters) | Fire | Blazing Fire, Heatblast | **53.0%** | B | 58.5% / 47.5% | 28.8 | 23/39 |
| 21 | [Starfall Fists](#starfall-fists) | Cosmic | Wu Shang, Space Time | **52.8%** | B | 60.5% / 45.0% | 32.7 | 22/39 |
| 22 | [Bouncy Bombers](#bouncy-bombers) | Shadow | Caspian, Bouncy Bomb | **49.9%** | B | 57.2% / 42.7% | 37.3 | 17/39 |
| 23 | [Plague Alchemy](#plague-alchemy) | Magic | Plague Knight | **49.3%** | B | 55.4% / 43.1% | 40.3 | 19/39 |
| 24 | [Double Tap](#double-tap) | Shadow | Hellshot Hattori, Adrenaline | **48.6%** | B | 55.3% / 41.9% | 24.6 | 16/39 |
| 25 | [Stampede Chest](#stampede-chest) | Wild | Wild Chest, The Minotaur | **46.1%** | B | 53.6% / 38.7% | 28.2 | 16/39 |
| 26 | [Wanted Saiyan](#wanted-saiyan) | Wild | Wanted, Super Saiyan | **43.6%** | C | 50.4% / 36.8% | 32.2 | 14/39 |
| 27 | [Eclipse Ascendant](#eclipse-ascendant) | Arctic | Full Eclipse | **43.6%** | C | 51.2% / 35.9% | 32.9 | 12/39 |
| 28 | [Bubble Tide](#bubble-tide) | Arctic | Bubble, Atlantean Ada | **41.8%** | C | 49.3% / 34.3% | 28.3 | 11/39 |
| 29 | [Armored Glass](#armored-glass) | Fire | Full Armor, Jhala | **40.5%** | C | 49.7% / 31.3% | 25.4 | 11/39 |
| 30 | [Evergrowth](#evergrowth) | Nature | Fangwild | **38.2%** | C | 46.1% / 30.3% | 39.2 | 10/39 |
| 31 | [Matrix Breakers](#matrix-breakers) | Cosmic | Witch Scarlet, Breaker Shang | **37.3%** | C | 43.9% / 30.6% | 30.9 | 9/39 |
| 32 | [Midnight Orbs](#midnight-orbs) | Shadow | Death's Hour, Fox Spirit | **37.2%** | C | 43.1% / 31.3% | 47.9 | 10/39 |
| 33 | [Snowball Fight](#snowball-fight) | Arctic | Alpine Kaya, Snowball | **36.4%** | C | 39.1% / 33.8% | 49.6 | 13/39 |
| 34 | [Comet Rising](#comet-rising) | Fire | Sozin's Comet, Fury Shang | **35.9%** | C | 42.7% / 29.0% | 28.1 | 4/39 |
| 35 | [Ember Storm](#ember-storm) | Fire | The Firehawk, Deathcap | **33.6%** | C | 35.5% / 31.7% | 43.0 | 6/39 |
| 36 | [Spore Storm](#spore-storm) | Nature | Deathcap, Sacred Relic | **33.6%** | C | 39.4% / 27.8% | 28.8 | 5/39 |
| 37 | [Witching Hour](#witching-hour) | Magic | Witch Party, Fait | **31.0%** | C | 36.3% / 25.6% | 39.1 | 6/39 |
| 38 | [Spirit Garden](#spirit-garden) | Nature | Art Class | **30.1%** | C | 34.1% / 26.1% | 42.5 | 5/39 |
| 39 | [Enchanted Ward](#enchanted-ward) | Magic | Enchantress | **20.7%** | C | 23.7% / 17.7% | 47.7 | 2/39 |
| 40 | [Petra's Ascension](#petras-ascension) | Shadow | Final Form Petra, Afterlife | **12.6%** | C | 16.1% / 9.0% | 32.1 | 1/39 |

## By element

| Group | Decks | Average | Best | Worst |
|---|---|---|---|---|
| Fire | 7 | 48.8% | Scorch Axes (69.4%) | Ember Storm (33.6%) |
| Nature | 5 | 43.7% | Queen's Court (60.6%) | Spirit Garden (30.1%) |
| Cosmic | 5 | 56.2% | Bifrost Titans (69.0%) | Matrix Breakers (37.3%) |
| Magic | 4 | 38.8% | Arcadia's Bloom (54.2%) | Enchanted Ward (20.7%) |
| Shadow | 7 | 48.1% | Phantom Legion (69.8%) | Petra's Ascension (12.6%) |
| Wild | 5 | 54.7% | Rock Bottom (65.6%) | Wanted Saiyan (43.6%) |
| Arctic | 7 | 56.2% | Frostbite Blades (72.0%) | Snowball Fight (36.4%) |

- **Arctic** has both extremes: the freeze decks are at the top, while the decks built on Snowball, Bubble and Full Eclipse are C tier.
- **Magic** is the weakest group: its decks are card engines (Witch Party, Plague Knight, Enchantress) without enough damage.

## Every deck

### 1. Frostbite Blades

**72.0% · S tier · Arctic** · key cards: Frozen Edge, Ninja Spirit

- **Plan:** Frozen Edge on Ninja Spirit (free Phantom Slash, no weapon needed) freezes a legend every turn; Dullahan Jiro makes more Ninja Spirits; Hellshot and Kitsune Hattori hit. Evil Hideout for +3.
- **Result:** #1 at 72.0%. Cheap, fast (wins in 22 turns) and it freezes the opponent's best legend every turn. This is the balance problem flagged earlier: Frozen Edge on Ninja Spirit is too good.
- **Going first / second:** 78.6% / 65.4%. **Games:** 24.4 turns on average (wins 22, losses 31). **Beats** 34 of 39 decks.
- **Best matchups:** Petra's Ascension 100.0%, Enchanted Ward 97.5%, Wanted Saiyan 95.0%
- **Worst matchups:** Phantom Legion 42.5%, Scorch Axes 42.5%, Silent Commander 47.5%
- **Tuning changed:** +1 Owl Spirit, -1 Bouncy Bomb
- **Final list (40):** 14x Essence, 2x Evil Hideout, 1x Bouncy Bomb, 2x Vial of Crows, 1x Jhala, 4x Ninja Spirit, 2x Hellshot Hattori, 3x Dullahan Jiro, 2x Kitsune Hattori, 1x Owl Spirit, 1x Shadow Spear, 3x Shadow Edge, 4x Frozen Edge

### 2. Ymir's Winter

**70.4% · S tier · Arctic** · key cards: Ymir's Breath, Snowman Kor

- **Plan:** Snowman Kor freezes a legend every turn (now needs a Gauntlets), Ymir's Breath freezes the whole enemy board; Arctic legends hit while they're frozen. Tuning added Full Eclipse.
- **Result:** #2 at 70.4%, but the games are very long (53 turns) and 83 draws. Freeze lock is close to a hard lock: Starfall Fists wins 4% against it. Its counters are the Mustafar decks: Scorch Axes (82%), Last Ember (70%) and Wildfire Blasters (62%).
- **Going first / second:** 76.5% / 64.3%. **Games:** 53.0 turns on average (wins 48, losses 44). **Beats** 33 of 39 decks.
- **Best matchups:** Snowball Fight 100.0%, Starfall Fists 96.2%, Matrix Breakers 96.2%
- **Worst matchups:** Scorch Axes 17.5%, Last Ember 30.0%, Wildfire Blasters 37.5%
- **Tuning changed:** +1 Full Eclipse, -1 Alpine Kaya
- **Final list (40):** 15x Essence, 1x Full Eclipse, 2x Snowball, 3x Ymir's Breath, 3x Snowman Kor, 2x Atlantean Ada, 1x Alpine Kaya, 2x Owl Spirit, 2x Snow Stalker, 1x Aqua Blasters, 2x North Wind, 2x Rippers, 2x Spine-Chilling Fists, 2x Glacier's Grace

### 3. Phantom Legion

**69.8% · A tier · Shadow** · key cards: Dullahan Jiro, Ninja Spirit

- **Plan:** Dullahan Jiro summons Ninja Spirits every turn; Ninja Spirit's Phantom Slash needs no weapon. Afterlife, Cursed Kunai and Forgeborne Chests refill.
- **Result:** #3. A free 3-damage body every turn adds up fast. It is one of the two decks that beat Frostbite Blades (58%, with Scorch Axes).
- **Going first / second:** 76.9% / 62.8%. **Games:** 31.3 turns on average (wins 29, losses 34). **Beats** 32 of 39 decks.
- **Best matchups:** Enchanted Ward 97.5%, Petra's Ascension 97.5%, Witching Hour 91.2%
- **Worst matchups:** Silent Commander 41.2%, Ymir's Winter 42.5%, Arcadia's Bloom 42.5%
- **Tuning changed:** +1 Forgeborne Chest, +1 Cursed Kunai, -1 Necro Aura, -1 Shadow Spear
- **Final list (40):** 13x Essence, 2x Bouncy Bomb, 2x Forgeborne Chest, 1x Cursed Kunai, 2x Afterlife, 2x Mastermind, 4x Ninja Spirit, 4x Dullahan Jiro, 2x Kitsune Hattori, 2x The Rock, 1x Necro Aura, 1x Shadow Spear, 4x Shadow Edge

### 4. Scorch Axes

**69.4% · A tier · Fire** · key cards: Flashfire

- **Plan:** Axe legends from every element (Raymesis, The Minotaur, Ulgrim, Jhala, Rayman) with Flashfire for burn on every hit, Mustafar from Molten Kor, Xull's Fury and Bouncy Bomb.
- **Result:** #4. Big axe legends hit hard anyway; burn plus Mustafar's chip finishes them. Its best matchups are the Arctic decks, and it is the deck that beats Ymir's Winter (82%). No change survived tuning.
- **Going first / second:** 75.4% / 63.3%. **Games:** 30.0 turns on average (wins 29, losses 32). **Beats** 34 of 39 decks.
- **Best matchups:** Petra's Ascension 93.8%, Enchanted Ward 92.5%, Snowball Fight 91.2%
- **Worst matchups:** Cody Control 42.5%, Rock Bottom 42.5%, Bifrost Titans 42.5%
- **Tuning changed:** unchanged
- **Final list (40):** 14x Essence, 2x Bouncy Bomb, 1x Vial of Crows, 2x Xull's Fury, 2x Rayman, 2x Ulgrim, 2x Molten Kor, 2x Jhala, 2x Raymesis, 2x The Minotaur, 3x Boiling Point, 2x Darkheart Axe, 4x Flashfire

### 5. Bifrost Titans

**69.0% · A tier · Cosmic** · key cards: Aurora Brynn, Bifrost Edge

- **Plan:** Aurora Brynn (10/16) with Bifrost Edge (+2 Cosmic axe) and Shattering Star (+2 spear), Superfan Brynn for +2/+2 and free weapons, Raymesis and The Minotaur as more axe legends.
- **Result:** #5. Fast and sturdy, wins in 23 turns. Its one real problem is Frostbite Blades (20%): frozen big legends can't swing.
- **Going first / second:** 78.2% / 59.8%. **Games:** 24.2 turns on average (wins 23, losses 23). **Beats** 33 of 39 decks.
- **Best matchups:** Petra's Ascension 97.5%, Snowball Fight 97.5%, Enchanted Ward 95.0%
- **Worst matchups:** Frostbite Blades 20.0%, Ymir's Winter 43.8%, Queen's Court 45.0%
- **Tuning changed:** +1 Wu Shang, -1 Cosmic Chest
- **Final list (40):** 14x Essence, 2x Super Saiyan, 1x Cosmic Chest, 3x Superfan Brynn, 2x Orion, 1x Wu Shang, 4x Aurora Brynn, 2x Raymesis, 2x The Minotaur, 4x Bifrost Edge, 3x Shattering Star, 2x Hand Saw

### 6. Permafrost Lords

**66.4% · A tier · Arctic** · key cards: Permafrost, Chopsicle, Superfan Brynn

- **Plan:** Axe legends (Aurora Brynn, Raymesis, The Minotaur, Rayman) with Chopsicle and Permafrost: every hit freezes the target, Permafrost also makes it bleed. Superfan Brynn for +2/+2.
- **Result:** #6. Freezing every target with big axes is very strong. Tuning cut one Permafrost: Chopsicle's freeze for 3 does most of the work, the bleed on Permafrost matters less.
- **Going first / second:** 76.3% / 56.5%. **Games:** 27.6 turns on average (wins 28, losses 24). **Beats** 31 of 39 decks.
- **Best matchups:** Enchanted Ward 100.0%, Snowball Fight 92.5%, Witching Hour 90.0%
- **Worst matchups:** Frostbite Blades 22.5%, Double Tap 35.0%, Phantom Legion 35.0%
- **Tuning changed:** +1 Cosmic Chest, +1 Alpine Kaya, -1 Bifrost Edge, -1 Permafrost
- **Final list (40):** 15x Essence, 1x Cosmic Chest, 3x Superfan Brynn, 2x Rayman, 3x Aurora Brynn, 2x Raymesis, 2x The Minotaur, 1x Alpine Kaya, 1x Bifrost Edge, 2x Permafrost, 3x Chopsicle, 2x Snow Shovel, 1x Goofy Goober, 2x Shattering Star

### 7. Silent Commander

**65.7% · A tier · Cosmic** · key cards: Astro Commander, Silent Galaxy

- **Plan:** Astro Commander hits for 14 and its Silence sets Silent Galaxy, so only Cosmic legends can deal damage. Full Armor keeps the 3-HP Commander alive.
- **Result:** #7, and it beats more decks (35 of 39) than anything else. Silent Galaxy is still the strongest stage. Its only bad matchup is Starfall Fists (35%), the other Cosmic deck.
- **Going first / second:** 73.7% / 57.8%. **Games:** 37.5 turns on average (wins 36, losses 36). **Beats** 35 of 39 decks.
- **Best matchups:** Enchanted Ward 97.5%, Petra's Ascension 96.2%, Wanted Saiyan 86.2%
- **Worst matchups:** Starfall Fists 35.0%, Scorch Axes 45.0%, Workshop Meltdown 45.0%
- **Tuning changed:** unchanged
- **Final list (40):** 14x Essence, 3x Silent Galaxy, 2x Cosmic Chest, 2x Full Armor, 2x Artemis, 2x Orion, 2x Wu Shang, 4x Astro Commander, 4x Hardlight Blasters, 1x Infinite & Absolute, 2x Galaxy Lance, 2x Shattering Star

### 8. Rock Bottom

**65.6% · A tier · Wild** · key cards: Did Shaw Win Yet?, The Rock

- **Plan:** Did Shaw Win Yet? crafts two The Rocks (4/20); Minotaurs and Hammers hit; Cody Travis answers.
- **Result:** A (#8). Lots of 20-HP bodies that the opponent can't push through, plus Minotaurs to hit back.
- **Going first / second:** 72.3% / 58.9%. **Games:** 32.9 turns on average (wins 32, losses 31). **Beats** 30 of 39 decks.
- **Best matchups:** Petra's Ascension 97.5%, Enchanted Ward 95.0%, Snowball Fight 93.8%
- **Worst matchups:** Permafrost Lords 25.0%, Frostbite Blades 32.5%, Silent Commander 37.5%
- **Tuning changed:** +1 The Minotaur, -1 Nightmare Claws
- **Final list (40):** 15x Essence, 2x Evil Hideout, 2x <3, 2x Wild Chest, 2x Cody Travis, 4x Did Shaw Win Yet?, 3x The Minotaur, 3x The Rock, 4x Chikara, 2x Smasher, 1x Nightmare Claws

### 9. Cody Control

**63.4% · A tier · Wild** · key cards: Cody Travis, Tombstone

- **Plan:** Cody Travis sets the biggest enemy legend's power to 0, Tombstone eliminates the next; Raymesis, Dark Mage and Mastermind win the long game.
- **Result:** A (#9). Removal plus big bodies works. Weak to the freeze decks (Frostbite Blades 25%, Permafrost Lords 30%).
- **Going first / second:** 69.8% / 56.9%. **Games:** 38.1 turns on average (wins 37, losses 34). **Beats** 27 of 39 decks.
- **Best matchups:** Enchanted Ward 100.0%, Petra's Ascension 97.5%, Witching Hour 93.8%
- **Worst matchups:** Frostbite Blades 25.0%, Permafrost Lords 30.0%, Bifrost Titans 30.0%
- **Tuning changed:** +1 Wild Chest, -1 Vial of Crows
- **Final list (40):** 15x Essence, 1x Vial of Crows, 1x Wild Chest, 2x Forgeborne Chest, 3x Cody Travis, 3x Tombstone, 2x Dark Mage, 2x Raymesis, 2x Mastermind, 2x The Rock, 2x Darkheart Axe, 1x Sleight of Hand, 1x Chikara, 3x Necro Aura

### 10. Owl Parliament

**62.8% · A tier · Arctic** · key cards: Snow Stalker, Owl Spirit

- **Plan:** Snow Stalker summons a free Owl Spirit (5/5) every turn and freezes with Snow Arrow; Owl Spirits from the hand. Tuning added Atlantis and Ymir's Breath.
- **Result:** A (#10). Free 5/5s every turn. Loses to Scorch Axes (25%): Fire axes don't care about Atlantis, and Mustafar prevents freezing.
- **Going first / second:** 66.9% / 58.7%. **Games:** 33.2 turns on average (wins 32, losses 32). **Beats** 28 of 39 decks.
- **Best matchups:** Snowball Fight 98.8%, Petra's Ascension 96.2%, Ember Storm 92.5%
- **Worst matchups:** Scorch Axes 25.0%, Silent Commander 28.7%, Permafrost Lords 32.5%
- **Tuning changed:** +1 Atlantis, +1 Ymir's Breath, -1 Krabby Patty, -1 North Wind
- **Final list (40):** 14x Essence, 1x Atlantis, 2x Snowball, 2x Water Tribe, 1x Krabby Patty, 1x Ymir's Breath, 2x Alpine Kaya, 3x Owl Spirit, 4x Snow Stalker, 2x Sakura Strike, 3x North Wind, 3x Winter Daggers, 2x Glacier's Grace

### 11. Shadow Summit

**62.1% · A tier · Shadow** · key cards: Kitsune Hattori, Dark Duo

- **Plan:** Kitsune Hattori (15/13) as the finisher, Dark Duo for two free Shadow legends, Tombstone and Forgeborne Chests.
- **Result:** A (#11). Big Shadow bodies plus removal. Silent Commander beats it 85% (Galaxy stops non-Cosmic damage).
- **Going first / second:** 68.8% / 55.4%. **Games:** 29.1 turns on average (wins 29, losses 27). **Beats** 29 of 39 decks.
- **Best matchups:** Petra's Ascension 100.0%, Enchanted Ward 95.0%, Witching Hour 91.2%
- **Worst matchups:** Silent Commander 15.0%, Frostbite Blades 25.0%, Phantom Legion 37.5%
- **Tuning changed:** +1 Forgeborne Chest, +1 Tombstone, -1 Vial of Crows, -1 Caspian
- **Final list (40):** 14x Essence, 1x Vial of Crows, 1x Forgeborne Chest, 3x Dark Duo, 3x Tombstone, 2x Dark Mage, 1x Caspian, 2x Hellshot Hattori, 4x Kitsune Hattori, 1x Revolvers, 2x Necro Aura, 3x Shadow Spear, 3x Shadow Edge

### 12. Queen's Court

**60.6% · A tier · Nature** · key cards: Faerie Queen

- **Plan:** Every Nature card you play gives all your Nature legends +1/+1 while Faerie Queen is out: many cheap Nature cards (Forest Spirit, 1-cost Nature weapons, Adrenaline) with Briar Rose, Rayman and Forest Guardian. Tuning added Fangwild.
- **Result:** #12, the best Nature deck. Fast (wins in 23 turns). Weak to Silent Commander (Galaxy shuts off its damage) and to freeze.
- **Going first / second:** 68.8% / 52.4%. **Games:** 26.8 turns on average (wins 23, losses 29). **Beats** 29 of 39 decks.
- **Best matchups:** Petra's Ascension 92.5%, Enchanted Ward 90.0%, Stampede Chest 90.0%
- **Worst matchups:** Silent Commander 26.2%, Frostbite Blades 27.5%, Scorch Axes 30.0%
- **Tuning changed:** +1 Fangwild, -1 Demon Bride
- **Final list (40):** 13x Essence, 1x Fangwild, 2x Adrenaline, 4x Briar Rose, 2x Forest Guardian, 2x Rayman, 3x Forest Spirit, 4x Faerie Queen, 1x Axe of Regrowth, 2x Spine-Chilling Fists, 2x Law of the Land, 1x Vinetouched Greatsword, 3x Piercing Regret

### 13. Devourer

**56.7% · B tier · Shadow** · key cards: Raymesis

- **Plan:** Raymesis's Devour knocks out a legend and heals to full; Darkheart Axes, Evil Hideout (+3 for Shadow and Wild), Tombstone.
- **Result:** B (#13). Raymesis is good but Devour needs 3 weapons and burns 2.
- **Going first / second:** 63.3% / 50.1%. **Games:** 27.5 turns on average (wins 29, losses 25). **Beats** 23 of 39 decks.
- **Best matchups:** Petra's Ascension 97.5%, Snowball Fight 97.5%, Enchanted Ward 88.8%
- **Worst matchups:** Frostbite Blades 17.5%, Phantom Legion 27.5%, Queen's Court 30.0%
- **Tuning changed:** +1 Tombstone, -1 Sleight of Hand
- **Final list (40):** 13x Essence, 2x Evil Hideout, 2x Vial of Crows, 2x Forgeborne Chest, 1x Tombstone, 2x Caspian, 4x Raymesis, 2x Mastermind, 2x The Minotaur, 2x Buzz Axe, 4x Darkheart Axe, 2x Sleight of Hand, 2x Katars of the Raven

### 14. Lance Constellation

**56.2% · B tier · Cosmic** · key cards: Orion, Galaxy Lance

- **Plan:** Orion and Artemis with Cosmic Rocket Lances for Flamethrower (+3) and Scythes for Artemis's Gimp; Scythe Forever for Scythes. Tuning added Silent Galaxy.
- **Result:** Middle of the pack. Fine, but no single strong play.
- **Going first / second:** 65.6% / 46.7%. **Games:** 31.8 turns on average (wins 31, losses 31). **Beats** 23 of 39 decks.
- **Best matchups:** Enchanted Ward 93.8%, Witching Hour 91.2%, Petra's Ascension 91.2%
- **Worst matchups:** Bifrost Titans 20.0%, Scorch Axes 22.5%, Frostbite Blades 25.0%
- **Tuning changed:** +1 Silent Galaxy, -1 Cosmic Chest
- **Final list (40):** 13x Essence, 1x Silent Galaxy, 1x Cosmic Chest, 2x Adrenaline, 2x Scythe Forever, 2x Iron Lady, 4x Artemis, 4x Orion, 4x Galaxy Lance, 2x Magma Bolt, 3x Shooting Star, 2x Starry Scythe

### 15. Knuckle Grove

**56.0% · B tier · Nature** · key cards: Rayman

- **Plan:** Rayman's Power Punch (+4 with 2 Gauntlets) backed by other Gauntlets legends (Wu Shang, Breaker Shang, Caspian) and Adrenaline for a second punch. Tuning added Silent Galaxy and Ninja Spirit.
- **Result:** Solid B (#15). Lots of Gauntlets make Rayman a reliable 11-damage hitter. Loses to the freeze decks.
- **Going first / second:** 62.2% / 49.7%. **Games:** 30.9 turns on average (wins 25, losses 33). **Beats** 25 of 39 decks.
- **Best matchups:** Petra's Ascension 92.5%, Spore Storm 90.0%, Enchanted Ward 87.5%
- **Worst matchups:** Ymir's Winter 22.5%, Last Ember 25.0%, Frostbite Blades 27.5%
- **Tuning changed:** +1 Silent Galaxy, +1 Ninja Spirit, -2 Essence
- **Final list (40):** 12x Essence, 1x Silent Galaxy, 1x Vial of Crows, 2x <3, 3x Adrenaline, 4x Rayman, 2x Wu Shang, 2x Breaker Shang, 2x Caspian, 1x Ninja Spirit, 2x Axe of Regrowth, 2x Rippers, 2x Infinite & Absolute, 4x Spine-Chilling Fists

### 16. Last Ember

**55.7% · B tier · Fire** · key cards: Fallout, Molten Kor

- **Plan:** Walls (Molten Kor, Kor, The Rock) and Promotion I stall; when the board is lost, Fallout wipes everything and Iron Lady and Ulgrim rebuild first.
- **Result:** Better than expected (#16). Long games (47 turns). It crushes slow decks and freeze decks (Ymir's Winter 70%) but loses to big fast decks that win before Fallout (Devourer and Bifrost Titans 18%, Shadow Summit 20%).
- **Going first / second:** 61.5% / 49.9%. **Games:** 47.4 turns on average (wins 52, losses 36). **Beats** 22 of 39 decks.
- **Best matchups:** Snowball Fight 87.5%, Ember Storm 86.2%, Petra's Ascension 86.2%
- **Worst matchups:** Devourer 17.5%, Bifrost Titans 17.5%, Shadow Summit 20.0%
- **Tuning changed:** +1 Candlelit Scythe, -1 Essence
- **Final list (40):** 15x Essence, 1x Vial of Crows, 2x Promotion I, 3x Fallout, 2x Kor, 2x Iron Lady, 2x Ulgrim, 3x Molten Kor, 2x The Rock, 2x Chikara, 3x Magma Bolt, 2x Searing Blade, 1x Candlelit Scythe

### 17. Pack Howl

**55.0% · B tier · Wild** · key cards: A-Oooooo, Dander

- **Plan:** Swarm of Danders and Wild legends, then A-Oooooo for +4 attack on all of them.
- **Result:** B (#17). Fast. A-Oooooo at 6 is the bottleneck; freeze decks shut it down.
- **Going first / second:** 61.5% / 48.5%. **Games:** 28.2 turns on average (wins 28, losses 27). **Beats** 23 of 39 decks.
- **Best matchups:** Petra's Ascension 95.0%, Witching Hour 80.0%, Enchanted Ward 80.0%
- **Worst matchups:** Ymir's Winter 18.8%, Frostbite Blades 22.5%, Scorch Axes 27.5%
- **Tuning changed:** +1 Did Shaw Win Yet?, -1 Evil Hideout
- **Final list (40):** 14x Essence, 1x Evil Hideout, 2x Wild Chest, 2x Cursed Kunai, 1x Did Shaw Win Yet?, 3x A-Oooooo, 2x The Minotaur, 2x Fox Spirit, 4x Dander, 1x The Rock, 2x Buzz Axe, 2x Chikara, 4x Nightmare Claws

### 18. Arcadia's Bloom

**54.2% · B tier · Magic** · key cards: Arcadia, Holy Covenant

- **Plan:** Arcadia's Pink Roses (+4 with a Spear and a Greatsword) with Magic and Nature spears and greatswords, Briar Rose and Faerie Queen.
- **Result:** Average (#18). Arcadia hits well once armed but needs two weapon types.
- **Going first / second:** 62.6% / 45.9%. **Games:** 29.1 turns on average (wins 25, losses 32). **Beats** 21 of 39 decks.
- **Best matchups:** Petra's Ascension 92.5%, Evergrowth 85.0%, Comet Rising 77.5%
- **Worst matchups:** Silent Commander 22.5%, Ymir's Winter 27.5%, Rock Bottom 30.0%
- **Tuning changed:** +1 Law of the Land, -1 Essence
- **Final list (40):** 13x Essence, 2x Chest, 2x <3, 2x Adrenaline, 2x Briar Rose, 2x Forest Guardian, 2x Faerie Queen, 4x Arcadia, 4x Law of the Land, 3x Vinetouched Greatsword, 4x Holy Covenant

### 19. Workshop Meltdown

**53.2% · B tier · Fire** · key cards: Ulgrim, Iron Lady

- **Plan:** Ulgrim sets The Workshop (a free random card every turn instead of a draw), Iron Lady and Artemis use Rocket Lances and Scythes for Meltdown (+8) and Scythe Gimp.
- **Result:** Solid middle of the pack. Tuning found nothing to improve. Loses to the freeze decks, which lock Iron Lady before Meltdown is ready.
- **Going first / second:** 62.1% / 44.3%. **Games:** 31.0 turns on average (wins 31, losses 29). **Beats** 19 of 39 decks.
- **Best matchups:** Enchanted Ward 90.0%, Petra's Ascension 88.8%, Snowball Fight 86.2%
- **Worst matchups:** Permafrost Lords 25.0%, Frostbite Blades 27.5%, Pack Howl 32.5%
- **Tuning changed:** unchanged
- **Final list (40):** 14x Essence, 2x Xull's Fury, 2x Dragon's Chest, 3x Iron Lady, 4x Ulgrim, 2x Seven, 2x Artemis, 2x Boiling Point, 4x Magma Bolt, 3x Searing Blade, 2x Candlelit Scythe

### 20. Wildfire Blasters

**53.0% · B tier · Fire** · key cards: Blazing Fire, Heatblast

- **Plan:** Blasters legends (Heatblast, Hellshot Hattori, Astro Commander) with Blazing Fire: every hit sets the target on fire. Molten Kor brings Mustafar for extra chip damage.
- **Result:** Average. Burn only adds 1 HP a turn, so it matters in long games, and Fire-element opponents (Scorch Axes 15%) are immune. Blazing Fire is fine but not a deck by itself.
- **Going first / second:** 58.5% / 47.5%. **Games:** 28.8 turns on average (wins 27, losses 30). **Beats** 23 of 39 decks.
- **Best matchups:** Petra's Ascension 90.0%, Midnight Orbs 87.5%, Ember Storm 80.0%
- **Worst matchups:** Scorch Axes 15.0%, Phantom Legion 22.5%, Cody Control 25.0%
- **Tuning changed:** +1 Wu Shang, -1 Adrenaline
- **Final list (40):** 13x Essence, 2x Bouncy Bomb, 2x Xull's Fury, 1x Adrenaline, 4x Heatblast, 2x Molten Kor, 1x Wu Shang, 2x Astro Commander, 3x Hellshot Hattori, 4x Blazing Fire, 3x Revolvers, 2x Magma Spear, 1x Shadow Edge

### 21. Starfall Fists

**52.8% · B tier · Cosmic** · key cards: Wu Shang, Space Time

- **Plan:** Space Time gives both players an extra card; Wu Shang's Dsig hits every enemy legend; Fait and Caspian draw more. Tuning added Ninja Spirit and Kitsune Hattori.
- **Result:** Average. Space Time helps the opponent as much as you. Ymir's Winter beats it 96%.
- **Going first / second:** 60.5% / 45.0%. **Games:** 32.7 turns on average (wins 29, losses 36). **Beats** 22 of 39 decks.
- **Best matchups:** Petra's Ascension 90.0%, Spirit Garden 87.5%, Enchanted Ward 87.5%
- **Worst matchups:** Ymir's Winter 3.8%, Last Ember 17.5%, Frostbite Blades 20.0%
- **Tuning changed:** +1 Ninja Spirit, +1 Kitsune Hattori, -1 Adrenaline, -1 Caspian
- **Final list (40):** 13x Essence, 3x Space Time, 1x Bouncy Bomb, 2x Cosmic Chest, 1x Adrenaline, 4x Wu Shang, 3x Breaker Shang, 2x Fait, 1x Caspian, 1x Ninja Spirit, 1x Kitsune Hattori, 2x Rippers, 4x Infinite & Absolute, 2x Sweet Magi

### 22. Bouncy Bombers

**49.9% · B tier · Shadow** · key cards: Caspian, Bouncy Bomb

- **Plan:** Caspian crafts a free Bouncy Bomb (7 damage) every turn; Tombstone and Forgeborne Chests.
- **Result:** Exactly 50%. Free bombs are strong but cost 3 Essence each to play, and armor blocks them.
- **Going first / second:** 57.2% / 42.7%. **Games:** 37.3 turns on average (wins 33, losses 40). **Beats** 17 of 39 decks.
- **Best matchups:** Petra's Ascension 87.5%, Spore Storm 77.5%, Enchanted Ward 76.2%
- **Worst matchups:** Ymir's Winter 12.5%, Cody Control 15.0%, Rock Bottom 22.5%
- **Tuning changed:** +1 Tombstone, -1 Plague Knight
- **Final list (40):** 13x Essence, 4x Bouncy Bomb, 1x Vial of Crows, 2x Forgeborne Chest, 1x Tombstone, 2x Rayman, 2x Breaker Shang, 1x Plague Knight, 4x Caspian, 2x Raymesis, 2x Darkheart Axe, 4x Sleight of Hand, 2x Rippers

### 23. Plague Alchemy

**49.3% · B tier · Magic** · key cards: Plague Knight

- **Plan:** Plague Knight crafts Vials of Crows and random battle cards every turn; Chests; Gauntlets legends.
- **Result:** Middling. Lots of cards, but random battle cards are often weak. Long games (40 turns).
- **Going first / second:** 55.4% / 43.1%. **Games:** 40.3 turns on average (wins 39, losses 38). **Beats** 19 of 39 decks.
- **Best matchups:** Petra's Ascension 92.5%, Witching Hour 82.5%, Bubble Tide 77.5%
- **Worst matchups:** Rock Bottom 7.5%, Bifrost Titans 12.5%, Ymir's Winter 21.2%
- **Tuning changed:** +1 Wu Shang, +1 Nightmare Claws, -1 Rayman, -1 Caspian
- **Final list (40):** 14x Essence, 2x Bouncy Bomb, 4x Chest, 1x Adrenaline, 1x Rayman, 3x Wu Shang, 2x Breaker Shang, 4x Plague Knight, 2x Caspian, 3x Sleight of Hand, 2x Rippers, 1x Infinite & Absolute, 1x Nightmare Claws

### 24. Double Tap

**48.6% · B tier · Shadow** · key cards: Hellshot Hattori, Adrenaline

- **Plan:** Hellshot Hattori's Double Shot (+5 with 2 Blasters), then Adrenaline to fire it again.
- **Result:** Average (48.6%). Very fast wins (19 turns) when it draws the combo, but Hellshot has 6 HP and dies first.
- **Going first / second:** 55.3% / 41.9%. **Games:** 24.6 turns on average (wins 19, losses 29). **Beats** 16 of 39 decks.
- **Best matchups:** Petra's Ascension 85.0%, Stampede Chest 80.0%, Enchanted Ward 78.8%
- **Worst matchups:** Phantom Legion 17.5%, Silent Commander 17.5%, Snowball Fight 20.0%
- **Tuning changed:** +1 Cursed Kunai, -1 Heatblast
- **Final list (40):** 13x Essence, 2x Bouncy Bomb, 1x Vial of Crows, 2x Xull's Fury, 4x Adrenaline, 1x Cursed Kunai, 1x Heatblast, 2x Astro Commander, 2x Ninja Spirit, 4x Hellshot Hattori, 4x Revolvers, 2x Hardlight Blasters, 2x Shadow Edge

### 25. Stampede Chest

**46.1% · B tier · Wild** · key cards: Wild Chest, The Minotaur

- **Plan:** The Minotaur with Buzz Axes and Wild Chests for more Wild cards.
- **Result:** Below average. Too few threats besides the Minotaur.
- **Going first / second:** 53.6% / 38.7%. **Games:** 28.2 turns on average (wins 29, losses 26). **Beats** 16 of 39 decks.
- **Best matchups:** Enchanted Ward 92.5%, Petra's Ascension 92.5%, Witching Hour 86.2%
- **Worst matchups:** Queen's Court 10.0%, Ymir's Winter 15.0%, Silent Commander 15.0%
- **Tuning changed:** unchanged
- **Final list (40):** 14x Essence, 1x Super Saiyan, 2x Chest, 4x Wild Chest, 2x Adrenaline, 1x A-Oooooo, 4x The Minotaur, 2x Fox Spirit, 2x Dander, 4x Buzz Axe, 2x Smasher, 2x Nightmare Claws

### 26. Wanted Saiyan

**43.6% · C tier · Wild** · key cards: Wanted, Super Saiyan

- **Plan:** Wanted on The Rock (4/20) forces the opponent to attack it; Super Saiyan makes it a threat; Cody Travis answers big hitters.
- **Result:** C. Wanted works, but a wall with 4 ATK doesn't win; Super Saiyan at 6 is slow.
- **Going first / second:** 50.4% / 36.8%. **Games:** 32.2 turns on average (wins 34, losses 28). **Beats** 14 of 39 decks.
- **Best matchups:** Petra's Ascension 97.5%, Enchanted Ward 90.0%, Witching Hour 80.0%
- **Worst matchups:** Frostbite Blades 5.0%, Phantom Legion 10.0%, Silent Commander 13.8%
- **Tuning changed:** +1 Cody Travis, +1 Dander, -1 Essence, -1 Wanted
- **Final list (40):** 14x Essence, 3x Super Saiyan, 3x Cody Travis, 2x Wanted, 3x The Minotaur, 3x Dander, 3x The Rock, 2x Buzz Axe, 3x Chikara, 2x Smasher, 2x Nightmare Claws

### 27. Eclipse Ascendant

**43.6% · C tier · Arctic** · key cards: Full Eclipse

- **Plan:** All Arctic legends (Snowman Kor, Alpine Kaya, Atlantean Ada, Owl Spirit, Snow Stalker) and Water Tribe, then Full Eclipse for +5/+5.
- **Result:** C. Like Sozin's Comet, a 7-cost stage arrives too late. Tuning added Owl Spirit, which helped (+9 points).
- **Going first / second:** 51.2% / 35.9%. **Games:** 32.9 turns on average (wins 31, losses 34). **Beats** 12 of 39 decks.
- **Best matchups:** Snowball Fight 87.5%, Enchanted Ward 82.5%, Armored Glass 72.5%
- **Worst matchups:** Ymir's Winter 6.2%, Rock Bottom 12.5%, Phantom Legion 12.5%
- **Tuning changed:** +1 Sunken Chest, +1 Owl Spirit, -1 Aqua Blasters, -1 Winter Daggers
- **Final list (40):** 15x Essence, 3x Full Eclipse, 2x Water Tribe, 1x Sunken Chest, 2x Snowman Kor, 3x Atlantean Ada, 3x Alpine Kaya, 3x Owl Spirit, 2x Snow Stalker, 1x Aqua Blasters, 1x North Wind, 1x Winter Daggers, 3x Glacier's Grace

### 28. Bubble Tide

**41.8% · C tier · Arctic** · key cards: Bubble, Atlantean Ada

- **Plan:** Bubble stuns the biggest threat, Atlantean Ada sets Atlantis, Water Tribe and Krabby Patty keep the Arctic legends alive, Owl Spirits hit.
- **Result:** C. A stun for one turn isn't enough compared to freeze. Bubble could become a freeze (it's water).
- **Going first / second:** 49.3% / 34.3%. **Games:** 28.3 turns on average (wins 28, losses 28). **Beats** 11 of 39 decks.
- **Best matchups:** Petra's Ascension 85.0%, Snowball Fight 85.0%, Enchanted Ward 70.0%
- **Worst matchups:** Ymir's Winter 15.0%, Bifrost Titans 15.0%, Rock Bottom 17.5%
- **Tuning changed:** +1 Owl Spirit, -1 Essence
- **Final list (40):** 12x Essence, 3x Water Tribe, 3x Krabby Patty, 4x Bubble, 1x Sunken Chest, 4x Atlantean Ada, 4x Owl Spirit, 2x Snow Stalker, 3x Splish Splash, 2x Winter Daggers, 2x Glacier's Grace

### 29. Armored Glass

**40.5% · C tier · Fire** · key cards: Full Armor, Jhala

- **Plan:** Put Full Armor (2 armor) on glass cannons, Jhala (11/1) and Astro Commander (14/3), so they survive two hits, and Wanted so the opponent must hit the armored legend.
- **Result:** Doesn't work. Full Armor at 5 Essence is a whole turn for two blocked hits, and freeze/stun still stop the legend from attacking (Ymir's Winter 15%, Frostbite Blades 18%). Full Armor probably needs to cost 3.
- **Going first / second:** 49.7% / 31.3%. **Games:** 25.4 turns on average (wins 23, losses 26). **Beats** 11 of 39 decks.
- **Best matchups:** Petra's Ascension 92.5%, Enchanted Ward 80.0%, Devourer 67.5%
- **Worst matchups:** Snowball Fight 5.0%, Ymir's Winter 15.0%, Frostbite Blades 17.5%
- **Tuning changed:** +1 Kitsune Hattori, -1 Boiling Point
- **Final list (40):** 14x Essence, 2x Adrenaline, 2x Wanted, 4x Full Armor, 4x Jhala, 3x Astro Commander, 2x Hellshot Hattori, 1x Kitsune Hattori, 1x Boiling Point, 1x Revolvers, 3x Hardlight Blasters, 3x Ancestor's Flame

### 30. Evergrowth

**38.2% · C tier · Nature** · key cards: Fangwild

- **Plan:** Fangwild gives Magic and Nature legends +2 max HP every turn: high-HP legends (Forest Guardian, Yumiko, Enchantress) grow into walls, Yumiko's Hammer Gimp and Arcadia finish.
- **Result:** Too slow. The walls grow but don't hit hard enough; aggressive decks win before Fangwild matters.
- **Going first / second:** 46.1% / 30.3%. **Games:** 39.2 turns on average (wins 39, losses 33). **Beats** 10 of 39 decks.
- **Best matchups:** Petra's Ascension 88.8%, Spirit Garden 73.8%, Enchanted Ward 65.0%
- **Worst matchups:** Scorch Axes 12.5%, Queen's Court 13.8%, Permafrost Lords 15.0%
- **Tuning changed:** +1 Faerie Queen, +1 Amethyst Scythe, -1 Essence, -1 Holy Covenant
- **Final list (40):** 13x Essence, 3x Fangwild, 3x Forest Guardian, 1x Kor, 3x Yumiko, 1x Faerie Queen, 2x Arcadia, 2x Enchantress, 2x Fait, 2x Law of the Land, 2x Vinetouched Greatsword, 3x Primrose Mallet, 3x Amethyst Scythe

### 31. Matrix Breakers

**37.3% · C tier · Cosmic** · key cards: Witch Scarlet, Breaker Shang

- **Plan:** Witch Scarlet and Mastermind set Matrix to cancel the opponent's stage; Breaker Shang crafts Cosmic cards.
- **Result:** Weak. Matrix only answers a stage, and most decks don't rely on one. Breaker Shang at 3 HP dies to everything.
- **Going first / second:** 43.9% / 30.6%. **Games:** 30.9 turns on average (wins 30, losses 30). **Beats** 9 of 39 decks.
- **Best matchups:** Comet Rising 72.5%, Snowball Fight 71.2%, Witching Hour 68.8%
- **Worst matchups:** Ymir's Winter 3.8%, Frostbite Blades 7.5%, Bifrost Titans 10.0%
- **Tuning changed:** +1 Dark Mage, -1 Witch Scarlet
- **Final list (40):** 13x Essence, 2x Cosmic Chest, 2x Artemis, 2x Orion, 4x Breaker Shang, 3x Witch Scarlet, 1x Dark Mage, 2x Mastermind, 2x Infinite & Absolute, 2x Hardlight Hammer, 3x Galaxy Lance, 2x Starry Scythe, 2x Sweet Magi

### 32. Midnight Orbs

**37.2% · C tier · Shadow** · key cards: Death's Hour, Fox Spirit

- **Plan:** Death's Hour sets every legend to 1 HP; Fox Spirit and Yumiko craft free Orbs (1 damage each) to finish them, Wu Shang's Dsig hits all.
- **Result:** C. Death's Hour now costs 7 and the combo needs several pieces. The bot rarely lines them up.
- **Going first / second:** 43.1% / 31.3%. **Games:** 47.9 turns on average (wins 55, losses 40). **Beats** 10 of 39 decks.
- **Best matchups:** Petra's Ascension 90.0%, Spirit Garden 72.5%, Armored Glass 62.5%
- **Worst matchups:** Permafrost Lords 10.0%, Rock Bottom 10.0%, Bifrost Titans 10.0%
- **Tuning changed:** +1 Snowman Kor, +1 Owl Spirit, -1 Essence, -1 Primrose Mallet
- **Final list (40):** 14x Essence, 1x Snowball, 4x Orb, 3x Death's Hour, 2x Yumiko, 2x Wu Shang, 4x Fox Spirit, 2x The Rock, 1x Snowman Kor, 1x Owl Spirit, 2x Infinite & Absolute, 1x Primrose Mallet, 3x Chikara

### 33. Snowball Fight

**36.4% · C tier · Arctic** · key cards: Alpine Kaya, Snowball

- **Plan:** Alpine Kaya crafts Snowballs (3 damage) every turn; Atlantis for chip damage; Water Tribe. Tuning added Snow Stalker and Owl Spirit.
- **Result:** C. Snowballs are slow damage. It beats Armored Glass 95% but loses almost every game to the other Arctic decks.
- **Going first / second:** 39.1% / 33.8%. **Games:** 49.6 turns on average (wins 63, losses 38). **Beats** 13 of 39 decks.
- **Best matchups:** Armored Glass 95.0%, Petra's Ascension 87.5%, Spirit Garden 80.0%
- **Worst matchups:** Ymir's Winter 0.0%, Owl Parliament 1.2%, Devourer 2.5%
- **Tuning changed:** +1 Owl Spirit, +1 Snow Stalker, -1 North Wind, -1 Glacier's Grace
- **Final list (40):** 14x Essence, 3x Atlantis, 4x Snowball, 2x Water Tribe, 1x Krabby Patty, 2x Snowman Kor, 3x Atlantean Ada, 4x Alpine Kaya, 1x Owl Spirit, 1x Snow Stalker, 2x Aqua Blasters, 1x North Wind, 2x Glacier's Grace

### 34. Comet Rising

**35.9% · C tier · Fire** · key cards: Sozin's Comet, Fury Shang

- **Plan:** Go wide with cheap Fire legends (Hothead Jiro, Seven, Jhala), grow them with Fury Shang and Fire Nation, then land Sozin's Comet for +5/+5 on the whole board.
- **Result:** The Comet costs 7 and arrives after the board is decided; the cheap Fire legends are too small on their own. Only beats 4 decks. Sozin's Comet needs a lower cost (5) to make this work.
- **Going first / second:** 42.7% / 29.0%. **Games:** 28.1 turns on average (wins 26, losses 29). **Beats** 4 of 39 decks.
- **Best matchups:** Enchanted Ward 75.0%, Petra's Ascension 72.5%, Ember Storm 57.5%
- **Worst matchups:** Ymir's Winter 13.8%, Frostbite Blades 15.0%, Owl Parliament 20.0%
- **Tuning changed:** +1 The Workshop, -1 Essence
- **Final list (40):** 13x Essence, 1x The Workshop, 3x Sozin's Comet, 2x Fire Nation, 2x Heatblast, 3x Jhala, 3x Hothead Jiro, 4x Fury Shang, 2x Seven, 1x Hot Lava, 1x Searing Blade, 2x Magma Spear, 3x Ancestor's Flame

### 35. Ember Storm

**33.6% · C tier · Fire** · key cards: The Firehawk, Deathcap

- **Plan:** Deathcap's Storm hits every enemy legend; with The Firehawk every one of those hits also burns. Tuning added Leaves From the Vine: nobody can deal damage, but burn keeps ticking.
- **Result:** Bottom tier and the most draws (84): Leaves From the Vine makes games stall to the turn limit. The Storm needs 3 Orbs and burns them, so it rarely fires twice.
- **Going first / second:** 35.5% / 31.7%. **Games:** 43.0 turns on average (wins 37, losses 36). **Beats** 6 of 39 decks.
- **Best matchups:** Petra's Ascension 81.2%, Spirit Garden 67.5%, Evergrowth 62.5%
- **Worst matchups:** Owl Parliament 7.5%, Permafrost Lords 13.8%, Cody Control 13.8%
- **Tuning changed:** +1 Leaves From the Vine, +1 Mastermind, -1 Essence, -1 The Firehawk
- **Final list (40):** 13x Essence, 1x Leaves From the Vine, 2x Bouncy Bomb, 2x Chest, 3x Deathcap, 2x Molten Kor, 2x Dark Mage, 2x Fait, 1x Mastermind, 2x Remnant of Fate, 3x Sacred Relic, 3x The Firehawk, 2x Searing Blade, 2x Piercing Regret

### 36. Spore Storm

**33.6% · C tier · Nature** · key cards: Deathcap, Sacred Relic

- **Plan:** Deathcap's Storm with Nature Orbs (Sacred Relic) for the elemental bonus, Faerie Queen and Fait for card flow.
- **Result:** Bottom tier. Deathcap has 5 HP and dies before it has 3 Orbs. Tuning even cut a Deathcap.
- **Going first / second:** 39.4% / 27.8%. **Games:** 28.8 turns on average (wins 27, losses 28). **Beats** 5 of 39 decks.
- **Best matchups:** Petra's Ascension 80.0%, Witching Hour 62.5%, Enchanted Ward 62.5%
- **Worst matchups:** Lance Constellation 10.0%, Knuckle Grove 10.0%, Phantom Legion 12.5%
- **Tuning changed:** +1 Witch Party, +1 Shattering Star, -1 Deathcap, -1 Remnant of Fate
- **Final list (40):** 14x Essence, 1x Chest, 1x Witch Party, 2x Adrenaline, 2x Briar Rose, 3x Deathcap, 2x Yumiko, 2x Faerie Queen, 2x Fait, 1x Remnant of Fate, 4x Sacred Relic, 2x Scrying Glass, 3x Piercing Regret, 1x Shattering Star

### 37. Witching Hour

**31.0% · C tier · Magic** · key cards: Witch Party, Fait

- **Plan:** Witch Party crafts Fait, Witch Scarlet, an Amethyst Scythe and a Galaxy Lance; Fait draws three; Chests and Promotion I.
- **Result:** Bottom tier. Witch Party costs 6 for four small cards. Card advantage without damage.
- **Going first / second:** 36.3% / 25.6%. **Games:** 39.1 turns on average (wins 39, losses 35). **Beats** 6 of 39 decks.
- **Best matchups:** Bubble Tide 80.0%, Snowball Fight 72.5%, Ember Storm 71.2%
- **Worst matchups:** Cody Control 6.2%, Bifrost Titans 7.5%, Shadow Summit 8.8%
- **Tuning changed:** unchanged
- **Final list (40):** 15x Essence, 3x Chest, 2x <3, 4x Witch Party, 1x Promotion I, 2x Breaker Shang, 2x Witch Scarlet, 1x Enchantress, 2x Plague Knight, 3x Fait, 2x Remnant of Fate, 3x Amethyst Scythe

### 38. Spirit Garden

**30.1% · C tier · Nature** · key cards: Art Class

- **Plan:** Art Class crafts two random 2-cost-or-less legends; many cheap legends and Chests for a wide board.
- **Result:** Doesn't work: random 1-2 cost legends are too small. Tuning kept adding big legends (Ulgrim, Aurora Brynn), a sign the plan itself is the problem.
- **Going first / second:** 34.1% / 26.1%. **Games:** 42.5 turns on average (wins 44, losses 38). **Beats** 5 of 39 decks.
- **Best matchups:** Armored Glass 82.5%, Double Tap 66.2%, Petra's Ascension 63.7%
- **Worst matchups:** Bifrost Titans 8.8%, Rock Bottom 10.0%, Phantom Legion 10.0%
- **Tuning changed:** +1 Ulgrim, +1 Aurora Brynn, -1 Art Class, -1 Shadow Edge
- **Final list (40):** 13x Essence, 3x Chest, 3x Art Class, 3x Forest Spirit, 1x Ulgrim, 1x Hothead Jiro, 1x Seven, 1x Aurora Brynn, 2x Breaker Shang, 2x Caspian, 2x Ninja Spirit, 2x Fox Spirit, 2x Sakura Strike, 2x Rippers, 1x Sweet Magi, 1x Shadow Edge

### 39. Enchanted Ward

**20.7% · C tier · Magic** · key cards: Enchantress

- **Plan:** Enchantress buffs your legends and curses theirs; Promotion I and II for a huge life total; walls and Dark Mage.
- **Result:** Second to last. Enchantress has 0 ATK and every spell burns a weapon. Promotion II at 8 is too slow.
- **Going first / second:** 23.7% / 17.7%. **Games:** 47.7 turns on average (wins 49, losses 40). **Beats** 2 of 39 decks.
- **Best matchups:** Witching Hour 60.0%, Spirit Garden 51.2%, Ember Storm 48.8%
- **Worst matchups:** Permafrost Lords 0.0%, Cody Control 0.0%, Frostbite Blades 2.5%
- **Tuning changed:** +1 Witch Party, +1 Cursed Kunai, -1 Essence, -1 Necro Aura
- **Final list (40):** 14x Essence, 1x Vial of Crows, 1x Witch Party, 2x Promotion I, 2x Promotion II, 1x Cursed Kunai, 2x Forest Guardian, 4x Enchantress, 2x Dark Mage, 2x Plague Knight, 2x The Rock, 1x Chikara, 2x Remnant of Fate, 3x Amethyst Scythe, 1x Necro Aura

### 40. Petra's Ascension

**12.6% · C tier · Shadow** · key cards: Final Form Petra, Afterlife

- **Plan:** Ramp with 17 Essence to Final Form Petra (18/25, when eliminated: eliminates every legend), Afterlife to bring her back, Promotion I to survive.
- **Result:** Last. At 10 Essence Petra comes too late against every deck, and the bot doesn't use the when-eliminated wipe well. Beats only Enchanted Ward.
- **Going first / second:** 16.1% / 9.0%. **Games:** 32.1 turns on average (wins 43, losses 29). **Beats** 1 of 39 decks.
- **Best matchups:** Enchanted Ward 63.7%, Spirit Garden 36.2%, Matrix Breakers 32.5%
- **Worst matchups:** Frostbite Blades 0.0%, Shadow Summit 0.0%, Cody Control 2.5%
- **Tuning changed:** +1 Ninja Spirit, +1 Axe of Regrowth, -1 Essence, -1 Caspian
- **Final list (40):** 16x Essence, 2x Vial of Crows, 2x Promotion I, 2x Afterlife, 2x Kor, 2x Dark Mage, 1x Caspian, 2x Raymesis, 1x Ninja Spirit, 3x Final Form Petra, 1x Axe of Regrowth, 2x Sleight of Hand, 2x Remnant of Fate, 2x Necro Aura

## Caveats

- **Light tuning.** Two passes of 16 swaps per deck is far from a full search; the bottom decks especially are probably not at their best. Tuning was done with the Normal bot and the final ranking with Hard, so some swaps may fit Normal's play better.
- **The bot plays combos worse than a person.** Death's Hour + Orbs, Final Form Petra's wipe and Wanted are probably stronger in a human's hands.
- **This field is only these 40 decks.** A deck's win rate depends on who it plays; against the shipped decks the order could differ.


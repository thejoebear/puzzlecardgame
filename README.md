# Celestial Solitaire

**Mobile Unity solitaire with category stacking, spendable abilities, and a collectible knowledge atlas.**

> Solo Unity project. Designed and built for landscape iOS (iPhone + iPad), with safe-area layout and touch-first card play.

**Status:** In development · Landscape mobile · Unity 6 (URP) · Planned iOS release  
**Designer / builder:** [Joseph Abraham](https://github.com/thejoebear) · YouTube: [@thebearjoe5304](https://www.youtube.com/@thebearjoe5304)

---

## Pitch

Celestial Solitaire keeps the familiar stock, waste, tableau, and foundation layout, then changes the stacking rule. Cards group by **category** (topic), not by alternating colour and descending rank. Foundations lock to a category once started; tableaus stay grouped by matching category.

On top of that core, levels add **mystery cards**, **anomalies**, and three spendable abilities paid with **Astral Coins**. Clearing levels unlocks the next node on the **Grand Orrery** saga map, awards stars by move efficiency, and feeds discoveries into the **Eternal Atlas** journal.

---

## What I designed and built

Solo project: systems design, content design, Unity implementation, and UI.

| Area | What shipped |
| --- | --- |
| Core rules | Category-based tableau and foundation stacking; movable same-category stacks; empty tableaus accept any card |
| Abilities | Astral Sight, Gravitational Pull, and Nebula, each spent from Astral Coins (refunded if the ability does nothing useful) |
| Puzzle modifiers | Mystery cards, anomalies (e.g. Supernova on foundation play), tableau capacity, locked foundation slots |
| Levels | Scriptable level data: categories + fact packs, star move thresholds, ability charge seeds, win constellation shape |
| Grand Orrery | Map-based level select with unlock progression and optional branch / nebula nodes |
| Daily challenge | Date-seeded level: random categories, optional Void (no foundations), mystery chance, capacity, locked slots |
| Eternal Atlas | Collectible facts discovered during play, persisted as a journal |
| Economy | Astral Coins earned and spent across runs (abilities cost coins; shop hooks exist for permanent unlocks) |
| Mobile shell | Landscape, safe-area controller, touch drag, battery-saver frame-rate toggle in settings plan |

---

## Design pillars

1. **Same board, new grammar.** Category stacking makes solitaire feel like sorting knowledge, not only suit order.
2. **Abilities as decisions, not spam.** Coin cost plus refunds on failed uses keep power-ups intentional.
3. **Levels are puzzles, not clones.** Mystery cards, anomalies, capacity, and locked foundations remix the same rules.
4. **Progress that teaches.** Stars, saga unlocks, and Atlas facts reward clean clears and curiosity.
5. **Built for the phone.** Landscape iOS, safe areas, and touch drag are first-class, not an afterthought.

---

## Core rules

- **Foundations:** Ace (rank 1) starts a pile; further cards must match that foundation's category (order within the category is free).
- **Tableaus:** Empty piles accept any card. Occupied piles accept the same category. Same-category stacks drag as one.
- **Nebula override:** While Nebula is active, category checks bend so mixed stacks can move for a short move window.

Win by clearing the deal into foundations under the level's slot and lock rules. Stars come from finishing under the level's three-star / two-star move thresholds.

---

## Abilities (Astral Coins)

Default spend is **5 Astral Coins** per use (`AbilitySystem.chargeCost`). Failed casts refund.

| Ability | What it does |
| --- | --- |
| **Astral Sight** | Reveals mystery cards still face-down / masked on the board |
| **Gravitational Pull** | Auto-moves every currently legal top card from waste and tableaus into foundations, looping until nothing else fits |
| **Nebula** | For a short move count (default 5), stacking and drag rules ignore category so you can reorganize freely |

---

## Meta layer

- **Grand Orrery:** Level map progression; completing a level unlocks the next index and stores best star counts.
- **Daily Challenge:** One seeded puzzle per calendar day, including a rare **Void** variant with zero foundation slots.
- **Eternal Atlas:** Facts from fact packs are discovered in play and kept in a persistent journal UI.
- **Astral Coins:** Shared currency for abilities (and shop spend hooks).

---

## Role fit

Useful for recruiters looking for someone who can **own a casual puzzle loop end-to-end**: rule variants, ability economy, level modifiers, saga map progression, collection meta, and shipping that design in Unity C# for mobile.

---

## Links

- YouTube shorts / gameplay: [youtube.com/@thebearjoe5304](https://www.youtube.com/@thebearjoe5304)
- Other public Unity work: [Goblin Horde (portfolio showcase)](https://github.com/thejoebear/Goblinhordeportfolio)

---

*Questions about the design? Open an issue on this repo or reach me via LinkedIn / the contact on my applications.*

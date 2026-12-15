# Celestial Solitaire

**Mobile Unity solitaire with category stacking, spendable abilities, and a collectible knowledge atlas.**

> Solo Unity project. Designed and built for landscape iOS (iPhone + iPad), with safe-area layout and touch-first card play.

**Status:** In development · Landscape mobile · Unity 6 (URP) · Planned iOS release  
**Designer / builder:** [Joseph Abraham](https://github.com/thejoebear) · YouTube: [@thebearjoe5304](https://www.youtube.com/@thebearjoe5304)

---

## Pitch

Celestial Solitaire keeps the familiar Klondike layout (stock, waste, seven tableaus, foundations), then changes the stacking rule. Cards group by **category** (Science, History, Mythology, and more), not by alternating colour and descending rank. Clearing a category collects its trivia into the **Eternal Atlas** journal.

Levels remix the same rules with mystery cards, foundation locks, column caps, and a boss-gated constellation map. Abilities cost **Astral Coins** earned from wins, never real money.

---

## What I designed and built

Solo project: systems design, content design, Unity implementation, and UI.

| Area | What shipped |
| --- | --- |
| Core rules | Category-based tableau and foundation stacking; same-category drag stacks; empty tableaus accept any card |
| Solvable deals | Every deal is shuffled until `SolitaireSolver` finds a solvable layout (up to 5,000 tries) |
| Abilities | Astral Sight (3), Gravitational Pull (5), and Nebula (8) Astral Coins — failed casts refund |
| Mystery cards | Face-up cards with identity hidden until revealed (used in campaign levels and daily) |
| Saga map | Constellation pages of 10 nodes (ring + centre boss); beat the boss to open the next page |
| Campaign | 15 authored levels with a modifier spiral (mystery, locks, column caps, anomalies) across two constellation pages |
| Daily challenge | Date-seeded puzzle for everyone that day; optional Void variant with zero foundations |
| Eternal Atlas | 9 categories × 13 titled facts = **117** collectible leaves; sidebar progress + constellation restore |
| Economy | Astral Coins: +1 per category clear, 5 per star, +5 first clear, +10 bosses; spent on abilities |
| Mobile shell | Landscape, safe-area controller, touch drag, undo, hints, battery-saver frame-rate toggle |

---

## Design pillars

1. **Same board, new grammar.** Category stacking makes solitaire feel like sorting knowledge, not only suit order.
2. **Abilities as decisions, not spam.** Coin cost plus refunds on failed uses keep power-ups intentional.
3. **Levels are puzzles, not clones.** Mystery cards, capacity, and locked foundations remix the same rules.
4. **Progress that teaches.** Stars, constellation unlocks, and Atlas facts reward clean clears and curiosity.
5. **Built for the phone.** Landscape iOS, safe areas, and touch drag are first-class, not an afterthought.

---

## Core rules

- **Layout:** seven tableau columns dealt 1–7, plus stock, waste, and 1–4 foundation slots per level.
- **Foundations:** rank 1 (Ace) starts a pile and claims its category; further cards of that category may land in any order.
- **Tableaus:** empty piles accept any card; occupied piles need the same category. Same-category stacks drag as one.
- **Clearing:** a full category set clears from a foundation or as a single-category run at the bottom of a tableau, unlocks the next locked foundation if any, and discovers those cards' facts.
- **Win / loss:** win when every card is cleared; game over when stock and waste are empty and no useful move remains.
- **Nebula override:** while Nebula is active, category checks bend for a short move window so you can reorganize freely; those moves do not add to the move counter.

Stars: 3 / 2 / 1 from finishing under the level's three-star and two-star move thresholds.

---

## Abilities (Astral Coins)

Costs are tiered so info stays cheap and Nebula stays a deliberate spend. Failed casts refund. Hold an ability button to read its cost and effect.

| Ability | Cost | What it does |
| --- | --- | --- |
| **Astral Sight** | 3 | Reveals every mystery card still hidden on the board |
| **Gravitational Pull** | 5 | Auto-moves every currently legal top card from waste and tableaus into foundations, looping until nothing else fits |
| **Nebula** | 8 | For 5 card reorganizations, stacking/drag ignore category and skip the move counter (Pull auto-sorts keep the window; stock draws keep the window but still cost a star-move) |

New saves start with **5** Astral Coins. Clearing a category mid-hand pays **+1** (once per category per deal) and celebrates when that drip unlocks Sight / Pull / Nebula. First clears pay **5 per star** (+5 first-clear, +10 bosses). Revisits pay only newly earned star tiers (or +2 consolation). The move HUD shows live coin stake (including first-clear/boss) and warns two moves and one move before a star tier slips. Casts and refunds cite wallet; near-miss tips tease the next ability when you're 1–2 coins short. Nebula free stacks pause the star counter (stock/recycle still cost a star-move). Game-over after spending can top you up to Sight cost for the retry.

---

## Meta layer

- **Constellation saga map:** pages of 10 levels (9 around a centre boss). Named pages in code include The Silver Veil, Glow of the Ancients, The Celestial Forge, Obsidian Expanse, and Nebula's Whisper. Beat the boss to open the next page.
- **Campaign levels:** 15 ScriptableObject levels with per-level star targets and modifiers.
- **Daily Challenge:** seeded from the calendar date. 2–4 random categories, scaled star targets, optional mystery cards / column caps / locked slots, and a 15% chance of **The Void** (zero foundation slots; clear only in the tableau).
- **Eternal Atlas:** 117 titled trivia leaves across nine categories. Sealed leaves stay dim until a category clears; sidebar shows per-constellation progress, and a full restore gilds the topic.
- **Astral Coins:** in-game currency only. Earned from stars; spent on abilities.

---

## Role fit

Useful for recruiters looking for someone who can **own a casual puzzle loop end-to-end**: rule variants, ability economy, solvable deal generation, saga map progression, collection meta, and shipping that design in Unity C# for mobile.

---

## Links

- YouTube shorts / gameplay: [youtube.com/@thebearjoe5304](https://www.youtube.com/@thebearjoe5304)
- Other public Unity work: [Goblin Horde (portfolio showcase)](https://github.com/thejoebear/Goblinhordeportfolio)

---

*Questions about the design? Open an issue on this repo or reach me via LinkedIn / the contact on my applications.*

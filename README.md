# Lusong: A 3D Survival Adventure Game on Marine Conservation and Awareness

> *"Sail with conscience, fisher."*

**Lusong** is a 3D survival adventure game set in the Philippine seas, developed as a capstone project. Players take on the role of a local fisherman navigating a living, breathing ocean ecosystem where every decision — every fish caught, every piece of trash collected, every tool selected — ripples outward into the world around them. The ocean watches. The ocean remembers.

---

## Table of Contents

1. [Overview and Vision](#overview-and-vision)
2. [The Setting: Lusong's World](#the-setting-lusongs-world)
3. [Core Gameplay Loop](#core-gameplay-loop)
4. [The Karma System](#the-karma-system)
5. [The Pollution System](#the-pollution-system)
6. [The Bakunawa: Nature's Reckoning](#the-bakunawa-natures-reckoning)
7. [Fishing Mechanics and Tools](#fishing-mechanics-and-tools)
8. [The Economy and Selling System](#the-economy-and-selling-system)
9. [NPCs and Their Roles](#npcs-and-their-roles)
10. [Quests and Story Progression](#quests-and-story-progression)
11. [Achievements](#achievements)
12. [The Survival System (Night Creatures)](#the-survival-system-night-creatures)
13. [Philippine Laws Referenced In-Game](#philippine-laws-referenced-in-game)
14. [Environmental Issues Addressed](#environmental-issues-addressed)
15. [Indigenous Fishing Methods](#indigenous-fishing-methods)
16. [Educational Philosophy](#educational-philosophy)
17. [Technical Architecture](#technical-architecture)
18. [Save System](#save-system)
19. [Audio and Atmosphere](#audio-and-atmosphere)

---

## Overview and Vision

Lusong is not just a fishing game. It is a systems-driven moral mirror — a game where the Philippine sea responds directly and meaningfully to how the player treats it. At its core, Lusong asks a simple but weighty question: *What kind of fisher do you want to be?*

The game was designed to address four real and urgent problems in the Philippine marine ecosystem:

- **Overfishing** — the depletion of fish populations through unsustainable harvesting
- **Marine pollution** — plastic, oil spills, and waste choking coastal waters
- **Illegal fishing** — the use of dynamite, cyanide, and banned gear that destroys entire reef ecosystems
- **Loss of indigenous knowledge** — the fading of traditional Filipino fishing methods like *bubo* and *bungsod* that are sustainable by design

These are not abstract problems given to the player as statistics. They are *mechanized* — woven into every system of the game so the player feels them, causes them, and (ideally) chooses to reverse them.

---

## The Setting: Lusong's World

The world of Lusong is an archipelago of Filipino islands, each with its own fishing grounds, NPCs, music, and character. The game takes place across a living day-night cycle — real in-game time passes, the sun rises and sets, fishing spots shift from day fish to night fish, pollution clouds the water, and the mood of the world changes with the tides.

Islands are home to:
- **Fishmongers** (both ethical and unethical)
- **The Mayor** — to whom the player owes a debt
- **The Researcher** — who studies the ocean's degradation
- **Andeng** — a traditional, ethical fisherwoman
- **Kulas (Mang Kulas)** — a shady buyer who pays top peso for illegal or undersized catches
- **Kyla** — an NGO representative managing ocean cleanup
- **Jopay, Carding** — community members with their own stories
- **Apo Daluyong** — a wise elder who carries the memory of the sea

Each island has an NPC hub. Players dock, interact, sell, buy gear, donate, and progress through story beats — before sailing back out into the open water.

---

## Core Gameplay Loop

The game runs on a **dual-currency loop**: ecological and economic.

Every day the player:

1. **Sails** the open ocean on their fishing boat
2. **Encounters** fishing spots, trash spots, and oil spill zones
3. **Fishes** using minigames — a skill-based reel mechanic with a spinning ring, green zones, and a progress bar
4. **Decides** what to keep and what to release (fish, trash, oil)
5. **Manages inventory** using a DREDGE-style grid system — items have shapes, and only fit in certain orientations
6. **Docks** at islands to sell, repair, buy gear, and talk to NPCs
7. **Survives the night** — at high karma levels, sea creatures emerge and attack the boat

The day-night cycle runs in real time (900 seconds by default). Morning and evening trigger fishing spot refreshes. Night brings danger and different fish species.

**The tension**: Earning money requires fishing, but irresponsible fishing degrades the world. Pollution rises each day. Fish stocks deplete. The player must choose between profit now and survival later.

---

## The Karma System

Karma in Lusong is not a metaphor. It is a **numerical value (0–100)** that tracks the cumulative weight of the player's choices against the sea. It is a second life-bar — not for the player, but for the player's soul as a fisher.

### What Raises Karma (Bad)

| Action | Karma Increase |
|--------|---------------|
| Using dynamite fishing | +high |
| Using cyanide fishing | +high |
| Using illegal lambat (net) | +high |
| Selling juvenile fish to Mang Kulas | +2 |
| Selling endangered fish | +5 |
| Selling mutant fish to bad fishmonger | +2 |
| Selling juvenile fish (any bad buyer) | +2 |
| Throwing oil back into the water | +1 (pollution) |
| Exhausting a fishing spot | +1 karma per depleted spot |

### What Lowers Karma (Good)

| Action | Karma Decrease |
|--------|---------------|
| Releasing juvenile fish | -2 |
| Using legal lambat | -5 |
| Fishing sustainably (spots left with fish at day's end) | -0.5 per remaining spot |
| Donating night fish to Apo Daluyong | (quest progression) |
| Collecting trash and selling to NGO | (reduces pollution, unlocks karma meter) |

### Karma Thresholds and Consequences

Karma affects the game world in concrete ways:

- **Karma 0–30 (Good Fisher)**: Fishing spots are abundant (7–10 opportunities per spot). Night is peaceful.
- **Karma 30–80 (Neutral)**: Spots have medium stock (4–6). Night creatures *observe* the boat from a distance.
- **Karma 80–100 (Bad Fisher)**: Spots are nearly empty (1–3). Night creatures *attack*. The Bakunawa stirs.

The **Karma Meter UI** is not available at the start of the game. It must be *unlocked* — earned by completing Apo Daluyong's quest, a narrative beat about listening to the old ways. Until then, the player may not even know their karma score.

### The Karma Check at Dawn

Thirty minutes before each morning refresh (4:30 AM in-game), the game checks how many fishing spots were left untouched — fish still swimming, ecosystem still intact. For each one, the player's karma is *decreased* (rewarded). This mechanic is invisible to the player without careful observation, but it has real impact.

---

## The Pollution System

Pollution is the ocean's health bar. It starts at 60% at the beginning of a new game and increases by 10 points every in-game day. The player must actively fight it or the sea will die.

### Pollution Scale

| Level | Effect |
|-------|--------|
| 0% | Maximum fish spots (5), no trash or oil spots |
| 1–50% | Moderate fish spots (4), low trash/oil (1–3 per spot) |
| 50–80% | Reduced fish spots (3), medium trash/oil (4–6) |
| 90–100% | Minimum fish spots (1), maximum trash/oil (7–10), Bakunawa awakens |

### What Increases Pollution

- **Each passing day** (+10 per day, automatic — the world degrades with time whether the player acts or not)
- **Engines** — some boat engines pollute passively per hour of use
- **Throwing oil back into the water** (+1 per oil item thrown)
- **Player inaction** — pollution is the default state of entropy

### What Reduces Pollution

- **Collecting trash** from trash spots (-1 per item collected and kept)
- **Collecting oil** from oil spill zones (-1 per item collected and kept)
- **Selling trash/oil to the NGO** (activates additional pollution reduction)

### The Pollution Meter

Like the Karma Meter, the Pollution Meter is **locked at the start**. It is unlocked by completing the Researcher's quest (*Echoes in the Deep*), which requires donating 10 mutant fish to the researcher for scientific study. Only then does the player gain visible, real-time feedback on how the ocean is doing.

Before that unlock, the player must infer pollution from environmental cues — more trash in the water, murkier fog, fewer fish. The world shows its health if you know how to read it.

### Mutant Fish

At high pollution levels, the chance of catching **mutant fish** rises dramatically:

| Pollution Level | Mutant Chance |
|----------------|--------------|
| < 10% | 5% |
| 10–33% | 15% |
| 33–80% | 25% |
| 80–100% | 25% |

Mutant fish are FishData variants of normal species — discolored, deformed, scientifically alarming. They can be sold to Mang Kulas for high prices, or donated to the Researcher for quest progression. Their existence in your inventory is a visible symptom of what you've allowed the ocean to become.

---

## The Bakunawa: Nature's Reckoning

The **Bakunawa** is a mythological Filipino sea serpent — a *naga* of Philippine folklore that devours the moon. In Lusong, the Bakunawa is the ocean's ultimate response to unchecked pollution and exploitation.

### Pollution Thresholds

The Bakunawa appears in cinematic sequences tied to specific pollution levels:

- **70% Pollution**: The Bakunawa rises for the first time. The screen darkens. A warning: *"The sea grows heavy with your neglect."* The serpent quest begins — *When the Serpent Wakes*.
- **90% Pollution**: A final warning. *"This is your last warning. Cleanse the water… or be swallowed."*
- **100% Pollution**: The Bakunawa attacks. The player's save is **deleted**. The ocean is dead. Game over — not a soft reset, but a permanent consequence. The slot is gone.

This is not a hidden mechanic. The game tells you the Bakunawa exists. The player chooses whether to take it seriously.

### The Serpent Quest

The quest *When the Serpent Wakes* tracks the player's progress toward reducing pollution below 15% for 3 consecutive days. If accomplished, the quest advances — evidence that the ocean can recover, that the serpent can be calmed. This quest feeds directly into the **Pollution Achievement**, which triggers a cinematic ending sequence and auto-saves before returning to the main menu.

---

## Fishing Mechanics and Tools

### The Reel Minigame

Fishing is active, not passive. When at a fishing spot and the survey button is pressed, the player enters the fishing UI:

- A **ring** spins with green arc zones
- An **arrow** rotates counter-clockwise at variable speed
- A **progress bar** (moving dot) fills passively but also by skill
- Pressing the **Reel button** when the arrow lands in a green zone gives a **+30% boost**; missing gives **-15%**
- At 100% progress, a catch is revealed — fish, trash, or nothing

The reel mechanic rewards attention and timing. The green zones are randomized each round. Higher difficulty moments come from faster arrow speeds.

### Inventory: The Grid System

Caught items are placed into a **DREDGE-style grid inventory** on the boat. Each fish has a unique shape (defined by a grid of 1s and 0s in the FishData ScriptableObject). Some fish are 1x1. Others are L-shaped, 2x1, or larger.

Players must **rotate and place** items to fit them into the grid. A full inventory means no more catching — you must sail to an island to sell before continuing.

This system creates **genuine scarcity and spatial decision-making**. Do you keep the big but awkward fish, or release it to save room for three smaller ones? Do you keep the trash (reducing pollution) even though it takes inventory space?

### Fishing Spots

Fishing spots are populated at morning (5 AM) and evening (7 PM) refreshes. Each island has up to 5 fishing spot nodes, but how many activate depends on pollution level. At 0% pollution, all 5 spawn. At 95–100%, only 1 remains.

Each spot has a stock of opportunities (how many times you can fish it). Depleting a spot raises your karma. Leaving spots partially fished rewards you.

Spots can contain:
- **Normal fish** (weighted by rarity values)
- **Mutant fish** (pollution-dependent chance)
- **Trash** (pollution-dependent chance, replaces a catch)
- **Endangered species** (1% chance per island per refresh, once every 7 days)

### Trash and Oil Spots

Trash spots and oil spill zones follow the same minigame structure. They appear more frequently as pollution rises. Each collected item can be:
- **Kept** (placed in inventory, reduces pollution)
- **Thrown back** (triggers a warning notification for littering, increases pollution)

The game tracks this decision and shows a notification reminding the player about **Republic Act No. 9003** (the Ecological Solid Waste Management Act).

---

## The Economy and Selling System

Money in Lusong is called **PHP (Philippine Peso)**. Three types of buyers exist, each with different ethics:

### Andeng's Stall (Good Fishmonger)

Andeng buys clean, legal, adult fish at fair prices. She rejects:
- Juvenile fish (illegal)
- Endangered species
- Trash

Selling mutant fish to Andeng gives half-price. She is the ethical anchor of the economy — honest, fair, and vocal about sustainable fishing.

### Mang Kulas (Bad Fishmonger)

Kulas pays premium prices for everything Andeng won't touch:
- **Juvenile fish**: 2/3 base price (still more than legal elsewhere), karma +2
- **Mutant fish**: 2x base price, karma +2
- **Endangered fish**: Full price, karma +5

Dealing with Kulas is tempting — more money, no questions asked. But each transaction increases karma, and the ocean gets worse. Kulas represents the real-world problem of black markets enabling illegal fishing.

### The NGO / Kyla's Office

The NGO buys only **trash and oil** — items no one else will touch. Selling here:
- Reduces pollution (ecological currency)
- Tracks achievement progress
- Is the only way to monetize cleanup work

The NGO shop must be **unlocked** through quest progression (Kyla's quest: *Reef of Broken Glass*), reinforcing that access to sustainable systems is earned through relationship and trust.

### Price Evaluation Logic

The `ShopSellService` evaluates every item against the shop type and returns:
- Whether the item is allowed
- The unit price
- Karma delta
- Pollution delta
- A dialogue key for the NPC's reaction

This evaluation is transparent and consistent — no random variance in price. The market is predictable, which means the player can make informed decisions.

---

## NPCs and Their Roles

Each NPC has a **first-meet intro** (played once, tracked per save slot), and subsequent visits unlock different dialogue. NPCs are gated by story progress and quest completion.

### Mayor (Town)

The Mayor greets the player with a debt: **PHP 3,000** owed from a boat loan. This debt is the first quest — *Debts Beneath the Tide* — and creates the initial economic pressure that pushes the player toward fishing. The Mayor represents institutional systems: authority, obligation, debt. His quest has multiple stages (halfway, almost, cleared) each triggering different dialogue.

### Andeng

Andeng represents the ethical fisherwoman — traditional, honest, and knowledgeable. Her shop is the ethical economy. In her intro dialogue, she explains *bubo* and *bungsod* — the traditional methods — and why she promotes them. Choosing to sell to Andeng over Kulas is a values-based decision the game never forces but always rewards.

### Mang Kulas

Kulas is the cautionary figure. He pays well. He asks no questions. He sells to buyers who don't care where the fish came from. His existence in the game models the real-world supply chain of illegal fishing — there are always buyers willing to pay for catches that should never have been made.

### The Researcher

The Researcher studies ocean degradation and specifically the growing prevalence of mutant fish — a proxy for toxic pollution effects on marine life. Their quest (*Echoes in the Deep*) requires donating 10 mutant fish for scientific study. Completing it **unlocks the Pollution Meter**, giving the player a new tool for understanding the world they live in.

### Kyla (NGO)

Kyla manages cleanup initiatives. Her quest (*Reef of Broken Glass*) requires the player to donate 10 pieces of trash and 5 oil items to the NGO. Completing it **unlocks the NGO shop**. Kyla bridges the gap between individual action and institutional cleanup — the game's embodiment of civil society.

### Apo Daluyong

Apo Daluyong is the keeper of old knowledge. He represents indigenous ecological wisdom — the traditions that pre-date industrial fishing and are adapted to the sea's natural rhythms. His quest (*Songs of the Night*) requires donating 5 night fish — creatures of the dark water that only patient, traditional fishers know. Completing it **unlocks the Karma Meter**, giving the player visibility into the moral weight they carry.

Apo Daluyong's dialogue is rich with metaphor: *"The sea answers your harm."* He is both teacher and warning.

---

## Quests and Story Progression

Quests advance through stage numbers managed by the `QuestManager`. Stages are slot-specific and persist through saves.

| Quest | NPC | Goal | Reward |
|-------|-----|------|--------|
| *Debts Beneath the Tide* | Mayor | Pay PHP 3,000 debt | Full access to the Mayor's resources |
| *Reef of Broken Glass* | Kyla | Donate 10 trash + 5 oil | Unlocks NGO shop |
| *Echoes in the Deep* | Researcher | Donate 10 mutant fish | Unlocks Pollution Meter |
| *Songs of the Night* | Apo Daluyong | Donate 5 night fish | Unlocks Karma Meter |
| *When the Serpent Wakes* | World event | Pollution ≥ 70% | Bakunawa cinematics |
| *Fish That Shouldn't Be* | World event | Mutant fish in inventory | Tracks mutant fish problem |

Each quest has codex entries visible in the **Codex Panel** — a journal-style UI with tabs for Quests, Fishdex, Encounters, Achievements, and Tutorial.

### The Fishdex

The Fishdex tracks every species the player has caught. Catching a fish for the first time logs it with its name, description, location, and image. The Fishdex is also slot-specific — clearing a save slot wipes the Fishdex for that slot. This encourages completionism and models real citizen science (recording what you find in the wild).

### Encounters: Mythic Sightings

The **Encounters** tab tracks sightings of Philippine mythological creatures:
- **Sirena** (mermaid) — seen when certain night conditions are met
- **Shokoy** (sea goblin) — the survival system's creature
- **Bakunawa** (sea serpent) — triggered by extreme pollution

These creatures draw on pre-colonial Filipino animist traditions, making the game's worldview one where the sea is inhabited by beings that respond to human action — not just ecologically but spiritually.

---

## Achievements

Achievements are tracked per save slot and persist through saves. They are visible in the Codex panel with locked/unlocked sprite variants.

| Achievement | ID | Condition |
|-------------|-----|-----------|
| Clean Waters | `pollution_zero_3_days` | Pollution < 15% for 3 consecutive days |
| Balanced Soul | `karma_zero_3_days` | Karma < 15 for 3 consecutive days |
| Trash Collector | `sell_50_trash` | Sell 50 trash items to NGO |
| Oil Cleaner | `sell_50_oil` | Sell 50 oil items to NGO |
| Fisherman | `catch_50_fish` | Catch 50 fish of any species |
| Master Angler | `catch_all_species` | Catch every fish species in the database |
| Traditional Fisher | `use_all_traditional_methods` | Use bubo, bungsod, and legal lambat |
| Compassionate Fisher | `mercy_catch` | Release an endangered fish |
| Tycoon of the Tides | `tycoon_of_tides` | Earn PHP 20,000 from selling |
| Destructive Fisher | `use_destructive_methods` | Use dynamite, cyanide, and illegal lambat |

The *Destructive Fisher* achievement is notable — it is not a "bad ending" trophy, but a lesson. You unlock it by doing exactly what you should not. Its presence in the codex serves as a permanent record.

The *Clean Waters* achievement triggers the game's **victory cinematic** — the Pollution Achievement Video — which auto-saves and returns the player to the main menu. Reducing pollution below 15% for three days is the closest the game has to a winning condition, and it is deliberately hard.

---

## The Survival System (Night Creatures)

At night, the ocean is not safe. The **Survival System** spawns mythological creatures based on the player's current karma level.

### Karma-Based Spawning

| Karma Range | Creatures | Behavior |
|-------------|-----------|----------|
| 0–50 (Good) | 1 creature | Surfaces, observes the boat, disappears |
| 50–80 (Neutral) | 2 creatures | Stalks the boat for several seconds, then attacks |
| 80–100 (Bad) | 3 creatures | Rushes directly to attack on spawn |

Creatures deal **1 point of damage** to the boat's lives (3 lives total). At 0 lives, the player dies. The death screen offers three options: Load Last Save, Restart, or Return to Menu.

### Spawn Timing

Spawns are randomized within the night window (7 PM – 5 AM in-game) to prevent predictability. Once creatures spawn for a night, they don't respawn until the next night.

### Docking as Safety

Players who are **docked at an island** are protected from creature attacks. This is intentional — community, relationship with NPCs, and the act of trading are all forms of shelter. The open ocean at night, with bad karma, is genuinely dangerous.

---

## Philippine Laws Referenced In-Game

Lusong does not lecture. It integrates Philippine law into the game world naturally — through NPC dialogue, loading tips, and consequence. The following laws are referenced:

### Republic Act No. 8550 — Philippine Fisheries Code

The primary fisheries law. It prohibits:
- Fishing with dynamite, electricity, or noxious/poisonous substances (including cyanide)
- Catching, selling, or possessing endangered aquatic species
- Fishing in protected areas without authorization

In Lusong: Dynamite and cyanide fishing are explicitly implemented as `RigGearKind.Dynamite` and `RigGearKind.CyanideBottle`. Using them catches everything in a spot instantly — but destroys the karma system, triggers warning notifications, and is tracked in achievements. The *Destructive Fisher* achievement exists because of this law.

### Republic Act No. 9003 — Ecological Solid Waste Management Act

Mandates segregation at source and prohibits littering and open dumping. In Lusong: Throwing trash back into the water triggers an in-game notification explicitly referencing this law. The mechanics are simple — keep trash, sell it, reduce pollution — but the framing connects to real-world obligation.

### Republic Act No. 9275 — Philippine Clean Water Act

Protects rivers and ocean from pollution. In Lusong: Oil mechanics directly embody this. Oil spills appear in the ocean, the player can collect them, and the game reduces pollution for doing so. Throwing oil back triggers the same warning system as trash.

### Republic Act No. 9147 — Wildlife Resources Conservation and Protection Act

Makes it illegal to catch, sell, or harm endangered species. In Lusong: Endangered fish have a `isEndangered` flag. Andeng refuses to buy them. Selling them to Kulas costs karma +5. Releasing them (the "Release" button in the catch UI) decreases karma by 2 and counts toward the *Compassionate Fisher* achievement.

### Republic Act No. 7586 — NIPAS Act (National Integrated Protected Areas System)

Created Marine Protected Areas. In Lusong: Referenced in loading tips and dialogue. The game's fishing spot depletion mechanic models what unprotected areas look like — and implies what protected areas could restore.

---

## Environmental Issues Addressed

### Overfishing

Fishing spots have limited stock per session. Depleting a spot is mechanically punished (karma +1) and ecologically shown — fewer fish appear in subsequent refreshes as pollution rises. The inverse relationship between player behavior and fish availability is the game's central environmental lesson.

The **Karma Check at Dawn** — rewarding players who leave spots with fish remaining — directly models the principle of sustainable yield: take only what you need.

### Marine Pollution

Pollution is not a background number. It changes what the player sees:
- More trash in the water (more trash spots)
- More oil spills (more oil spots)
- Murkier fog (FogController ties fog density to pollution level)
- Fewer fish available
- Mutant fish appearing more frequently

The visual, mechanical, and narrative layers of pollution work together to make the concept *felt*, not just understood intellectually.

### Illegal Fishing

Dynamite and cyanide are in the game because they need to be. A game about marine conservation that pretends these practices don't exist would be dishonest. Instead, Lusong makes them accessible but consequential:
- They work — catching everything in a spot immediately
- They destroy karma
- They trigger warning notifications citing real laws
- They are tracked permanently in the achievements tab

The game does not moralize by removing the choice. It moralizes by showing the consequences of making it.

### Loss of Traditional Knowledge

The *bubo* (fish trap) and *bungsod* (fish corral) are real pre-colonial Filipino fishing methods. In Lusong, they are implemented as deployable gear that can be placed in the water and collected later — passive, patient, and non-destructive. Using them:
- Counts toward the *Traditional Fisher* achievement
- Decreases karma (rewarded as good behavior)
- Is promoted explicitly by Andeng's dialogue

Apo Daluyong's entire quest arc is about recovering the wisdom of night fishing using these traditional approaches. The game treats indigenous knowledge not as nostalgia but as ecological technology — a working solution to modern problems.

---

## Educational Philosophy

Lusong operates on a principle of **consequence-first education**. The player is not given a tutorial explaining that dynamite fishing is bad. They are given access to dynamite. They see what it does. They feel the karma shift. They see the notification. They discover the achievement. Over time, the systemic feedback teaches what a lecture never could.

The game's educational approach has several layers:

**1. Embodied Learning**: You *are* the fisher. The ocean responds to *your* choices. Abstract problems become personal when you are the agent of cause and effect.

**2. Delayed Revelation**: The Karma Meter and Pollution Meter are initially hidden. This mirrors how real ecological consequences are often invisible until they become catastrophic. Unlocking these meters is itself a lesson in gaining awareness.

**3. Moral Ambiguity with Real Stakes**: Mang Kulas exists because temptation exists. The game doesn't prevent you from dealing with him. It shows you what the cumulative cost looks like. Players who choose short-term profit over long-term sustainability experience the Bakunawa ending — not as punishment, but as outcome.

**4. Cultural Grounding**: The game's use of Filipino mythology (Bakunawa, Sirena, Shokoy), Filipino language, Philippine-specific laws, and local NPC archetypes grounds the ecological lesson in a specific cultural identity. Conservation is not a Western concept imposed from outside — it is embedded in Filipino tradition.

**5. The Loading Screen as Classroom**: Each loading screen shows tips drawn from the game's educational content — law summaries, NPC lore, ethical fishing principles, ocean facts. These are brief, non-intrusive, and varied across four categories. Players absorb them naturally.

---

## Technical Architecture

### Manager Singletons

The game uses persistent singleton managers that survive scene transitions via `DontDestroyOnLoad`:

- `GameManager` — master controller for world state (pollution, karma, day, time, lives)
- `SaveManager` — handles save/load with atomic writes, checksums, and slot isolation
- `QuestManager` — tracks all quest stages per slot
- `InventoryManager` — boat inventory (fish/trash)
- `EngineInventoryManager` — rig engines
- `RigGearInventoryManager` — rig gear (tools, collectors)
- `GlobalInventoryManager` — unified access layer
- `PlayerCoinsManager` — money
- `SoundManager`, `SoundEffectsManager` — audio
- `NotificationManager` — in-game alerts
- `AchievementIntegration` — bridges game events to AchievementTracker
- `CollectorDeployer` — manages deployed passive collectors

### Static Trackers

- `AchievementTracker` (static) — reads/writes PlayerPrefs achievement data with slot-specific keys
- `EncounterTracker` (static) — tracks mythic sightings
- `FishdexTracker` (static) — tracks caught species
- `QuestProgressTracker` (static) — slot-aware key-value store for quest-specific progress

### Event System

Managers communicate via C# events and Unity's `Action` delegates:
- `GameManager.onLivesChanged` — for UI updates on damage
- `QuestManager.OnQuestStageChanged` / `OnQuestUnlocked` / `OnQuestCompleted`
- `AchievementTracker.OnAchievementUnlocked`
- `GlobalInventoryManager.onChanged`
- `SaveManager.OnSaveCompleted` / `OnLoadCompleted` / `OnSaveDeleted`

### Day-Night Cycle

`timeOfDay` is a float from 0–1 representing a full 24-hour cycle. The cycle runs over `dayDurationInSeconds` (default 900 seconds = 15 minutes real time). Game hour is derived as `timeOfDay * 24f`.

Skybox blends between four textures (night, sunrise, day, sunset) via a custom blended material. Lighting transitions use `AnimationCurve` for sun/moon intensity and `Gradient` for color.

---

## Save System

The save system supports **3 independent save slots** with no cross-contamination.

### Data Saved Per Slot

- Game state (day, time, pollution, karma, lives)
- Player position and rotation
- Coins
- Full inventory (boat items, rig engines, rig gear, deployed collectors)
- Quest stages for all quests
- NPC meeting flags (who has been met, which intros have been seen)
- Achievement unlock states and counters
- Fishdex (caught species)
- Encounter history
- Global flags (pollution meter unlocked, NGO shop unlocked, etc.)
- Volume settings
- Quest progress data (donation counts, streaks, etc.)

### Integrity

Each save includes a **SHA256 checksum** of the save data. On load, the checksum is verified. Corrupt or tampered saves are rejected. Saves use **atomic writes** (write to temp, then rename) to prevent partial writes from corrupting the file.

### Slot Isolation

All slot-specific data uses the key prefix `S{slot}_` in PlayerPrefs. When a slot is deleted, the save system performs a comprehensive cleanup of all matching keys — fishdex entries, achievement flags, quest stages, NPC flags, and more. This prevents data from a deleted slot contaminating a new game in the same slot number.

---

## Audio and Atmosphere

### Music System

Three music layers operate simultaneously based on game state:

- **Time-based music** (`TimeBasedMusicController`): Morning music plays 5 AM–7 PM. Night music plays 7 PM–5 AM. Music transitions automatically with the in-game clock.
- **Island music** (`IslandMusicController`): When docked, a location-specific track plays. This fades out the time-based music and creates a sense of place for each island.
- **Environment ambience** (`TimeBasedMusicController`): Day and night ambience clips route through a dedicated audio mixer group.

### Sound Effects

`SoundEffectsManager` maintains a pool of 10 AudioSources for overlapping SFX. Effects include:
- Fish placement, item movement
- Button presses, panel opens/closes
- Minigame reel hits and misses
- NPC-specific sounds for each character
- Boat crash (survival creature impact)

### Dynamic Fog

`FogController` ties fog density and color to both time of day and pollution level:
- Day fog is light blue-grey
- Night fog is deep dark blue
- High pollution darkens and thickens the fog
- The effect updates every frame with smoothed transitions

This means a heavily polluted, late-night ocean looks genuinely oppressive — the player sees the degradation they've caused.

---

## Closing Note

Lusong is a game about one fisher's relationship with one sea. But it is also a game about a nation's relationship with its waters — waters that are currently under siege from exactly the forces the game models: pollution, illegal fishing, overfishing, and the slow erasure of traditional knowledge.

The game does not preach. It simulates. And in that simulation, it hopes the player finds something true: that every choice in an interconnected system has weight, that the sea has limits, and that the old ways knew things we are only beginning to remember.

*Mahal natin ang dagat. / We love the sea.*

---

*Lusong was developed as a capstone project exploring the intersection of game design, environmental education, and Filipino cultural heritage.*

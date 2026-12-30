# Changelog

## 0.5.0

- Four new items: the Upper Left, Upper Right, Lower Left and Lower Right Reliquary Fragment. They stack to 10. Set as they once lay into the Reliquary in its hall (Vaalforged Reliquary Hall 0.8.0), one of each opens the gate. They drop from nothing yet.
- `/fragments` puts the four into your inventory, `/fragments 3` three of each.

## 0.4.2

- A Face also awakens when the Hollow Bearer falls in his second body.

## 0.4.1

- A belt's Faces can be of any builds, in any combination. The builds are only the order of the list.
- A belt can have more than one Hollow Face, all of them always awake. Each Face awakens along its own row, and one that cannot rise lets the next weakest rise.
- Faces work on one another: Discipline's speed counts for Current and Clockwork, and so does the minions' Cast Speed with Kinship.

## 0.4.0

- The Faces of new belts belong to builds: 36 new ones, four for each of Caster, Bow, Slam, Strike, Attributes, Life, Mana and Energy Shield, Damage over Time, Minions, and Totems, Traps and Mines. All Faces of a belt are of one build, no two of one rarity.
- The Hollow Face of a build is always awake while the belt is worn.
- Killing The Hollow Bearer awakens the weakest Face of the worn belt: it becomes the next rarity of its build.
- Faces always look for their full 8 seconds: another belt, an awakened Face or the belt taken off counts only after them.
- The belt has 40 to 120 maximum Life and 1 to 30% to all Elemental Resistances instead of 80 and 30%. A Divine Orb rolls these two and nothing else.
- 36 new icons, coloured by rarity.
- `/girdle bow [3]` drops a belt of a build, `/girdle awaken` raises the weakest Face.
- Older belts keep their Faces and work as before.

## 0.3.2

- Each Face on the belt starts with its rarity: `(Bright): 30% increased Action Speed`. They go from the most common rarity to the rarest.
- The line about Divine Orbs is gone. They still do not change the Faces.

## 0.3.1

- Fixed: the game crashed as it showed the window of any Girdle of the Eight Faces. The line about the time described two stats, and the game allows only one there.

## 0.3.0

- The Girdle of the Eight Faces has one (85%), two (13%) or three (2%) Faces instead of six, and all of them look upon the wearer together, for 8 seconds of every 16.
- The Hollow Omen and the Red Skull are gone.
- The Twin: every second Hit deals 150% more Damage. The Hourglass holds all Faces. The Last Breath no longer calls the Omen.
- `/girdle 3` drops a belt with three Faces, `/girdle turn` wakes the belt's own.
- Belts of earlier versions load, but do nothing.

## 0.2.0

- The Girdle of the Eight Faces drops unidentified and has six Faces of a pool of thirty, drawn by rarity (Faint, Bright, Radiant, Hollow). The Hollow Omen and the Red Skull are on every belt. A Divine Orb does not change the Faces.
- Ten Faces with rules of our own: the Wanderer, Avarice, the Grudge, the Hourglass, the Pendulum, the Die, the Debt, the Twin, the Echo and the Last Breath.
- Slaughter (15% instead of 25%), Haste (30% instead of 50%) and Blood (10% instead of 15%) are Bright now.
- 24 new icons. The Hollow Faces shine cold.
- `/girdle turn <face>` picks the next Face, `/girdle <faces>` drops a belt that has them, `/girdle faces` lists them.
- Fixed: with another mod that uses the same modifier number, a line of the belt could be unknown to the game.
- A belt from 0.1.0 keeps its six Faces, without lines for them.

## 0.1.0

- Girdle of the Eight Faces: a unique Heavy Belt. Every 8 seconds the Reliquary turns one of its Faces towards the wearer: Ruin, Slaughter, Stone, Haste, Blood, Embers, the Hollow Omen (three Faces at once) or the Red Skull (none, but the next one has double effect).
- Its picture and an icon for each Face.
- `/girdle` drops one for tests, `/girdle <face>` picks the next Face.

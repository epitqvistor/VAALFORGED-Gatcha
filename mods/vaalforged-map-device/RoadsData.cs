// Generated from the preview of the tree, which is not in this repository.
namespace Vaalytics.Mods.MapDevice;

/// <summary>The Eight Roads as text: kinds of node (type, picture, name, arm, land, cost, lines), nodes (x, y, kind, marks, and the heart of a mastery's choice), ways between them, the
/// circles (name, kind, x, y, three radii, side, chance stat, place of the name, small, hue, saturation, nodes) and the masteries (heart, name).</summary>
internal static class RoadsData
{
    internal const string Kinds = """
S		Start		-1	1	
s	4k/atlastrees/itemquantity	Item Quantity	The Gallow Weald	0	1	3% increased Quantity of Items found in The Gallow Weald~1041=3
s	4k/atlastrees/itemquantityandrarity	Item Rarity	The Gallow Weald	0	1	3% increased Rarity of Items found in The Gallow Weald~1246=3
N	4k/atlastrees/mapnotable1	What the Firs Keep	The Gallow Weald	0	1	Maps of the Gallow Weald have 8% increased Pack Size~1026=8|Cards there have 10% chance to not lose a use~!keep=10
H		The Gallow Weald	The Gallow Weald	0	1	Holds the Originator Voidstone
J		Atlas Socket	Socket	-1	3	Nothing can be set here yet
s	4k/atlastrees/harvestnode	Grove Chance	Harvest	0	1	Maps have +10% chance to contain The Sacred Grove~13520=10
N	4k/atlastrees/harvestnotable1	Nothing Withers	Harvest	0	1	Maps have +25% chance to contain The Sacred Grove~13520=25|Harvests have 10% chance to leave the other crop alive~13528=10
s	4k/atlastrees/atlasharvestcropsyellow	Extra Beds	Harvest	0	1	+6% chance for an additional Harvest~16956=6
N	4k/atlastrees/harvestnotable3	Volunteers	Harvest	0	1	Seeds have 25% chance to grow their Monsters twice~17650=25
K	4k/atlastrees/harvestnotable6	Nothing but Weeds	Harvest	0	1	The Sacred Grove holds 3 additional Harvests~13521=3|The ruler of the Grove is 60% less likely to appear~13832=-60
s	4k/atlastrees/atlasharvestcropsblue	Old Seed	Harvest	0	1	6% increased chance for seeds of the third tier~17652=6
N	4k/atlastrees/harvestnotable2	Long Roots	Harvest	0	1	Harvests have 8% chance to hold a seed of the fourth tier~13524=8
K	4k/atlastrees/atlasharvestlifeforceduplicated	The Last Orchard	Harvest	0	1	Seeds are always of a high tier~19910=1|10% chance for Lifeforce to drop twice~17651=10|30% reduced Lifeforce dropped in Maps~16884=-30
s	4k/atlastrees/atlasharvestcropspurple	Lifeforce	Harvest	0	1	4% increased Lifeforce dropped in Maps~16884=4
N	4k/atlastrees/harvestnotable4	Restless Soil	Harvest	0	1	Seeds have 20% chance to grow an additional Monster~13522=20
K	4k/atlastrees/croprotation	Mixed Blood	Harvest	0	1	Harvests grow all three colours at once~17033=1|70% increased Lifeforce dropped in Maps~16884=70|The ruler of the Grove is 60% less likely to appear~13832=-60
C	4k/atlastrees/necropolisnotable6green	The Grove Remembers	Harvest	0	8	The other crop has 35% chance not to wither~13528=35|Lifeforce has 25% chance to drop twice~17651=25|Seeds of the second tier have 8% chance to grow into the third~17076=8
N	4k/atlastrees/scarableaguesharvest	Deep Soil	Harvest	0	1	Seeds of the first tier have 35% chance to grow into the second~17075=35
s	4k/atlastrees/ritualnode1	Altar Chance	Ritual	0	1	Maps have +10% chance to contain Ritual Altars~14254=10
N	4k/atlastrees/ritualnotable2	Kept Promises	Ritual	0	1	Maps have +25% chance to contain Ritual Altars~14254=25|10% increased Tribute from Rituals~14255=10
s	4k/atlastrees/ritualnode1	On Credit	Ritual	0	1	4% reduced Tribute cost to defer Favours~17775=-4
N	4k/atlastrees/ritualreducedcostdeferrewards	Nothing Is Forgotten	Ritual	0	1	Deferred Favours return 35% sooner~17774=35
K	4k/atlastrees/immutabledogma	Patient Blood	Ritual	0	1	Deferring Favours costs 50% less Tribute~17775=-50|Deferred Favours return 50% sooner~17774=50|You cannot reroll Favours~18759=1
s	4k/atlastrees/ritualnode1	Quick to Rise	Ritual	0	1	Ritual Monsters appear 6% faster~17770=6
N	4k/atlastrees/ritual	Standing Room	Ritual	0	1	40% more Ritual Monsters can stand at once~17771=40
K	4k/atlastrees/ritualnotable1	All at Once	Ritual	0	1	Ritual Monsters appear 150% faster~17770=150|Twice as many can stand at once~17771=100|Rituals grant 40% increased Tribute~14255=40|You cannot Recover Life or Energy Shield above 70% in a Ritual~19544=70
s	4k/atlastrees/ritualnode1	Cheap Doubt	Ritual	0	1	4% reduced cost of Favour rerolls~14318=-4
N	4k/atlastrees/ritualreducererollcost	Second Look	Ritual	0	1	Your first Favour reroll in each Map is free~15978=1
K	4k/atlastrees/arbitrarytenets	Everything on the Table	Ritual	0	1	All Favours are revealed from the first Altar~22440=1|30% more Favours are offered~19909=30|Their Tribute costs are random~18758=1
s	4k/atlastrees/ritualnode1	Full Vessels	Ritual	0	1	+2% chance for a Blood-filled Vessel from the last Altar~15743=2
N	4k/atlastrees/ritualchancebloodfilledvessel	The Fourth Altar	Ritual	0	1	Maps with Ritual Altars always contain four~14319=1
K	4k/atlastrees/wheelofdisablingritual	Something for Nothing	Ritual	0	1	Rerolled Favours have 1% chance to cost no Tribute~17773=100|You can reroll Favours an additional time~14256=1|Rituals grant 20% reduced Tribute~14255=-20
C	4k/atlastrees/valleyofdarkness	Paid in Full	Ritual	0	9	Rituals grant 40% increased Tribute~14255=40|The last Altar always leaves a Blood-filled Vessel~15743=100|Ritual Monsters appear 40% faster~17770=40
N	4k/atlastrees/scarableaguesritual	Small Mercies	Ritual	0	1	You can reroll Favours 2 additional times~14256=2
s	4k/atlastrees/bestiarynode1	Einhar	Beasts	0	1	Maps have +10% chance to contain Einhar~20087=10
N	4k/atlastrees/bestiarynotable4	Wide Nets	Beasts	0	1	Maps have +25% chance to contain Einhar~20087=25|6% chance to capture a Beast twice~14033=6
s	4k/atlastrees/bestiarynode1	Red Beasts	Beasts	0	1	+4% chance for an additional red Beast~13893=4
N	4k/atlastrees/bestiarynotable2	Hunting in Pairs	Beasts	0	1	Red Beasts have 15% chance to appear in pairs~13856=15
K	atlastrees/atlaseinharnotable	The Hunt Turns	Beasts	0	1	Yellow Beasts have 60% chance to be red ones instead~13855=60|Red Beasts have 25% chance to appear in pairs~13856=25|They have 2 additional Modifiers~19986=2
s	4k/atlastrees/bestiarynode1	Tracks	Beasts	0	1	Red Beasts are 10% more likely to come from the Deep~13822=10
N	4k/atlastrees/bestiarynotable5	Known Ground	Beasts	0	1	Maps with Einhar contain an additional red Beast~8879=1
K	4k/atlastrees/bestiarybosses2	One Bloodline	Beasts	0	1	Red Beasts are 400% more likely to come from the Deep~13822=400|Rare Beasts are more common~13890=1|Maps contain 3 additional red Beasts~8879=3
s	4k/atlastrees/bestiarynode1	Small Game	Beasts	0	1	Einhar tracks 1 additional yellow Beast~15741=1
N	4k/atlastrees/bestiarynotable3	Nothing Wasted	Beasts	0	1	4% chance for Beasts not to be used up at the Blood Altar~19988=4
K	4k/atlastrees/bestiarynotable1	Full Larder	Beasts	0	1	Einhar tracks 20 additional yellow Beasts~15741=20|40% chance to capture a Beast twice~14033=40|10% chance for Beasts not to be used up at the Blood Altar~19988=10
C	4k/wellspringofcreationkeystone	First Among Beasts	Beasts	0	7	Red Beasts have 60% chance to appear in pairs~13856=60|25% chance to capture a Beast twice~14033=25|Maps contain 3 additional red Beasts~8879=3
N	4k/atlastrees/bestiarybosses1	Einhar Stays	Beasts	0	1	Einhar hunts with you until the Map is done~13917=1|He deals 100% more Damage to Unique Monsters~13891=100
s	atlastrees/essencenode2	Essence Chance	Essence	0	1	Maps have +10% chance to contain an additional Essence~15734=10
N	4k/atlastrees/essencenotable2	Second Essence	Essence	0	1	Maps have +25% chance to contain an additional Essence~15734=25|Imprisoned Monsters have 12% chance to hold an additional Essence~13786=12
s	atlastrees/essencenode2	Higher Purity	Essence	0	1	Essences have 3% chance to be one tier higher~13884=3
N	4k/atlastrees/essencenotable1	The Purest Vein	Essence	0	1	One Essence of each Monster is of the highest tier~19991=1
K	4k/atlastrees/newatlaskeystone1	One Great Prison	Essence	0	1	Map Bosses are imprisoned in Essences~19886=1|They gain Modifiers of the Essences you opened before~19993=1|Maps contain 2 additional Essences~4961=2
s	atlastrees/essencenode2	Echo in the Glass	Essence	0	1	3% chance for 3 additional Essences~15733=3
N	4k/atlastrees/essencenotable3	Shatter Song	Essence	0	1	Freeing a Monster has 20% chance to give another one an Essence~20634=20
K	4k/atlastrees/synthesisnotable2	Last One Standing	Essence	0	1	Freeing a Monster has 80% chance to give another one an Essence~20634=80|Maps contain 2 additional Essences~4961=2|Imprisoned Monsters grow stronger with each Essence~20646=1
s	atlastrees/essencenode2	Stained Glass	Essence	0	1	+2% chance for a prison to hold an Essence of Corruption~9957=2
N	4k/atlastrees/harbingernotable3	Sealed Wax	Essence	0	1	Corrupting a prison never frees its Monster~13883=1
K	4k/atlastrees/ruinouswagerkeystone	Black Glass	Essence	0	1	Prisons have 40% chance to hold an Essence of Corruption~9957=40|Imprisoned Monsters grow stronger with each Essence~20646=1|Imprisoned Monsters hold an additional Essence~5581=1
C	4k/atlastrees/overloadedcircuits	The Glass Heart	Essence	0	9	Imprisoned Monsters hold 3 additional Essences~5581=3|Essences have 70% chance to be one tier higher~13884=70
N	4k/atlastrees/synthesisnotable3	Shards in the Flesh	Essence	0	1	Imprisoned Monsters have 15% chance to drop a Rare Item with an Essence Modifier~13785=15
s	4k/atlastrees/itemquantity	Item Quantity	The Iron Reaches	1	1	3% increased Quantity of Items found in The Iron Reaches~1041=3
s	4k/atlastrees/itemquantityandrarity	Item Rarity	The Iron Reaches	1	1	3% increased Rarity of Items found in The Iron Reaches~1246=3
N	4k/atlastrees/mapnotable2	Garrison of None	The Iron Reaches	1	1	Maps of the Iron Reaches have 8% increased Pack Size~1026=8|25% increased Scarabs found there~19994=25
H		The Iron Reaches	The Iron Reaches	1	1	Holds the Decayed Voidstone
s	4k/atlastrees/legionnode1	Legion Chance	Legion	1	1	Maps have +10% chance to contain a Legion Encounter~13727=10
N	4k/atlastrees/legionnotable2	Held Moment	Legion	1	1	Maps have +25% chance to contain a Legion Encounter~13727=25|15% increased Legion duration~13718=15
s	4k/atlastrees/legionnode1	War Chests	Legion	1	1	Chests have 4% chance to drop their Splinters twice~17714=4
N	4k/atlastrees/legionadditionalreward	Baggage Train	Legion	1	1	Legion Chests contain an additional reward~17715=1
K	4k/atlastrees/legionnotable6	The Treasury	Legion	1	1	Both armies bring their War Chest~10444=1|and another besides~13952=1|No General comes to a Legion~13715=-1000
s	4k/atlastrees/legionnode1	Rank and Title	Legion	1	1	5% increased chance for a General~13715=5
N	4k/atlastrees/legionnotable4	Two Banners	Legion	1	1	When a General comes, both armies bring theirs~13717=1
K	4k/atlastrees/legionnotable5	Cut Off the Head	Legion	1	1	Both Generals always come~10443=1|Generals drop 60% increased Splinters~13716=60|50% fewer Monsters carry rewards~19941=-50
s	4k/atlastrees/legionnode1	Close Ranks	Legion	1	1	3% increased Legion Pack Size~17738=3
N	4k/atlastrees/legionpacksize	Cracks Spread	Legion	1	1	Chests break others free from 40% further away~17712=40
K	4k/unifiedfrontkeystone	Again and Again	Legion	1	1	Legions break free in several waves~20007=1|50% increased Legion Pack Size~17738=50|40% reduced Legion duration~13718=-40
C	atlastrees/mercenaryfighting	The War Never Ended	Legion	1	9	Monsters that carry a reward have 60% chance to carry another~17781=60|Splinters and Emblems from Legion Monsters drop twice~15814=1|20% increased Legion Pack Size~17738=20
N	4k/atlastrees/legionnotable1	Chain of Command	Legion	1	1	Legions contain 2 additional Sergeants~13950=2
s	4k/atlastrees/expeditionnode1	Expedition Chance	Expedition	1	1	Maps have +10% chance to contain an Expedition~14936=10
N	4k/atlastrees/expeditionnotable2	Deeper Trench	Expedition	1	1	Maps have +25% chance to contain an Expedition~14936=25|15% increased number of Explosives~14540=15
s	4k/atlastrees/expeditionnode1	Wider Blast	Expedition	1	1	4% increased Explosive Radius~14539=4
N	4k/atlastrees/expeditiondannig	Long Fuse	Expedition	1	1	35% increased distance between Explosives~14801=35
K	4k/atlastrees/extremearchaeology	A Single Fuse	Expedition	1	1	You have only one Explosive~18757=1|It has 400% increased Explosive Radius~14539=400|Expeditions contain 6 additional Remnants~14935=6
s	4k/atlastrees/expeditionnode1	Written Down	Expedition	1	1	12% increased chance to drop Logbooks~14668=12
N	4k/atlastrees/expeditionnotable3	Runic Dead	Expedition	1	1	40% increased number of Runic Monsters~14830=40
K	4k/atlastrees/expeditionnotable1	Only the Pages	Expedition	1	1	A tenth of all reroll Currency drops as Logbooks instead~20355=10|100% increased number of Runic Monsters~14830=100|30% reduced quantity of Artifacts~14834=-30
s	4k/atlastrees/expeditionnode1	Fine Print	Expedition	1	1	Remnants have 4% chance for an additional suffix~14799=4
N	4k/atlastrees/expeditiontujen	Read It Aloud	Expedition	1	1	Remnants have an additional suffix~14800=1
K	4k/atlastrees/expeditionrog	Every Word Is True	Expedition	1	1	Remnants have 3 additional prefixes~19945=3|and 3 additional suffixes~14800=3|Each Remnant you break makes the Monsters stronger~22537=1
C	4k/atlastrees/kalguurkeystone	The Whole Fleet	Expedition	1	8	Runic Monsters come in pairs~14756=1|Expedition Chests always drop their rewards twice~14798=100|60% increased number of Explosives~14540=60
N	4k/atlastrees/expeditiongwennen	Four Voices	Expedition	1	1	Logbooks have 40% chance to drop with four implicits~22536=40
s	4k/atlastrees/heistnotable1	Smugglers' Caches	Heist	1	1	Maps have +10% chance to contain Smuggler's Caches~13897=10
N	4k/atlastrees/heistnotable2	Crowded Hideaway	Heist	1	1	Maps have +25% chance to contain Smuggler's Caches~13897=25|4% chance for 6 additional Smuggler's Caches~17808=4
s	4k/atlastrees/heistnotable1	One More Crate	Heist	1	1	4% chance for an additional Smuggler's Cache~17807=4
N	4k/atlastrees/heisthuck	Friend on the Inside	Heist	1	1	Huck can come out of a Smuggler's Cache~17806=1
K	4k/atlastrees/allhands	The Whole Crew	Heist	1	1	Maps contain 5 additional Smuggler's Caches~14365=5|Each Cache opened adds 15% more Rogue's Markers to the next~17815=15|8% chance for 6 additional Smuggler's Caches~17808=8
s	4k/atlastrees/heistcontractsdrop	Loose Plans	Heist	1	1	6% increased Blueprints from Caches~13914=6
N	4k/atlastrees/heistrobot	Half the Plan	Heist	1	1	Blueprints have 30% chance to drop fully revealed~13898=30
K	4k/granddesignkeystone	The Long Con	Heist	1	1	Each Cache opened makes Blueprints 40% more likely in the next~17816=40|Maps contain 3 additional Smuggler's Caches~14365=3|A Cache never holds more than one Contract~17809=-1000
s	4k/atlastrees/heistcontractsdrop	Work Offered	Heist	1	1	6% increased chance to find Contracts~17809=6
N	4k/atlastrees/heistjobrequirements2	Hard Jobs	Heist	1	1	Contracts are 50% more likely to need a level 5 job~17800=50
K	atlastrees/potluckkeystone	One Perfect Job	Heist	1	1	Contracts are five times as likely to hold a precious target~17805=400|They are three times as likely to be found~17809=200|You find no Blueprints~13834=-1000
C	4k/atlastrees/boldundertaking	Nobody Saw Anything	Heist	1	7	Maps contain 4 additional Smuggler's Caches~14365=4|Each Cache opened adds 20% more Rogue's Markers to the next~17815=20|and makes Blueprints 30% more likely in it~17816=30
N	4k/atlastrees/heistjobrequirements	Good Information	Heist	1	1	Contracts are 100% more likely to hold a high value target~17804=100
s	4k/atlastrees/junnode1	Jun	Betrayal	1	1	Maps have +10% chance to contain Jun~20089=10
N	4k/atlastrees/junnotable6	Names Named	Betrayal	1	1	Maps have +25% chance to contain Jun~20089=25|Executed targets have 25% chance to gain an additional rank~13924=25
s	atlastrees/junnode2	Loose Tongues	Betrayal	1	1	12% increased Intelligence gained~13962=12
N	4k/atlastrees/junnotable4	Soft Voice	Betrayal	1	1	Interrogated targets have 30% chance to keep their rank~22545=30
K	atlastrees/greedshrinenoteble	Every Secret	Betrayal	1	1	200% increased Intelligence gained~13962=200|Finishing a Map grants 20 Intelligence on a random Safehouse~13923=20|60% reduced Rarity of Items dropped by targets~17684=-60
s	atlastrees/junnode2	Veiled Items	Betrayal	1	1	Targets have 6% chance to drop a Veiled Item~13963=6
N	4k/atlastrees/junnotable5	Blood on the Board	Betrayal	1	1	Targets have an additional upgrade~20093=1
K	4k/atlastrees/junnotable1	Every Knife Drawn	Betrayal	1	1	Syndicate leaders are three times as likely to join a Betrayal~15759=200|They always leave a Veiled Item~15757=1|50% reduced Intelligence gained~13962=-50
s	atlastrees/junnode2	Easy Terms	Betrayal	1	1	6% increased chance for targets to offer Items~13879=6
N	atlastrees/atlasjunnotable	Open Hand	Betrayal	1	1	Bargained Items drop 3 additional times~13878=3
K	4k/atlastrees/junnotable2	Bought and Paid For	Betrayal	1	1	Targets offer Items three times as often~13879=200|Bargained Items drop 5 additional times~13878=5|Interrogation gives no Intelligence~13962=-1000
C	4k/atlastrees/necropoliskeystone2	The Board Is Yours	Betrayal	1	8	Executed targets have 60% chance to gain an additional rank~13924=60|Targets have 4 additional upgrades~20093=4|Targets have 65% chance to drop a Veiled Item~13963=65
N	4k/atlastrees/mastersnotable2	Useful Friends	Betrayal	1	1	Every choice but Interrogate grants 3 Intelligence~13942=3
s	4k/atlastrees/itemquantity	Item Quantity	The Drowned Reach	2	1	3% increased Quantity of Items found in The Drowned Reach~1041=3
s	4k/atlastrees/itemquantityandrarity	Item Rarity	The Drowned Reach	2	1	3% increased Rarity of Items found in The Drowned Reach~1246=3
N	4k/atlastrees/mapnotable3	Low Water	The Drowned Reach	2	1	Maps of the Drowned Reach have 8% increased Pack Size~1026=8|20% increased Divination Cards found there~8894=20
H		The Drowned Reach	The Drowned Reach	2	1	Holds the Ceremonial Voidstone
s	4k/atlastrees/blightnode1	Blight Chance	Blight	2	1	Maps have +10% chance to contain a Blight Encounter~13871=10
N	4k/atlastrees/bightichorpumptower	Good Foundations	Blight	2	1	Maps have +25% chance to contain a Blight Encounter~13871=25|Your Pump takes twice as much punishment~17745=1
s	4k/atlastrees/blightnode1	Thick Growth	Blight	2	1	3% more Blight Pack Size~13919=3
N	4k/atlastrees/blightnotable5	Fast Bloom	Blight	2	1	Blighted Monsters come 40% faster~13920=40
K	4k/atlastrees/blightnotable3	Let It Bloom	Blight	2	1	Blights grow far beyond their size~20931=1|Their great Chest holds 2 additional rewards~21103=2|Your Pump falls to a single hit~19545=1
s	4k/atlastrees/blightnode1	Cheap Timber	Blight	2	1	3% reduced cost of Towers~10261=-3
N	4k/atlastrees/blightnotable1	Soft Bark	Blight	2	1	Blighted Monsters take 12% increased Damage~17744=12
K	4k/atlastrees/blightnotable2	By Hand	Blight	2	1	Blighted Monsters take 50% more Damage from you~18769=50|Lanes have 2 additional Chests~14249=2|Towers cost twice as much~15982=1
s	4k/atlastrees/blightnode1	Blighted Chests	Blight	2	1	Lanes have +5% chance for an additional Chest~13874=5
N	4k/atlastrees/blightnotable6	Overripe	Blight	2	1	25% chance for a Blight Chest to be opened again~19935=25
K	4k/atlastrees/blightnotable4	Harvest of Towers	Blight	2	1	Every Tower you built becomes a Chest~20824=1|Towers that empower also strengthen the Monsters~20632=1|Up to 4 additional Bosses walk the lanes~13872=4
C	4k/atlastrees/blightinfectedmap	Root of All Roots	Blight	2	9	Blight Chests have 50% chance to be opened again~19935=50|Lanes have 3 additional Chests~14249=3|Oils have 50% chance to be one tier higher~13757=50
N	4k/atlastrees/scarableaguesblight	Anointed Dead	Blight	2	1	Blight Bosses drop an Anointed Item~13970=1
s	4k/atlastrees/abyssnode1	Abyss Chance	Abyss	2	1	Maps have +10% chance to contain an Abyss~13957=10
N	4k/atlastrees/abysscrack	Long Cracks	Abyss	2	1	Maps have +25% chance to contain an Abyss~13957=25|15% chance for 3 additional Pits~23016=15
s	4k/atlastrees/abyssnode1	Another Step	Abyss	2	1	5% chance for an additional Pit~23014=5
N	4k/atlastrees/abyssto4	It Runs On	Abyss	2	1	The number of Pits is rolled twice, the higher counts~23315=1
K	4k/atlastrees/abyssnotable3	One Long Wound	Abyss	2	1	Abysses have 4 additional Pits~23013=4|Each Pit closed adds 8% more Monsters to the next~17812=8|An additional Rare Monster rises from each Pit~17675=1
s	4k/atlastrees/abyssnode1	Deep Water	Abyss	2	1	10% increased chance for Abyssal Depths~13817=10
N	4k/atlastrees/abyssnotable5	Doorkeeper	Abyss	2	1	A servant of the Liches rises from the last Pit~23019=1
K	4k/atlastrees/abyssnotable6	The Way Down	Abyss	2	1	Maps always contain an entrance to Abyssal Depths~13840=1|Abyssal Troves have 40% chance to drop a Rare Item with an Abyssal Socket~13949=40|20% fewer Monsters rise from Pits~13945=-20
s	4k/atlastrees/abyssnode1	Watching Stones	Abyss	2	1	4% increased Monsters from Abysses~13945=4
N	4k/atlastrees/abyssnotable	Green Glass	Abyss	2	1	Crystals grow along Abysses~23017=1
K	4k/atlastrees/abyssnotable2	The Spire Stands	Abyss	2	1	Every Abyss ends at a Stygian Spire~18414=1|Monsters along the crack are at least Magic~17818=100|50% increased Monsters from Abysses~13945=50|Maps cannot contain Abyssal Depths~13817=-1000
s	4k/atlastrees/abyssnode1	Pale Jewels	Abyss	2	1	6% increased chance for Jewels from Abyssal Troves~17554=6
N	4k/atlastrees/abyssmonstersspawn	Second Mouth	Abyss	2	1	Maps contain an additional Abyss~6759=1
K	4k/atlastrees/abyssabyssaltroves	Broken Ground	Abyss	2	1	Maps contain 2 additional Abysses~6759=2|80% increased Monsters from Abysses~13945=80
C	4k/atlastrees/speakerofthedead	The Liches Wake	Abyss	2	9	An additional Rare Monster rises from each Pit~17675=1|Abysses have 3 additional Pits~23013=3|Half of all Abyss Jewels drop Corrupted with more Modifiers~15742=50
N	4k/atlastrees/abyssnotable1	Hollow Settings	Abyss	2	1	Abyssal Troves have 20% chance to drop a Rare Item with an Abyssal Socket~13949=20
s	4k/atlastrees/deliriumnode1	Mirror Chance	Delirium	2	1	Maps have +10% chance to contain a Mirror of Delirium~13863=10
N	4k/atlastrees/deliriumnotable4	What It Gives Back	Delirium	2	1	Maps have +25% chance to contain a Mirror of Delirium~13863=25|10% increased Simulacrum Splinters~13829=10
s	4k/atlastrees/deliriumnode1	Slow to Lift	Delirium	2	1	The fog lingers 1 second longer~13967=1000
N	4k/atlastrees/deliriumnotable6	Deeper Fog	Delirium	2	1	15% increased Delirium Monster depth~13959=15
K	4k/atlastrees/unendingnightmare	It Never Lifts	Delirium	2	1	The fog never dissipates~18767=1|You find no Simulacrum Splinters~18768=1|20% increased Toughness of Monsters in Area~19387=20|and they deal 5% more Damage~!might=5
s	4k/atlastrees/deliriumnode1	Familiar Shapes	Delirium	2	1	5% increased chance for Delirium Bosses~13901=5
N	4k/atlastrees/deliriousclusterjewelsorbs	Broken Crown	Delirium	2	1	Delirium Bosses have 15% chance to drop Cluster Jewels~17765=15
K	4k/atlastrees/deliriumnotable3	Who Else Is Here	Delirium	2	1	Delirium Bosses always follow you~19934=1|40% chance for an additional reward when one is slain~22535=40|Other Monsters count half as much towards rewards~17766=-50
s	4k/atlastrees/deliriumnode1	Bright Splinters	Delirium	2	1	5% increased Simulacrum Splinters~13829=5
N	4k/atlastrees/deliriumrewardicons	More Than One Face	Delirium	2	1	Mirrors have 10% chance for an additional reward type~13828=10
K	4k/atlastrees/deliriumnotable2	Run Through It	Delirium	2	1	Mirrors have 25% chance for an additional reward type~13828=25|The fog catches up twice as fast~13966=100
C	4k/atlastrees/simulacrumsplitersdrop	The Voice Behind the Glass	Delirium	2	9	Mirrors have 5% chance for 3 additional reward types~13971=5|Delirium Bosses have 50% chance to drop a Delirium Orb~17764=50|15% increased Simulacrum Splinters~13829=15
N	4k/atlastrees/deliriumnotable1	Orbs of the Dream	Delirium	2	1	30% increased chance for rewards to be Delirium Orbs~17763=30
s	4k/atlastrees/delvenode	Niko	Delve	2	1	Maps have +10% chance to contain Niko~20090=10
N	atlastrees/atlasnikosulphitenotable	Double Load	Delve	2	1	Maps have +25% chance to contain Niko~20090=25|12% chance to gather twice the Sulphite~13502=12
s	atlastrees/delvenode2	Yellow Seams	Delve	2	1	3% increased Sulphite found~13501=3
N	4k/atlastrees/delvenotable6	Claimed Veins	Delve	2	1	Veins have 15% chance to be guarded by an additional pack~14030=15
K	4k/wanderingpathkeystone	The Vein Fights Back	Delve	2	1	Veins have 75% chance to be guarded by an additional pack~14030=75|Maps contain 8 additional packs of Sulphite Golems~19394=8|20% increased Toughness of Monsters in Area~19387=20|and they deal 5% more Damage~!might=5
s	atlastrees/delvenode2	Company Below	Delve	2	1	Veins have 6% chance to be guarded by an additional pack~14030=6
N	4k/atlastrees/delvenotable3	Guarded Veins	Delve	2	1	Monsters of the Mine guard each vein and hold Sulphite~13944=1
K	4k/atlastrees/delvenotable2	Bad Air	Delve	2	1	Veins let out fumes that enrage Monsters~19949=1|Veins have 50% chance to be guarded by an additional pack~14030=50|120% increased Sulphite found~13501=120
s	atlastrees/delvenode2	Mixed Seam	Delve	2	1	3% increased Sulphite found~13501=3
N	4k/atlastrees/delvenotable4	Walking Stone	Delve	2	1	Maps contain 2 additional packs of Sulphite Golems~19394=2
K	4k/atlastrees/kalguurnotable7	Not for Niko	Delve	2	1	Veins give Ore instead of Sulphite~21188=1|The Ore is worth 30% of that Sulphite~21221=30|Maps contain 4 additional packs of Sulphite Golems~19394=4
C	4k/atlastrees/delvenotable1	The Mother Lode	Delve	2	7	100% increased Sulphite found~13501=100|60% chance to gather twice the Sulphite~13502=60|Maps contain 3 additional packs of Sulphite Golems~19394=3
N	4k/atlastrees/kalguurnotable3	Two Buckets	Delve	2	1	15% chance to gather twice the Sulphite~13502=15
s	4k/atlastrees/itemquantity	Item Quantity	The Cinder Marches	3	1	3% increased Quantity of Items found in The Cinder Marches~1041=3
s	4k/atlastrees/itemquantityandrarity	Item Rarity	The Cinder Marches	3	1	3% increased Rarity of Items found in The Cinder Marches~1246=3
N	4k/atlastrees/mapnotable4	Still Burning	The Cinder Marches	3	1	Maps of the Cinder Marches have 8% increased Pack Size~1026=8|Map Bosses there drop an additional Currency Item~13488=1
H		The Cinder Marches	The Cinder Marches	3	1	Holds the Eldritch Voidstone
s	4k/atlastrees/beyondnode1	Beyond Chance	Beyond	3	1	Maps have +10% chance to be affected by Beyond~16706=10
N	4k/atlastrees/beyondnotable2	Thin Places	Beyond	3	1	Maps have +25% chance to be affected by Beyond~16706=25|20% increased chance to open Beyond Portals~16708=20
s	4k/atlastrees/beyondnode1	Hungry Names	Beyond	3	1	6% increased chance for a Beyond Boss~16707=6
N	4k/atlastrees/beyondcrownnotable	Eaten Heart	Beyond	3	1	Slaying a Beyond Boss empowers you~20086=1
K	4k/atlastrees/beyondboss1	Three at the Door	Beyond	3	1	Beyond Bosses come three at a time~22534=1|They are enraged~19927=1|They drop 30% increased Tainted Currency~19928=30
s	4k/atlastrees/beyondnode1	More of Them	Beyond	3	1	4% increased Demon Pack Size~17045=4
N	4k/atlastrees/beyondnotable5	Wide Tear	Beyond	3	1	15% increased Demon Pack Size~17045=15
K	4k/atlastrees/beyondboss2	No Crown, Only Teeth	Beyond	3	1	50% increased chance to open Beyond Portals~16708=50|20% increased Demon Pack Size~17045=20|Beyond Bosses cannot appear~18765=1
s	4k/atlastrees/beyondnode1	Tainted Haul	Beyond	3	1	5% increased Tainted Currency~17014=5
N	4k/atlastrees/beyondnotable3	Marching Order	Beyond	3	1	10% increased Demon Pack Size~17045=10
K	4k/atlastrees/beyondboss3	Every Corpse a Door	Beyond	3	1	Rare Monsters open a Beyond Portal when slain~13880=1|15% increased chance to open Beyond Portals~16708=15
C	4k/atlastrees/thetangle4	Open on Every Side	Beyond	3	8	15% increased Demon Pack Size~17045=15|30% increased Tainted Currency~17014=30|Rare Demons drop an additional Currency Item~13882=1
N	4k/atlastrees/thetangle1	Drawn Together	Beyond	3	1	Portals gather the slain from 30% further away~13713=30
s	4k/atlastrees/ultimatumnode1	Ultimatum Chance	Ultimatum	3	1	Maps have +10% chance to contain an Ultimatum~19233=10
N	4k/atlastrees/ultimatumnotable1	Raised Stakes	Ultimatum	3	1	Maps have +25% chance to contain an Ultimatum~19233=25|Ultimatum rewards are one tier higher~19261=1
s	4k/atlastrees/ultimatumnode1	More to Kill	Ultimatum	3	1	4% increased Monsters in Ultimatums~19241=4
N	4k/atlastrees/ultimatumnotablemonsters2	Closing Walls	Ultimatum	3	1	Survival trials are 35% shorter~19249=-35
K	4k/atlastrees/gruelinggauntletkeystone	Thirteen	Ultimatum	3	1	Ultimatums last 13 rounds~19237=1|The Trialmaster chooses the modifiers~19238=1|20% chance for rewards to be doubled~19258=20
s	4k/atlastrees/ultimatumnode1	His Attention	Ultimatum	3	1	20% increased chance for the Trialmaster to appear~19263=20
N	4k/atlastrees/ultimatumnotable4	Paid Twice	Ultimatum	3	1	18% chance for rewards to be doubled~19258=18
K	4k/atlastrees/ultimatumnotable3	Call Him Out	Ultimatum	3	1	The Trialmaster is ten times as likely to appear~19263=900|Modifiers start one tier higher~19259=1|Ultimatum Monsters deal 40% more Damage~19288=40
s	4k/atlastrees/ultimatumnode1	Written Odds	Ultimatum	3	1	5% increased chance for Currency on Inscribed Ultimatums~19256=5
N	4k/atlastrees/ultimatumnotablecurrency	Signed Papers	Ultimatum	3	1	Catalysts can drop as Inscribed Ultimatums instead~19933=1
K	4k/atlastrees/ultimatumnotable5	Double or Nothing	Ultimatum	3	1	Ultimatum Monsters always inflict Ruin~19290=1|Rewards are one tier higher~19261=1|Ultimatum Monsters deal 20% more Damage~19288=20
C	4k/atlastrees/ultimatumnotable6	Nothing Left to Wager	Ultimatum	3	9	40% increased Monsters in Ultimatums~19241=40|Rewards are one tier higher~19261=1|Rewards have 40% chance to be doubled~19258=40
N	4k/atlastrees/ultimatumnotablestonecircle	Room to Move	Ultimatum	3	1	The circle grows by 3% each round~19262=3
s	atlastrees/newbreachnode	Breach Chance	Breach	3	1	Maps have +10% chance to contain a Breach~13510=10
N	4k/atlastrees/mapsadditionalbreaches	More Hands	Breach	3	1	Maps have +25% chance to contain a Breach~13510=25|Breaches contain an additional Rare Monster~13894=1
s	atlastrees/newbreachnode	Stitches	Breach	3	1	Unstable Breaches last 1 second longer~22601=1
N	atlastrees/newbreachnotable5	Clenched	Breach	3	1	Unstable Breaches enrage 2 additional Rare Monsters~22602=2
K	atlastrees/newbreachkeystoneunstable	Hold It Shut	Breach	3	1	All Breaches are Unstable~22591=1|Maps contain an additional Unstable Breach~5575=1|Breach Monsters have 50% increased Toughness~!brtough=50
s	atlastrees/newbreachnode	Quick Fingers	Breach	3	1	Breaches open and close 3% faster~13916=3
N	atlastrees/newbreachnotable7	Wide Reach	Breach	3	1	15% increased size of Breaches~13516=15
K	4k/atlastrees/breachnotable6	Race the Hand	Breach	3	1	Breaches open and close twice as fast~13916=100|30% increased size of Breaches~13516=30|Each Breach opened makes the next 15% faster and fuller~20633=15
s	atlastrees/newbreachnode	Warm Walls	Breach	3	1	5% increased Hiveblood~22587=5
N	atlastrees/newbreachnotable1	Soft Places	Breach	3	1	Hives have 30% more walls you can break~22593=30
K	atlastrees/newbreachkeystonehives	Under the Skin	Breach	3	1	Breaches open into Hives~22590=1|Hives have 3 additional waves~22597=3|Each wall you break makes them 10% tougher~22609=10
s	atlastrees/newbreachnode	Old Names	Breach	3	1	3% chance to meet a Breachlord twice~22600=3
N	atlastrees/newbreachnotable2	Knock First	Breach	3	1	Great Hands have 10% chance to call a Breachlord~17604=10
K	4k/atlastrees/xophfirenotable	Five Crowns	Breach	3	1	Every Breach holds its Breachlord~5577=1|35% chance to meet each of them twice~22600=35|Breach Monsters have 50% increased Toughness~!brtough=50
s	atlastrees/newbreachnode	Open Palms	Breach	3	1	6% increased chance for a Great Hand~18360=6
N	4k/atlastrees/breachnotable5	Something in It	Breach	3	1	Breaches hold 2 additional Clasped Hands~13518=2
K	4k/atlastrees/breachnotable7	Pick Its Pockets	Breach	3	1	Breaches hold 3 additional Great Hands~13519=3|No Breachlord comes~17022=1|20% reduced size of Breaches~13516=-20
C	4k/atlastrees/breachnotable4	The Hand Closes	Breach	3	10	Maps with a Breach, not a Hive, have 35% chance to contain 2 more~17606=35|25% increased number of Breach Monsters~5579=25|Breach Monsters deal 20% more Damage~!brmight=20
N	atlastrees/newbreachnotable3	Second Knock	Breach	3	1	Breaches have 20% chance to be followed by another~17605=20
s	4k/atlastrees/alvanode	Alva	Incursion	3	1	Maps have +10% chance to contain Alva~20088=10
N	4k/atlastrees/alvanotable2	One More Door	Incursion	3	1	Maps have +25% chance to contain Alva~20088=25|Alva opens an additional Incursion~17327=1
s	atlastrees/alvanode2	Lost Goods	Incursion	3	1	8% increased Quantity of Items found in Incursions~13870=8
N	4k/atlastrees/alvanotable3	Borrowed Time	Incursion	3	1	Kills give twice as much time in Incursions~13868=1
K	4k/atlastrees/vaalnotable1	Every Second Paid For	Incursion	3	1	All Incursion packs are Magic and can hold Rare Monsters~13888=100|80% increased Incursion Pack Size~15726=80|40% increased Quantity of Items found in Incursions~13870=40
s	atlastrees/alvanode2	Fine Masonry	Incursion	3	1	Architects have 8% chance to drop an Incursion Rare~14000=8
N	atlastrees/atlasalvanotable	Both Rooms	Incursion	3	1	Slaying an Architect also upgrades the other one's room~13887=1
K	4k/atlastrees/vaalnotable2	Two Masters	Incursion	3	1	Architects are always possessed~14032=100|They drop 10 Incursion Rares~13869=10|25% chance for an additional room upgrade~13886=25
s	atlastrees/alvanode2	Better Plans	Incursion	3	1	5% chance for an additional room upgrade~13886=5
N	4k/atlastrees/alvanotable4	Cursed Treasure	Incursion	3	1	Rooms hold cursed treasure~20092=1
K	4k/atlastrees/vaalcluster	The Copied City	Incursion	3	1	The last Architect can leave a copy of your Temple~19996=1|100% increased Incursion Pack Size~15726=100|A hunter follows you through them~13941=1
C	atlastrees/merccyaxan	The City Stands	Incursion	3	8	Alva opens 3 additional Incursions~17327=3|60% chance for an additional room upgrade~13886=60|Architects drop 8 Incursion Rares~13869=8
N	atlastrees/mercint	They Followed Us	Incursion	3	1	Maps contain 4 additional packs from the Incursions~19911=4
s	atlastrees/scryingorbnode	Careful Hands	The Deck	-1	1	Cards have 2% chance to not lose a use~!keep=2
N	4k/streamofconsciousnesskeystone	Marked Corners	The Deck	-1	1	Rare and Unique cards are dealt 25% more often~!rare=25
s	atlastrees/scryingorbnode	Mythic Cards	The Deck	-1	1	Deals have +5% chance to bring a Mythic card~!mythic=5
N	atlastrees/scryingorbnotable	Kept Up the Sleeve	The Deck	-1	1	The rarest card of a land stays when you deal new ones~!hold=1
K	4k/twistoffatekeystone	Held Breath	The Deck	-1	1	Mythic cards can be used one more time~!use3=1|Maps played with them do not count towards a deal~!mute=1
s	atlastrees/scryingorbnode	Second Suit	The Deck	-1	1	Rare cards have 3% increased effect~!eff1=3
N	4k/atlastrees/newatlaskeystone3	Loose Shuffle	The Deck	-1	1	Magic cards can be used one more time~!use0=1
K	atlastrees/potluckkeystone	The Long Shuffle	The Deck	-1	1	Four cards are dealt to each land~!lie=1|A new deal is earned 3 Maps later~!every=3
s	atlastrees/scryingorbnode	Third Suit	The Deck	-1	1	Unique cards have 3% increased effect~!eff2=3
N	atlastrees/twinprophecykeystone	Echoed Hand	The Deck	-1	1	Cards have 15% chance to not lose a use~!keep=15
K	4k/captivatedinterestkeystone	Two Cards, One Map	The Deck	-1	1	Another card of the land works on the Map you open~!pair=1|Both lose two uses~!double=1
s	atlastrees/scryingorbnode	First Suit	The Deck	-1	1	Magic cards have 3% increased effect~!eff0=3
N	4k/singularfocuskeystone	Short Count	The Deck	-1	1	A new deal is earned every 9 Maps instead of 10~!every=-1
K	4k/atlastrees/luciddreams	Burnt After Reading	The Deck	-1	1	Cards have 40% increased effect~!eff=40|Each is used up at once, nothing can keep it~!once=1
C	4k/atlastrees/atlasmemoriesnotablememorytears	The Dealer Stands Up	The Deck	-1	10	Every eighth deal brings a Mythic card~!eighth=1|All cards have 25% increased effect~!eff=25
s	cube	Reliquary Chance	The Hollow	-1	1	Maps have +2% chance to contain the Hollow Reliquary~!hchance=2
N	4k/atlastrees/strongboxcelestial	It Follows the Cards	The Hollow	-1	1	Maps with a card have +6% chance to contain the Hollow Reliquary~!hcard=6
s	4k/atlastrees/necropolisnode	Hollow Shards	The Hollow	-1	1	3% increased Hollow Shards dropped~!hshards=3
N	atlastrees/mercrucksack	Heavy Pockets	The Hollow	-1	1	15% increased Hollow Shards dropped~!hshards=15
K	4k/atlastrees/shadowshaping	Drawn to Its Own	The Hollow	-1	1	Maps with a Mythic card always contain the Hollow Reliquary~!hmythic=100|25% reduced Hollow Shards dropped~!hshards=-25
s	cube	Marked Ones	The Hollow	-1	1	3% increased number of Hollowed~!hollowed=3
N	4k/atlastrees/synthesisnotable1	They Remember You	The Hollow	-1	1	12% increased number of Hollowed~!hollowed=12
K	4k/atlastrees/necropoliskeystone1	The Hollow Hunt	The Hollow	-1	1	50% increased number of Hollowed~!hollowed=50|20% increased Hollow Shards dropped~!hshards=20|25% increased Toughness of Monsters in Area~19387=25|and they deal 8% more Damage~!might=8
s	4k/atlastrees/necropolisnode	Paid in Shards	The Hollow	-1	1	2% increased Hollow Shards dropped~!hshards=2
N	4k/atlastrees/necropolisnotable5	Tallied	The Hollow	-1	1	8% increased number of Hollowed~!hollowed=8|8% increased Hollow Shards dropped~!hshards=8
K	4k/danceofdestructkeystone	Danger Money	The Hollow	-1	1	60% increased Hollow Shards dropped~!hshards=60|30% reduced number of Hollowed~!hollowed=-30
C	4k/atlastrees/atlasmemoriesnotableignorance	The Cube Answers	The Hollow	-1	10	Maps have +25% chance to contain the Hollow Reliquary~!hchance=25|50% increased Hollow Shards dropped~!hshards=50|30% increased number of Hollowed~!hollowed=30
s	4k/atlastrees/mapbossnode	Boss Rarity	The Wardens	-1	1	5% increased Rarity of Items dropped by Map Bosses~13766=5
N	4k/atlastrees/mapbossnotable1	Light Sleepers	The Wardens	-1	1	A call is ready after 2 finished Tier 16 maps instead of 3~!call=-1
s	4k/atlastrees/bossmapdrops	Heavier Purse	The Wardens	-1	1	Guardians drop 5% increased Quantity of Items~!gquant=5
N	4k/atlastrees/mapbossnotable2	Second Wind	The Wardens	-1	1	Guardians drop 8 additional Currency Items~!gcoin=8
K	4k/siruskeystone	Never Quite Dead	The Wardens	-1	1	Calls have 50% chance to not be used up~!gkeep=50|Guardians have 50% increased Toughness~!gtough=50|Map Bosses drop 5 additional Scarabs~14002=5000
s	4k/atlastrees/mapbossnode	Bodyguards	The Wardens	-1	1	Map Bosses have 4% chance to be guarded by a Rogue Exile~16022=4
N	4k/atlastrees/anarchynotable1	Tribute to the Court	The Wardens	-1	1	Map Bosses have 50% chance to drop an additional Scarab~14002=500
K	4k/atlastrees/destructiveplay	A Court of Killers	The Wardens	-1	1	Map Bosses have 80% chance to be guarded by Rogue Exiles~16022=80|They drop 7 additional Scarabs~14002=7000|and are always surrounded by Spirits~15728=100
s	4k/atlastrees/bossmapdrops	Worth the Walk	The Wardens	-1	1	Map Bosses have 4% increased Quantity of Items dropped~5019=4
N	4k/atlastrees/eldershapernotable3	Uniques of Note	The Wardens	-1	1	Map Bosses have 30% chance to drop an additional Unique Item~14003=300
K	4k/atlastrees/theseventhgate	Straight to the Throne	The Wardens	-1	1	Maps hold no Monsters of their own but the Boss~1048=1|and no other content~20235=1|Map Bosses drop 12 additional Scarabs~14002=12000|and an additional Divination Card~13763=1000
C	4k/ubermavenkeystone	Two Thrones	The Wardens	-1	10	Map Bosses come in pairs~984=1|Each drops an additional Unique Item~14003=1000|and 2 additional Currency Items~13488=2
s	4k/atlastrees/itemquantityandrarity	Rarity	The Faces	-1	1	2% increased Rarity of Items found in Maps~1246=2
N	4k/atlastrees/atlasdifficultmonstersnotable	Grown Into It	The Faces	-1	1	8% increased Quantity of Items found in Maps~1041=8|6% increased Toughness of Monsters in Area~19387=6
s	4k/atlastrees/modifiertier	Under Pressure	The Faces	-1	1	3% increased Rarity of Items found in Maps~1246=3
N	4k/atlastrees/atlasmapmodgenericnotable	One More Scar	The Faces	-1	1	15% increased Quantity of Items found in Maps~1041=15|15% increased Toughness of Monsters in Area~19387=15
K	4k/wrathofthecosmoskeystone	Worn Without Fear	The Faces	-1	1	Rare Monsters have 2 additional Modifiers~16279=2|20% increased Quantity of Items found in Maps~1041=20|20% increased Toughness of Monsters in Area~19387=20|and they deal 15% more Damage~!might=15
s	4k/atlastrees/itemquantity	Full Halls	The Faces	-1	1	1% increased Pack Size in Maps~1026=1
N	4k/atlastrees/raremonstersnotable	Familiar Dead	The Faces	-1	1	Maps contain 2 additional Rare packs~5173=2
K	4k/unspeakablehorrorkeystone	One Door	The Faces	-1	1	Maps have a single Portal~16286=1|20% increased Pack Size~1026=20|30% increased Quantity of Items found~1041=30
s	4k/atlastrees/itemquantityandrarity	Second Skin	The Faces	-1	1	2% increased Rarity of Items found in Maps~1246=2
N	4k/atlastrees/newatlaskeystone4	Watched by Crowds	The Faces	-1	1	Maps contain 3 additional Magic packs~5172=3
K	4k/atlastrees/meticulousappraiser	Bare Face	The Faces	-1	1	Rare Monsters have 60% chance to be Possessed~20618=60|20% increased Quantity of Items found in Maps~1041=20|30% increased Toughness of Monsters in Area~19387=30|and they deal 10% more Damage~!might=10
C	4k/shaperandelderkeystone	All Eight at Once	The Faces	-1	10	25% increased Quantity of Items found in Maps~1041=25|15% increased Pack Size~1026=15|The Eight Faces you hold have twice their effect~!faces=1
N	4k/atlastrees/shrines	The Pilgrim's Face	Shrines	-1	1	Maps contain an additional Shrine~2507=1|Shrines grant a random additional effect~5804=1
N	4k/atlastrees/tormentnotable1	The Weeping Face	Spirits	-1	1	Maps are haunted by an additional Tormented Graverobber~9539=1|Rarer Spirits are more common~20822=1
N	4k/atlastrees/strongboxnotable1	The Locksmith's Face	Strongboxes	-1	1	Maps contain an additional Strongbox~2506=1|Strongboxes are at least Rare~14053=1
N	4k/atlastrees/anarchynotable2	The Outlaw's Face	Rogue Exiles	-1	1	Maps contain an additional Rogue Exile~5711=1|Rogue Exiles drop an additional Jewel~5185=1
N	4k/atlastrees/harbingernotable1	The Messenger's Face	Harbingers	-1	1	Maps contain an additional Harbinger~6419=1|Harbingers' Currency Shards are lucky~13815=1
N	4k/atlastrees/ultimatumnotabledivinationcards	The Gambler's Face	Divination Cards	-1	1	20% increased Divination Cards found in Maps~8894=20|Map Bosses have 10% chance to drop an additional Divination Card~13763=100
N	4k/atlastrees/vaalsideareas	The Doll's Face	Vaal Areas	-1	1	Maps contain an additional pack of Vaal Monsters~9511=1|Rare Monsters have 5% chance to shatter into four copies when slain~20811=5
N	4k/atlastrees/scarabnotable1	The Scribe's Face	Scarabs	-1	1	15% increased Scarabs found in Maps~19994=15|Rare Monsters drop 5% increased Scarabs for each Modifier~20182=5
s	4k/atlastrees/legionpacksize	Crowded Road	The Long Roads	-1	1	1% increased Pack Size~1026=1
s	4k/atlastrees/strongboxcurrency	Toll Road	The Long Roads	-1	1	3% increased Gold found in Maps~20961=3
N	4k/atlastrees/kalguurnotable3	Pay at the Gate	The Long Roads	-1	1	12% increased Gold found in Maps~20961=12
N	4k/atlastrees/themaven1	Both Edges	The Faces	-1	1	10% increased Quantity of Items found in Maps~1041=10|12% increased Toughness of Monsters in Area~19387=12
N	4k/atlastrees/thetangle3	Hired Knives	The Wardens	-1	1	Map Bosses have 12% chance to be guarded by a Rogue Exile~16022=12
N	4k/atlastrees/mapnotable2	Heavier Ink	The Long Roads	-1	1	3% increased effect of Modifiers on your Maps~10959=3
s	4k/atlastrees/itemquantityandrarity	Pale Road	The Long Roads	-1	1	2% increased Rarity of Items found in Maps~1246=2
s	4k/atlastrees/itemquantity	Long Road	The Long Roads	-1	1	1% increased Quantity of Items found in Maps~1041=1
N	4k/atlastrees/atlasmemoriesnotablezanamemorymaps	Worth Remembering	The Long Roads	-1	1	Completed Maps have 3% chance to drop a Scrying Orb~23222=3
N	4k/atlastrees/legionnotable3	Long Columns	The Long Roads	-1	1	4% increased Pack Size~1026=4
N	4k/atlastrees/ultimatumnotableuniqueitems	Gleam in the Dark	The Long Roads	-1	1	12% increased Rarity of Items found in Maps~1246=12
N	4k/atlastrees/kiracnotable2	Broken In	The Long Roads	-1	1	4% increased Quantity of Items found in Maps~1041=4
N	4k/atlastrees/atlasmemoriesnotablememorytears	One More Look	The Deck	-1	1	Once in each deal, you can exchange one card for another~!swap=1
s	atlastrees/scryingorbnode	Mythic Cards	The Deck	-1	1	Deals have +3% chance to bring a Mythic card~!mythic=3
N	atlastrees/potluckkeystone	Empty Hand	The Deck	-1	1	Maps finished without a card count twice towards a deal~!plain=1|No more than 2 Maps of each deal~!plaincap=2
s	atlastrees/scryingorbnode	Second Suit	The Deck	-1	1	Rare cards have 2% increased effect~!eff1=2
N	atlastrees/twinprophecykeystone	Never the Same Table	The Deck	-1	1	A card has 10% increased effect if the last one was from another land~!alter=10
s	atlastrees/scryingorbnode	Third Suit	The Deck	-1	1	Unique cards have 2% increased effect~!eff2=2
P	4k/captivatedinterestkeystone	Dealt Face Down	The Deck	-1	2	Deals have +20% chance to bring a Mythic card~!mythic=20|You cannot see what other cards are until you play them~!blind=1
s	atlastrees/scryingorbnode	First Suit	The Deck	-1	1	Magic cards have 2% increased effect~!eff0=2
P	4k/atlastrees/newatlaskeystone3	Burn the Leftovers	The Deck	-1	2	A new deal is earned 2 Maps sooner~!every=-2|You lose every card you did not play when a new deal comes~!burn=1
N	4k/atlastrees/atlasmemoriesnotableignorance	Longer Shadow	The Hollow	-1	1	Each Map without the Hollow Reliquary gives the next +1% chance~!hwait=1|Up to +10%, gone once it appears~!hwaitcap=10
s	cube	Hollow Shards	The Hollow	-1	1	2% increased Hollow Shards dropped~!hshards=2
N	4k/atlastrees/strongboxcelestial	The Last to Fall	The Hollow	-1	1	The last Hollowed of a Map drops twice as many Hollow Shards~!hlast=1
s	cube	Marked Ones	The Hollow	-1	1	2% increased number of Hollowed~!hollowed=2
N	4k/atlastrees/synthesisnotable1	Someone Answers	The Hollow	-1	1	Every 5th Hollowed slain calls another~!hcall=5|Up to 4 times in a Map~!hcallcap=4
s	cube	Paid in Shards	The Hollow	-1	1	2% increased Hollow Shards dropped~!hshards=2
P	4k/atlastrees/necropoliskeystone1	Thick Shells	The Hollow	-1	2	20% increased Hollow Shards dropped~!hshards=20|Hollowed have 60% increased Toughness~!htough=60
P	4k/danceofdestructkeystone	They Hit Back	The Hollow	-1	2	15% increased number of Hollowed~!hollowed=15|Hollowed deal 40% more Damage~!hmight=40
N	4k/shaperandelderkeystone	Old Gods, New Skin	The Faces	-1	1	2 Rare Monsters in each Map are Touched by a god~20682=2
s	4k/atlastrees/itemquantityandrarity	Full Halls	The Faces	-1	1	1% increased Pack Size in Maps~1026=1
N	4k/unspeakablehorrorkeystone	Broken Mirror	The Faces	-1	1	Maps contain an additional pack with mirrored Rare Monsters~5169=1
N	4k/atlastrees/meticulousappraiser	Cracked Masks	The Faces	-1	1	Magic Items have 3% chance to drop Fractured~13787=30
s	4k/atlastrees/itemquantityandrarity	Under Pressure	The Faces	-1	1	2% increased Rarity of Items found in Maps~1246=2
P	4k/atlastrees/newatlaskeystone4	Every Mouth Bites	The Faces	-1	2	40% increased Rarity of Items found in Maps~1246=40|Magic Monsters have an additional Modifier~22331=1|12% increased Toughness of Monsters in Area~19387=12|and they deal 8% more Damage~!might=8
P	4k/atlastrees/raremonstersnotable	Masks on the Wall	The Faces	-1	2	Maps contain 3 additional Rare packs~5173=3|20% increased Toughness of Monsters in Area~19387=20|and they deal 5% more Damage~!might=5
s	4k/atlastrees/mapbossnode	Heavier Purse	The Wardens	-1	1	Guardians drop 4% increased Quantity of Items~!gquant=4
N	4k/atlastrees/eldershapernotable3	A Trail of Crowns	The Wardens	-1	1	Each Guardian slain gives the next 6% increased Quantity of Items~!gchain=6|Up to 30%, lost when one defeats you~!gchaincap=30
s	4k/atlastrees/mapbossnode	Boss Rarity	The Wardens	-1	1	4% increased Rarity of Items dropped by Map Bosses~13766=4
N	4k/atlastrees/theseventhgate	Fortunes of the Court	The Wardens	-1	1	Map Bosses have 40% chance to drop an additional Divination Card~13763=400
s	4k/atlastrees/mapbossnode	Bodyguards	The Wardens	-1	1	Map Bosses have 3% chance to be guarded by a Rogue Exile~16022=3
N	4k/atlastrees/mapbossnotable2	Unfinished Business	The Wardens	-1	1	A Guardian that defeats you can be called once more for free~!gretry=1
s	4k/atlastrees/mapbossnode	Worth the Walk	The Wardens	-1	1	Map Bosses have 3% increased Quantity of Items dropped~5019=3
P	4k/atlastrees/anarchynotable1	Old Crowns	The Wardens	-1	2	40% increased Rarity of Items dropped by Map Bosses~13766=40|They have 10% chance to drop an additional Unique Item~14003=100|They have 50% increased Toughness~!btough=50
P	4k/ubermavenkeystone	Two at the Call	The Wardens	-1	2	Each call brings two Guardians at once~!gpair=1|The next one is ready 2 Maps later~!call=2
s	atlastrees/essencenode2	Higher Purity	Essence	0	1	Essences have 2% chance to be one tier higher~13884=2|Maps have +11% chance to contain an additional Essence~15734=11
N	4k/atlastrees/synthesisnotable2	Steady Hand	Essence	0	1	Corrupting a prison always raises or transforms its Essences~19906=1
s	atlastrees/essencenode2	Grown In	Essence	0	1	Imprisoned Monsters have 3% chance to drop a Rare Item with an Essence Modifier~13785=3|Maps have +11% chance to contain an additional Essence~15734=11
N	4k/atlastrees/essencenotable3	Cracked Choir	Essence	0	1	Freeing a Monster has 10% chance to give another one an Essence~20634=10
s	atlastrees/essencenode2	Echo in the Glass	Essence	0	1	2% chance for 3 additional Essences~15733=2|Maps have +11% chance to contain an additional Essence~15734=11
N	4k/atlastrees/harbingernotable3	Crowded Cell	Essence	0	1	Imprisoned Monsters have 10% chance to hold an additional Essence~13786=10|Essences have 4% chance to be one tier higher~13884=4
s	atlastrees/essencenode2	Stained Glass	Essence	0	1	+2% chance for a prison to hold an Essence of Corruption~9957=2|Maps have +11% chance to contain an additional Essence~15734=11
P	4k/atlastrees/ruinouswagerkeystone	One Voice	Essence	0	2	Imprisoned Monsters hold an additional Essence~5581=1|Corrupting a prison makes all its Essences the same~19992=1|20% increased Toughness of Monsters in Area~19387=20|and they deal 5% more Damage~!might=5
P	4k/atlastrees/overloadedcircuits	Thin Walls	Essence	0	2	Maps contain 2 additional Essences~4961=2|15% increased Toughness of Monsters in Area~19387=15|and they deal 10% more Damage~!might=10
s	4k/atlastrees/bestiarynode1	Red Beasts	Beasts	0	1	+3% chance for an additional red Beast~13893=3|Maps have +11% chance to contain Einhar~20087=11
N	4k/atlastrees/bestiarynotable4	Marked Trail	Beasts	0	1	Maps with Einhar contain an additional red Beast from the Wilds~12499=1
s	4k/atlastrees/bestiarynode1	Strong Rope	Beasts	0	1	2% chance to capture a Beast twice~14033=2|Maps have +11% chance to contain Einhar~20087=11
N	4k/atlastrees/bestiarynotable5	Einhar's Satchel	Beasts	0	1	Map Bosses have 10% chance to drop a Bestiary Scarab~19959=10
s	4k/atlastrees/bestiarynode1	Clean Cut	Beasts	0	1	2% chance for Beasts not to be used up at the Blood Altar~19988=2|Maps have +11% chance to contain Einhar~20087=11
N	4k/atlastrees/bestiarybosses2	Older and Meaner	Beasts	0	1	Red Beasts have an additional Modifier~19986=1|+10% chance for an additional red Beast~13893=10
s	4k/atlastrees/bestiarynode1	Small Game	Beasts	0	1	Einhar tracks 1 additional yellow Beast~15741=1|Maps have +11% chance to contain Einhar~20087=11
P	4k/atlastrees/bestiarybosses1	Out of Sand and Stone	Beasts	0	2	Maps with Einhar contain an additional red Beast from the Sands~12500=1|and another from the Caverns~12501=1|25% increased Toughness of Monsters in Area~19387=25|and they deal 8% more Damage~!might=8
P	4k/atlastrees/bestiarynotable1	Scent of Blood	Beasts	0	2	Red Beasts have 15% chance to appear in pairs~13856=15|11% chance to capture a Beast twice~14033=11|15% increased Toughness of Monsters in Area~19387=15|and they deal 10% more Damage~!might=10
s	4k/atlastrees/ritualnode1	Open Palm	Ritual	0	1	3% increased number of Favours offered~19909=3|Maps have +11% chance to contain Ritual Altars~14254=11
N	4k/atlastrees/ritualnotable1	A Longer Table	Ritual	0	1	12% increased number of Favours offered~19909=12
s	4k/atlastrees/ritualnode1	Old Runes	Ritual	0	1	5% more likely to meet the rarest Ritual runes~14257=5|Maps have +11% chance to contain Ritual Altars~14254=11
N	4k/atlastrees/ritual	The Deep Runes	Ritual	0	1	40% more likely to meet the rarest Ritual runes~14257=40|Ritual Monsters appear 10% faster~17770=10
s	4k/atlastrees/ritualnode1	Heavy Bowl	Ritual	0	1	2% increased Tribute from Rituals~14255=2|Maps have +11% chance to contain Ritual Altars~14254=11
N	4k/atlastrees/necropolisnotable1	Grave Goods	Ritual	0	1	An additional Corpse lies ready at the Altars~22541=1
s	4k/atlastrees/ritualnode1	Soon Enough	Ritual	0	1	Deferred Favours return 3% sooner~17774=3|Maps have +11% chance to contain Ritual Altars~14254=11
P	4k/atlastrees/immutabledogma	Borrowed Time	Ritual	0	2	Deferred Favours return 60% sooner~17774=60|Deferring Favours costs 50% more Tribute~17775=50
s	4k/atlastrees/ritualnode1	Quick Hands	Ritual	0	1	Ritual Monsters appear 4% faster~17770=4|Maps have +11% chance to contain Ritual Altars~14254=11
P	4k/atlastrees/wheelofdisablingritual	The First Offer Is the Last	Ritual	0	2	Rituals grant 40% increased Tribute~14255=40|25% fewer Favours are offered~19909=-25
s	4k/atlastrees/harvestnode	Old Seed	Harvest	0	1	4% increased chance for seeds of the third tier~17652=4|Maps have +11% chance to contain The Sacred Grove~13520=11
N	4k/atlastrees/harvestnotable6	Second Spring	Harvest	0	1	Seeds of the first tier have 40% chance to grow into the second~17075=40
s	4k/atlastrees/harvestnode	Pressed Twice	Harvest	0	1	Lifeforce has 2% chance to drop twice~17651=2|Maps have +11% chance to contain The Sacred Grove~13520=11
N	4k/atlastrees/atlasharvestlifeforceduplicated	Overgrown	Harvest	0	1	Seeds have 12% chance to grow an additional Monster~13522=12|Lifeforce has 5% chance to drop twice~17651=5
s	4k/atlastrees/harvestnode	Lifeforce	Harvest	0	1	3% increased Lifeforce dropped in Maps~16884=3|Maps have +11% chance to contain The Sacred Grove~13520=11
N	4k/atlastrees/harvestnotable4	Footsteps in the Rows	Harvest	0	1	The ruler of the Grove is 60% more likely to appear~13832=60
s	4k/atlastrees/harvestnode	Extra Beds	Harvest	0	1	+4% chance for an additional Harvest~16956=4|Maps have +11% chance to contain The Sacred Grove~13520=11
P	4k/atlastrees/necropolisnotable6green	Hard Bark	Harvest	0	2	25% increased Lifeforce dropped in Maps~16884=25|Harvest Monsters have 40% more Life~15981=40
s	4k/atlastrees/harvestnode	Crowded Rows	Harvest	0	1	Seeds have 3% chance to grow their Monsters twice~17650=3|Maps have +11% chance to contain The Sacred Grove~13520=11
P	4k/atlastrees/croprotation	Leave One Row Standing	Harvest	0	2	The other crop has 25% chance not to wither~13528=25|15% increased Toughness of Monsters in Area~19387=15|and they deal 10% more Damage~!might=10
s	4k/atlastrees/legionnode1	Loose Straps	Legion	1	1	Legion Monsters and Chests have 3% chance to drop an additional Splinter~13720=3|Maps have +11% chance to contain a Legion Encounter~13727=11
N	4k/atlastrees/legionnotable4	Emblems in the Dust	Legion	1	1	Splinters have 0.2% chance to drop as an Emblem~13485=20
s	4k/atlastrees/legionnode1	Close Ranks	Legion	1	1	2% increased Legion Pack Size~17738=2|Maps have +11% chance to contain a Legion Encounter~13727=11
N	atlastrees/mercenaryfighting	Officers First	Legion	1	1	Legions contain an additional Sergeant~13950=1|Sergeants drop 50% increased Rarity of Items~17737=50
s	4k/atlastrees/legionnode1	A Longer Breath	Legion	1	1	4% increased Legion duration~13718=4|Maps have +11% chance to contain a Legion Encounter~13727=11
N	4k/atlastrees/legionnotable5	Frost in the Joints	Legion	1	1	Frozen Legion Monsters take 25% increased Damage~13719=25
s	4k/atlastrees/legionnode1	Rank and Title	Legion	1	1	4% increased chance for a General~13715=4|Maps have +11% chance to contain a Legion Encounter~13727=11
P	4k/unifiedfrontkeystone	Worth the Killing	Legion	1	2	Monsters that carry a reward have 25% chance to carry 2 more~17782=25|They have 25% more Life for each reward~17783=25
s	4k/atlastrees/legionnode1	Spoils	Legion	1	1	Legion Monsters have 4% chance to drop their Splinters twice~17713=4|Maps have +11% chance to contain a Legion Encounter~13727=11
P	4k/atlastrees/legionpacksize	Short Truce	Legion	1	2	Legion Monsters and Chests have 20% chance to drop their Splinters twice~16102=20|30% reduced Legion duration~13718=-30
s	4k/atlastrees/expeditionnode1	Spare Powder	Expedition	1	1	3% increased number of Explosives~14540=3|Maps have +11% chance to contain an Expedition~14936=11
N	4k/atlastrees/expeditiondannig	Buried Deeper	Expedition	1	1	Expeditions contain 8 additional Chests~14838=8
s	4k/atlastrees/expeditionnode1	Runic Graves	Expedition	1	1	4% increased number of Runic Monsters~14830=4|Maps have +11% chance to contain an Expedition~14936=11
N	4k/atlastrees/expeditiontujen	A Merchant's Memory	Expedition	1	1	60% increased quantity of reroll Currency~14835=60
s	4k/atlastrees/expeditionnode1	Written Down	Expedition	1	1	12% increased chance to drop Logbooks~14668=12|Maps have +11% chance to contain an Expedition~14936=11
N	4k/atlastrees/expeditionnotable3	Half Awake	Expedition	1	1	Expedition Monsters rise with 25% of their Life missing~17789=25
s	4k/atlastrees/expeditionnode1	Longer Reach	Expedition	1	1	4% increased distance between Explosives~14801=4|Maps have +11% chance to contain an Expedition~14936=11
P	4k/atlastrees/kalguurkeystone	The Captain's Share	Expedition	1	2	Expeditions contain 6 additional Chests of the finest kind~14831=6|15% increased Toughness of Monsters in Area~19387=15|and they deal 10% more Damage~!might=10
s	4k/atlastrees/expeditionnode1	Fine Print	Expedition	1	1	Remnants have 3% chance for an additional suffix~14799=3|Maps have +11% chance to contain an Expedition~14936=11
P	4k/atlastrees/extremearchaeology	The Stones Still Talk	Expedition	1	2	Expeditions contain 2 additional Remnants~14935=2|20% increased Toughness of Monsters in Area~19387=20|and they deal 5% more Damage~!might=5
s	4k/atlastrees/heistnotable1	Loose Plans	Heist	1	1	4% increased Blueprints from Caches~13914=4|Maps have +11% chance to contain Smuggler's Caches~13897=11
N	4k/atlastrees/heistrobot	Written Between the Lines	Heist	1	1	Blueprints have 40% chance to drop with an additional reward~22376=40
s	4k/atlastrees/heistnotable1	Work Offered	Heist	1	1	4% increased chance to find Contracts~17809=4|Maps have +11% chance to contain Smuggler's Caches~13897=11
N	4k/atlastrees/heistjobrequirements2	Steady Work	Heist	1	1	Contracts are 50% more likely to need a level 4 job~17799=50|and 20% more likely to hold a high value target~17804=20
s	4k/atlastrees/heistnotable1	One More Crate	Heist	1	1	3% chance for an additional Smuggler's Cache~17807=3|Maps have +11% chance to contain Smuggler's Caches~13897=11
N	4k/atlastrees/allhands	Paid at Every Door	Heist	1	1	Each Cache opened adds 8% more Rogue's Markers to the next~17815=8
P	4k/atlastrees/boldundertaking	Too Many Witnesses	Heist	1	2	55% chance for an additional Smuggler's Cache~17807=55|20% increased Toughness of Monsters in Area~19387=20|and they deal 5% more Damage~!might=5
P	4k/granddesignkeystone	The Whole Map or Nothing	Heist	1	2	Blueprints have 20% chance to drop fully revealed~13898=20|30% reduced Blueprints from Caches~13914=-30
s	4k/atlastrees/junnode1	Loose Tongues	Betrayal	1	1	12% increased Intelligence gained~13962=12|Maps have +11% chance to contain Jun~20089=11
N	atlastrees/atlasjunnotable	Jun's Keepsake	Betrayal	1	1	Map Bosses have 10% chance to drop a Betrayal Scarab~19960=10
s	4k/atlastrees/junnode1	Veiled Items	Betrayal	1	1	Targets have 3% chance to drop a Veiled Item~13963=3|Maps have +11% chance to contain Jun~20089=11
N	4k/atlastrees/junnotable5	Broken Blades	Betrayal	1	1	Veiled Items have 15% chance to drop with a Fractured Modifier~22509=15
s	4k/atlastrees/junnode1	Dead Men's Boots	Betrayal	1	1	Executed targets have 2% chance to gain an additional rank~13924=2|Maps have +11% chance to contain Jun~20089=11
N	atlastrees/junnode2	Last Words	Betrayal	1	1	Executed targets give 4 Intelligence~21600=4
s	4k/atlastrees/junnode1	Easy Terms	Betrayal	1	1	4% increased chance for targets to offer Items~13879=4|Maps have +11% chance to contain Jun~20089=11
P	4k/atlastrees/mastersnotable2	Dressed to Kill	Betrayal	1	2	Targets have an additional upgrade~20093=1|and drop 16% increased Rarity of Items for each one they carry~20094=16|15% increased Toughness of Monsters in Area~19387=15|and they deal 10% more Damage~!might=10
P	4k/atlastrees/necropoliskeystone2	Every Chair Taken	Betrayal	1	2	Syndicate leaders are 80% more likely to join a Betrayal~15759=80|20% increased Toughness of Monsters in Area~19387=20|and they deal 5% more Damage~!might=5
s	4k/atlastrees/blightnode1	Rotten Core	Blight	2	1	Blighted Monsters take 3% increased Damage~17744=3|Maps have +11% chance to contain a Blight Encounter~13871=11
N	4k/atlastrees/blightinfectedmap	Spores on the Wind	Blight	2	1	A finished Blight leaves its breath on the Map~21060=1|Maps found after it have 30% chance to be Blighted~21059=30
s	4k/atlastrees/blightnode1	Blighted Chests	Blight	2	1	Lanes have +4% chance for an additional Chest~13874=4|Maps have +11% chance to contain a Blight Encounter~13871=11
N	4k/atlastrees/bightichorpumptower	What It Swallowed	Blight	2	1	Blight Bosses have 25% chance to leave a Chest when slain~17749=25
s	4k/atlastrees/blightnode1	Cheap Timber	Blight	2	1	2% reduced cost of Towers~10261=-2|Maps have +11% chance to contain a Blight Encounter~13871=11
N	4k/atlastrees/blightnotable6	Fat Spores	Blight	2	1	Blighted Monsters drop 30% increased Quantity of Items~22508=30
s	4k/atlastrees/blightnode1	Thicker Sap	Blight	2	1	Oils have 2% chance to be one tier higher~13757=2|Maps have +11% chance to contain a Blight Encounter~13871=11
P	4k/atlastrees/scarableaguesblight	Double Cluster	Blight	2	2	Blight Chests have 20% chance to drop their rewards twice~13826=200|20% increased Toughness of Monsters in Area~19387=20|and they deal 5% more Damage~!might=5
s	4k/atlastrees/blightnode1	Thick Growth	Blight	2	1	2% more Blight Pack Size~13919=2|Maps have +11% chance to contain a Blight Encounter~13871=11
P	4k/atlastrees/blightnotable3	Something Down the Lane	Blight	2	2	Up to 2 additional Bosses walk the lanes~13872=2|Blight Bosses have 15% chance to leave a Chest when slain~17749=15|They have 40% increased Life~19937=40
s	4k/atlastrees/abyssnode1	Empty Stomachs	Abyss	2	1	Rare Abyss Monsters have 5% chance to drop an additional Currency Item~!arare=5|Maps have +11% chance to contain an Abyss~13957=11
N	4k/atlastrees/abyssnotable2	What the Crack Swallowed	Abyss	2	1	Every 60 slain Abyss Monsters feed the crack~!afeed=60|The next Rare one then drops an additional Currency Item~!afeeddrop=1|Up to 8 times in a Map~!acap=8
s	4k/atlastrees/abyssnode1	Longer Hunger	Abyss	2	1	Magic Abyss Monsters have 1% chance to drop an additional Currency Item~!amagic=1|Maps have +11% chance to contain an Abyss~13957=11
N	4k/atlastrees/abyssmonstersspawn	Feeding Frenzy	Abyss	2	1	Slaying 12 Abyss Monsters within 4 seconds starts a Feeding Frenzy~!afrenzy=12|The next Rare or Magic one drops an additional Currency Item~!afrenzydrop=1|Up to 6 times in a Map~!afrenzycap=6
s	4k/atlastrees/abyssnode1	Older Bones	Abyss	2	1	4% increased Monsters from Abysses~13945=4|Maps have +11% chance to contain an Abyss~13957=11
N	4k/atlastrees/abyssnotable3	Old Money	Abyss	2	1	After 80 slain Abyss Monsters, those left in the Map~!aold=80|no longer drop Scrolls or Shards, only whole Currency Items~!anoshard=1
s	4k/atlastrees/abyssnode1	Deep Water	Abyss	2	1	10% increased chance for Abyssal Depths~13817=10|Maps have +11% chance to contain an Abyss~13957=11
P	4k/atlastrees/abyssnotable6	Fat of the Deep	Abyss	2	2	Rare Abyss Monsters drop no Equipment, Gems or Flasks~!aonly=1|They have 30% chance to drop a Currency Item instead~!aonlydrop=30|They have 80% increased Toughness~!atough=80
s	4k/atlastrees/abyssnode1	Watching Stones	Abyss	2	1	4% increased Monsters from Abysses~13945=4|Maps have +11% chance to contain an Abyss~13957=11
P	4k/atlastrees/abyssnotable5	The Pit Keeps Count	Abyss	2	2	Every 40th Abyss Monster slain drops a Currency Item~!aevery=40|Up to 10 times in a Map~!aeverycap=10|Each time, those that rise later deal 3% more Damage, up to 30%~!aanger=3
s	4k/atlastrees/deliriumnode1	Tally Marks	Delirium	2	1	Kills in the fog count 3% more towards rewards~15979=3|Maps have +11% chance to contain a Mirror of Delirium~13863=11
N	4k/atlastrees/deliriumrewardicons	Keep Counting	Delirium	2	1	Kills in the fog count 6% more towards rewards~15979=6
s	4k/atlastrees/deliriumnode1	Glitter in the Grey	Delirium	2	1	Delirium Monsters are 5% more likely to drop Cluster Jewels~13849=500|Maps have +11% chance to contain a Mirror of Delirium~13863=11
N	4k/atlastrees/deliriousclusterjewelsorbs	Jewels of the Dream	Delirium	2	1	Delirium Monsters are 60% more likely to drop Cluster Jewels~13849=6000
s	4k/atlastrees/deliriumnode1	Bright Splinters	Delirium	2	1	3% increased Simulacrum Splinters~13829=3|Maps have +11% chance to contain a Mirror of Delirium~13863=11
N	4k/atlastrees/simulacrumsplitersdrop	Paid in Pieces	Delirium	2	1	Delirium Bosses give 60% increased Simulacrum Splinters~13913=60
s	4k/atlastrees/deliriumnode1	Familiar Shapes	Delirium	2	1	4% increased chance for Delirium Bosses~13901=4|Maps have +11% chance to contain a Mirror of Delirium~13863=11
P	4k/atlastrees/unendingnightmare	Look Again	Delirium	2	2	Mirrors have 20% chance for an additional reward type~13828=20|15% increased Toughness of Monsters in Area~19387=15|and they deal 10% more Damage~!might=10
P	4k/atlastrees/deliriumnotable2	It Followed You Home	Delirium	2	2	Maps have 13% chance to drop Delirious~13899=13|20% increased Toughness of Monsters in Area~19387=20|and they deal 5% more Damage~!might=5
s	4k/atlastrees/delvenode	Yellow Seams	Delve	2	1	2% increased Sulphite found~13501=2|Maps have +11% chance to contain Niko~20090=11
N	atlastrees/delvenode2	What Lies Under	Delve	2	1	Veins have 20% chance to hide a Strongbox, a Shrine or a Tormented Spirit~20091=20
s	4k/atlastrees/delvenode	Mixed Seam	Delve	2	1	2% increased Sulphite found~13501=2|Maps have +11% chance to contain Niko~20090=11
N	atlastrees/atlasnikosulphitenotable	Niko's Lost Bag	Delve	2	1	Map Bosses have 10% chance to drop a Sulphite Scarab~19957=10
s	4k/atlastrees/delvenode	Company Below	Delve	2	1	Veins have 3% chance to be guarded by an additional pack~14030=3|Maps have +11% chance to contain Niko~20090=11
N	4k/atlastrees/kalguurnotable3	Yellow Dust	Delve	2	1	30% increased Sulphite found~13501=30
s	4k/atlastrees/delvenode	Two Handfuls	Delve	2	1	2% chance to gather twice the Sulphite~13502=2|Maps have +11% chance to contain Niko~20090=11
P	4k/wanderingpathkeystone	Overloaded Carts	Delve	2	2	11% chance to gather twice the Sulphite~13502=11|20% increased Sulphite found~13501=20|15% increased Toughness of Monsters in Area~19387=15|and they deal 10% more Damage~!might=10
P	4k/atlastrees/kalguurnotable7	The Mine Walks	Delve	2	2	Maps contain 3 additional packs of Sulphite Golems~19394=3|20% increased Toughness of Monsters in Area~19387=20|and they deal 5% more Damage~!might=5
s	4k/atlastrees/alvanode	Fuller Halls	Incursion	3	1	4% increased Incursion Pack Size~15726=4|Maps have +11% chance to contain Alva~20088=11
N	atlastrees/atlasalvanotable	Alva's Map Case	Incursion	3	1	Map Bosses have 10% chance to drop an Incursion Scarab~19958=10
s	4k/atlastrees/alvanode	Fine Masonry	Incursion	3	1	Architects have 3% chance to drop an Incursion Rare~14000=3|Maps have +11% chance to contain Alva~20088=11
N	atlastrees/mercint	Unpaid Masons	Incursion	3	1	Architects have 50% chance to drop an Incursion Rare~14000=50
s	4k/atlastrees/alvanode	Lost Goods	Incursion	3	1	8% increased Quantity of Items found in Incursions~13870=8|Maps have +11% chance to contain Alva~20088=11
N	4k/atlastrees/vaalcluster	Stragglers	Incursion	3	1	Maps contain an additional pack from the Incursions~19911=1|25% increased Incursion Pack Size~15726=25
s	4k/atlastrees/alvanode	Better Plans	Incursion	3	1	2% chance for an additional room upgrade~13886=2|Maps have +11% chance to contain Alva~20088=11
P	atlastrees/merccyaxan	Nothing Left Behind	Incursion	3	2	40% increased Quantity of Items found in Incursions~13870=40|15% increased Toughness of Monsters in Area~19387=15|and they deal 10% more Damage~!might=10
P	4k/atlastrees/vaalnotable2	One Room Further	Incursion	3	2	Alva opens an additional Incursion~17327=1|25% increased Toughness of Monsters in Area~19387=25|and they deal 8% more Damage~!might=8
s	atlastrees/newbreachnode	Grey Skin	Breach	3	1	4% increased number of Magic packs in Breaches~13895=4|Maps have +11% chance to contain a Breach~13510=11
N	atlastrees/newbreachnotable7	It Remembers	Breach	3	1	Each Breach opened makes the next 5% faster and fuller~20633=5
s	atlastrees/newbreachnode	Kept Warm	Breach	3	1	4% increased Wombgifts~22588=4|Maps have +11% chance to contain a Breach~13510=11
N	atlastrees/newbreachnotable1	Fully Grown	Breach	3	1	Wombgifts are 25% more likely to be Growing~22606=25|and 15% more likely to be Ancient~22605=15
s	atlastrees/newbreachnode	Red Knuckles	Breach	3	1	5% increased number of Rare packs in Breaches~22589=5|Maps have +11% chance to contain a Breach~13510=11
N	4k/atlastrees/breachnotable6	The Heavy Hand	Breach	3	1	Breaches are 100% more likely to belong to Uul-Netol~13752=100|15% chance to meet Uul-Netol twice~17540=15
s	atlastrees/newbreachnode	Long Fingers	Breach	3	1	2% increased size of Breaches~13516=2|Maps have +11% chance to contain a Breach~13510=11
P	4k/atlastrees/breachnotable7	Bare Hands Only	Breach	3	2	60% increased number of Breach Monsters~5579=60|Breaches hold no Clasped Hands~17021=1|Breach Monsters deal 30% more Damage~!brmight=30
s	atlastrees/newbreachnode	Cracked Shell	Breach	3	1	Hive walls break in a 6% larger area~22594=6|Maps have +11% chance to contain a Breach~13510=11
P	atlastrees/newbreachkeystonehives	Tear Down the Nest	Breach	3	2	Each Hive wall you break gives 6% increased Hiveblood and Wombgifts~22608=6|Hives use 40% more Skills~22595=40|They deal 25% increased Damage~22596=25
s	4k/atlastrees/ultimatumnode1	More to Kill	Ultimatum	3	1	3% increased Monsters in Ultimatums~19241=3|Maps have +11% chance to contain an Ultimatum~19233=11
N	4k/atlastrees/ultimatumnotablestonecircle	Short Work	Ultimatum	3	1	Trials of extermination are 35% shorter~19248=-35
s	4k/atlastrees/ultimatumnode1	Loaded Dice	Ultimatum	3	1	2% chance for rewards to be doubled~19258=2|Maps have +11% chance to contain an Ultimatum~19233=11
N	4k/atlastrees/ultimatumnotable5	The House Pays	Ultimatum	3	1	5% chance for rewards to be doubled~19258=5
s	4k/atlastrees/ultimatumnode1	His Attention	Ultimatum	3	1	15% increased chance for the Trialmaster to appear~19263=15|Maps have +11% chance to contain an Ultimatum~19233=11
N	4k/atlastrees/ultimatumnotablecurrency	A Fair Wager	Ultimatum	3	1	Inscribed Ultimatums are 40% more likely to reward Currency~19256=40|and 40% more likely to reward Divination Cards~19255=40
P	4k/atlastrees/gruelinggauntletkeystone	Crowded Ring	Ultimatum	3	2	40% increased Monsters in Ultimatums~19241=40|15% increased Toughness of Monsters in Area~19387=15|and they deal 10% more Damage~!might=10
P	4k/atlastrees/ultimatumnotablemonsters2	He Is Not Coming	Ultimatum	3	2	25% increased Monsters in Ultimatums~19241=25|The Trialmaster cannot appear~19239=1|Ultimatum Monsters deal 20% more Damage~19288=20
s	4k/atlastrees/beyondnode1	Thin Skin	Beyond	3	1	4% increased chance to open Beyond Portals~16708=4|Maps have +11% chance to be affected by Beyond~16706=11
N	4k/atlastrees/thetangle4	Loud Deaths	Beyond	3	1	Unique Monsters open 2 Beyond Portals when slain~13881=2
s	4k/atlastrees/beyondnode1	Tainted Haul	Beyond	3	1	4% increased Tainted Currency~17014=4|Maps have +11% chance to be affected by Beyond~16706=11
N	4k/atlastrees/beyondcrownnotable	Fat on the Crown	Beyond	3	1	Beyond Bosses drop 40% more Quantity of Items~13604=40
s	4k/atlastrees/beyondnode1	More of Them	Beyond	3	1	3% increased Demon Pack Size~17045=3|Maps have +11% chance to be affected by Beyond~16706=11
N	4k/atlastrees/thetangle1	Full Bellies	Beyond	3	1	Demons drop 15% increased Quantity of Items~13777=15
s	4k/atlastrees/beyondnode1	Hungry Names	Beyond	3	1	4% increased chance for a Beyond Boss~16707=4|Maps have +11% chance to be affected by Beyond~16706=11
P	4k/atlastrees/beyondboss2	Rotten Gifts	Beyond	3	2	35% increased Tainted Currency~17014=35|Items dropped by Demons are Corrupted~19925=1|12% increased Toughness of Monsters in Area~19387=12|and they deal 8% more Damage~!might=8
P	4k/atlastrees/beyondboss3	Pushed Through	Beyond	3	2	35% increased Demon Pack Size~17045=35|20% increased Toughness of Monsters in Area~19387=20|and they deal 5% more Damage~!might=5
K	4k/singularfocuskeystone	The Short Way	Boss Rush	-1	1	Map Bosses drop 5 additional Currency Items~13488=5|Map Bosses drop 3 additional Scarabs~14002=3000|Map Bosses have 50% increased Toughness~!btough=50
s	4k/atlastrees/mapbossnode	Straight Ahead	Boss Rush	-1	1	Map Bosses drop 3% increased Quantity of Items~5019=3
s	4k/atlastrees/bossmapdrops	Gilded Crowns	Boss Rush	-1	1	Map Bosses drop 4% increased Rarity of Items~13766=4
s	4k/atlastrees/scarabnode1	Kept for the King	Boss Rush	-1	1	Map Bosses have 5% chance to drop an additional Scarab~14002=50
N	4k/atlastrees/atlasportalnotable	The Door Stays Open	Boss Rush	-1	1	Portals have 20% chance not to be used up~20436=20
N	4k/atlastrees/mapbossnotable1	Nobody in the Hall	Boss Rush	-1	1	Map Bosses drop 60% increased Quantity of Items~5019=60|5% reduced Quantity of Items found in Maps~1041=-5
N	4k/atlastrees/uniquemaps	One Map Buys the Next	Boss Rush	-1	1	Map Bosses have 50% chance to drop an additional Map~14008=500
N	4k/atlastrees/conquerornotable3	Good Eye	Boss Rush	-1	1	Map Bosses drop an additional Scarab~14002=1000
N	4k/atlastrees/eldershapernotable3	Heavier Crowns	Boss Rush	-1	1	Map Bosses drop 25% increased Rarity of Items~13766=25
N	4k/atlastrees/mapbossnotable2	Pick of the Hoard	Boss Rush	-1	1	Map Bosses drop 2 additional Unique Items~14003=2000
P	4k/atlastrees/eldershapernotable1	Fair Fight	Boss Rush	-1	2	Map Bosses drop 2 additional Scarabs~14002=2000|They have 40% increased Toughness~!btough=40|They deal 15% more Damage~!bmight=15
s	4k/atlastrees/strongboxnode1	Another Lid	Strongboxes	-1	1	Maps have +8% chance to contain a Strongbox~17234=8
s	4k/atlastrees/strongboxnode1	Spare Keys	Strongboxes	-1	1	Strongboxes have 2% chance to be opened again~13721=2
s	4k/atlastrees/synthesisnode1	Finer Boxes	Strongboxes	-1	1	Strongboxes are 5% more likely to be Rare~13776=5
N	4k/atlastrees/strongboxnotable1	One More Below	Strongboxes	-1	1	Maps contain an additional Strongbox~2506=1|Maps have +25% chance to contain another~17234=25
N	4k/atlastrees/strongboxscarab	Good Hinges	Strongboxes	-1	1	Strongboxes have 15% chance to be opened again~13721=15
N	4k/atlastrees/strongboxnotable2	Waiting Behind It	Strongboxes	-1	1	Strongboxes have 25% chance to be guarded by an additional pack~13726=25|Strongbox Monsters drop 15% increased Quantity of Items~5187=15
N	4k/atlastrees/vaalnotable1	Red Wax	Strongboxes	-1	1	Strongboxes are Corrupted~5166=1
N	4k/atlastrees/kalguurnotable4	Strong Locks	Strongboxes	-1	1	15% increased effect of Modifiers on Strongboxes~19903=15
N	4k/atlastrees/strongboxdiviner	The Maker's Mark	Strongboxes	-1	1	Strongboxes have 8% chance to be Operative's Strongboxes~15747=8
P	4k/atlastrees/strongboxcelestial	The Box That Was Not There	Strongboxes	-1	2	Maps contain a Unique Strongbox~5779=1|Strongbox Monsters have 60% increased Life~17108=60|They deal 30% increased Damage~17107=30
s	4k/atlastrees/strongboxdiviner	Card Finder	Divination Cards	-1	1	3% increased Divination Cards found in Maps~8894=3
s	atlastrees/scryingorbnode	Thumbed Corners	Divination Cards	-1	1	Map Bosses have 2% chance to drop an additional Divination Card~13763=20
N	4k/atlastrees/conquerornotable1	House Rules	Divination Cards	-1	1	Map Bosses have 15% chance to drop an additional Divination Card~13763=150
N	atlastrees/potluckkeystone	A Full Table	Divination Cards	-1	1	Maps contain an additional pack that carries Divination Cards~20731=1
N	4k/atlastrees/conquerornotable2	Long Odds	Divination Cards	-1	1	16% increased Divination Cards found in Maps~8894=16|8% reduced Rarity of Items found in Maps~1246=-8
N	4k/atlastrees/ultimatumnotabledivinationcards	Loose Cards	Divination Cards	-1	1	12% increased Divination Cards found in Maps~8894=12
N	atlastrees/scryingorbnotable	Dealers	Divination Cards	-1	1	2 Magic packs carry Divination Cards of the area~20917=2
N	atlastrees/twinprophecykeystone	A Stranger's Deck	Divination Cards	-1	1	Divination Cards come from two different areas~22657=1
P	4k/twistoffatekeystone	Everything to the Throne	Divination Cards	-1	2	Divination Cards found in a Map go to its Boss~20732=1|He has 4% more Life for each~20733=4|and deals 3% increased Damage for each~20734=3
s	4k/atlastrees/shrinesnode	Wayside Stones	Shrines	-1	1	Maps have +4% chance to contain an additional Shrine~14012=4
s	atlastrees/mercgold	Coins in the Bowl	Shrines	-1	1	Shrines have 2% chance to be Greed Shrines~15730=2
s	4k/atlastrees/shrinesnode	Guarded Shrines	Shrines	-1	1	Shrines have 5% chance to be guarded by an additional pack~16028=5
N	atlastrees/greedshrinenoteble	Greedy Saints	Shrines	-1	1	Shrines have 12% chance to be Greed Shrines~15730=12
N	4k/atlastrees/atlasmemoriesnotablememorytears	Older Than the Road	Shrines	-1	1	Maps contain an additional Evolving Shrine~20910=1
N	4k/atlastrees/shadowshaping	Who Stood Here	Shrines	-1	1	Maps contain an additional Apparition Shrine~20904=1
N	4k/atlastrees/shrines	Another Stone	Shrines	-1	1	Maps contain an additional Shrine~2507=1
N	atlastrees/mercrandomshrine	Never Unattended	Shrines	-1	1	Shrines are always guarded by a Magic pack~15729=1
N	4k/atlastrees/cassiaspride	Kneeling Crowd	Shrines	-1	1	Shrines have 25% chance to be guarded by an additional pack~16028=25
P	4k/wrathofthecosmoskeystone	A King Under Every Shrine	Shrines	-1	2	A Map Boss stands guard at every Shrine~19907=1|Map Bosses have 35% increased Toughness~!btough=35|They deal 15% more Damage~!bmight=15
s	4k/atlastrees/anarchynode1	Cold Campfire	Rogue Exiles	-1	1	Maps have +4% chance to contain an additional Rogue Exile~14015=4
s	4k/atlastrees/anarchynode1	Exile's Wages	Rogue Exiles	-1	1	Rogue Exiles have 5% chance to drop an additional Currency Item~15725=5
s	4k/atlastrees/mastersnode	Shared Road	Rogue Exiles	-1	1	Rogue Exiles have 3% chance to come in pairs~13956=3
N	atlastrees/mercazadi	Stolen Finery	Rogue Exiles	-1	1	60% increased Rarity of Items dropped by Rogue Exiles~17245=60
N	atlastrees/mercrucksack	Grudge Match	Rogue Exiles	-1	1	Rogue Exiles have 60% chance to drop an additional Currency Item~15725=60|They have 20% increased Toughness~!etough=20
N	4k/atlastrees/anarchynotable2	Not Quite Alone	Rogue Exiles	-1	1	Rogue Exiles have 25% chance to be Possessed~13775=25
N	4k/atlastrees/anarchynotable3	Company of Exiles	Rogue Exiles	-1	1	Maps contain an additional Rogue Exile~5711=1
N	4k/atlastrees/mastersnotable2	Brothers in Exile	Rogue Exiles	-1	1	Rogue Exiles have 10% chance to come in pairs~13956=10
N	4k/atlastrees/anarchynotable1	Too Big for Wraeclast	Rogue Exiles	-1	1	Rogue Exiles have 15% chance to be gigantic~19902=15
P	4k/atlastrees/anarchy5	Nobody Walks Alone	Rogue Exiles	-1	2	Rogue Exiles have 50% chance to come in pairs~13956=50|They have 30% increased Toughness~!etough=30|They deal 20% more Damage~!emight=20
s	4k/atlastrees/scarabnode1	Scarab Finder	Scarabs	-1	1	2% increased Scarabs found in Maps~19994=2
s	4k/atlastrees/mapbossnode	Royal Beetles	Scarabs	-1	1	Map Bosses drop 5% increased Scarabs~20181=5
s	4k/atlastrees/raremonstersnode	Shell Eaters	Scarabs	-1	1	Rare Monsters drop 1% increased Scarabs for each of their Modifiers~20182=1
N	4k/atlastrees/wingedscarabpassivenotable	Beetle's Hoard	Scarabs	-1	1	10% increased Scarabs found in Maps~19994=10
N	4k/atlastrees/scarabnotable1	Crown Beetle	Scarabs	-1	1	Map Bosses drop an additional Scarab~14002=1000
N	4k/atlastrees/scarableaguesritual	Kings Keep Them	Scarabs	-1	1	Map Bosses drop 30% increased Scarabs~20181=30
N	4k/atlastrees/scarabuniquemonsters	Small Shells	Scarabs	-1	1	8% increased Scarabs found in Maps~19994=8
N	4k/atlastrees/scarabraremonsters	Swallowed Whole	Scarabs	-1	1	Rare Monsters drop 3% increased Scarabs for each of their Modifiers~20182=3
N	4k/atlastrees/scarableaguesuniques	Swarm of Wings	Scarabs	-1	1	25% increased Scarabs found in Maps~19994=25|15% increased Toughness of Monsters in Area~19387=15
P	4k/atlastrees/scarabkeystone	Eaten Hollow	Scarabs	-1	2	60% increased Scarabs found in Maps~19994=60|6% reduced Quantity of Items found in Maps~1041=-6
s	4k/atlastrees/tormentnode1	Whispers	Spirits	-1	1	Rare Monsters have 1% chance to be Possessed~20618=1
s	4k/atlastrees/tormentnode1	Cold Spots	Spirits	-1	1	Maps have +4% chance to contain an additional Tormented Spirit~14011=4
s	4k/atlastrees/necropolisnode	Borrowed Hands	Spirits	-1	1	Possessed Monsters drop 3% increased Quantity of Items~13725=3
N	4k/atlastrees/tormentnotable1	Grave Robber's Regret	Spirits	-1	1	Maps contain an additional Tormented Graverobber~9539=1
N	4k/atlastrees/necropolisnotable5	An Old Betrayal	Spirits	-1	1	Maps contain an additional Tormented Betrayer~9540=1
N	4k/atlastrees/tormentnotable2	What They Carried	Spirits	-1	1	Tormented Spirits drop an additional Rare Item~5698=1
N	4k/atlastrees/necropolisnotable1	Old Grudges	Spirits	-1	1	Rare Monsters have 6% chance to be Possessed~20618=6
N	4k/atlastrees/tormentnotable3	Haunted Bones	Spirits	-1	1	Possessed Monsters drop 12% increased Quantity of Items~13725=12
N	4k/atlastrees/necropolisnotable6green	They Do Not Leave	Spirits	-1	1	Spirits have 20% chance to break free when the Possessed is slain~19923=20
P	4k/atlastrees/speakerofthedead	The Boss Is Not Himself	Spirits	-1	2	Map Bosses are Possessed~15682=1|Rare Monsters have 13% chance to be Possessed~20618=13|15% increased Toughness of Monsters in Area~19387=15|and they deal 10% more Damage~!might=10
K	4k/streamofconsciousnesskeystone	Read It Twice	Map Modifiers	-1	1	15% increased effect of Modifiers on your Maps~10959=15|15% increased Toughness of Monsters in Area~19387=15|and they deal 10% more Damage~!might=10|8% increased Monster Movement Speed~994=8
s	4k/atlastrees/mapnode	Fresh Ink	Map Modifiers	-1	1	1% increased effect of Modifiers on your Maps~10959=1
s	4k/atlastrees/itemquantity	Long Lines	Map Modifiers	-1	1	1% increased Quantity of Items found in Maps~1041=1
s	4k/atlastrees/itemquantityandrarity	Gold Leaf	Map Modifiers	-1	1	2% increased Rarity of Items found in Maps~1246=2
N	4k/atlastrees/mapnotable1	The Small Print	Map Modifiers	-1	1	4% increased effect of Modifiers on your Maps~10959=4
N	4k/atlastrees/mapnotable3	Every Line Counts	Map Modifiers	-1	1	1% increased effect of Modifiers on your Maps for each Modifier on them~20169=1
N	4k/atlastrees/kalguurnotable5	Overburdened	Map Modifiers	-1	1	8% increased Quantity of Items found in Maps~1041=8|10% increased Toughness of Monsters in Area~19387=10
N	4k/atlastrees/mapnotable2	Second Coat	Map Modifiers	-1	1	4% increased effect of Modifiers on your Maps~10959=4
N	4k/atlastrees/mapnotable4	Weight in the Slots	Map Modifiers	-1	1	1% increased effect of Modifiers on your Maps for each Fragment used~20170=1
N	4k/atlastrees/kalguurnotable6	Fine Paper	Map Modifiers	-1	1	Quality of your Maps also increases the Rarity of Items found~5159=1
P	4k/atlastrees/atlasdifficultmonstersnotable	Signed in Blood	Map Modifiers	-1	2	13% increased effect of Modifiers on your Maps~10959=13|20% increased Toughness of Monsters in Area~19387=20|and they deal 5% more Damage~!might=5
s	4k/atlastrees/harbingernode1	Blue Light	Harbingers	-1	1	Maps have +5% chance to contain an additional Harbinger~14013=5
N	4k/atlastrees/harbingernotable1	Another Voice	Harbingers	-1	1	Maps contain an additional Harbinger~6419=1
s	4k/atlastrees/harbingernode1	Echo	Harbingers	-1	1	Harbingers summon 5% more Monsters~15758=5
N	4k/atlastrees/harbingernotable3	Loyal Guard	Harbingers	-1	1	Monsters called by Harbingers have 15% chance to be Rare~20397=15
N	4k/atlastrees/scarableaguesharbinger	Herald's Due	Harbingers	-1	1	Harbingers have 15% chance to drop an additional stack of Shards~14035=15
s	4k/atlastrees/harbingernode1	Shard Pocket	Harbingers	-1	1	Harbingers have 5% chance to drop an additional stack of Shards~14035=5
P	4k/siruskeystone	Speaker for the Throne	Harbingers	-1	2	Maps contain 2 additional Harbingers~6419=2|Monsters called by Harbingers have 55% chance to be Rare~20397=55|20% increased Toughness of Monsters in Area~19387=20|and they deal 5% more Damage~!might=5
s	4k/atlastrees/vaalsideareasnode	Warm Stairs	Vaal Areas	-1	1	Vaal side areas have 5% chance to be greater ones~15990=5
N	4k/atlastrees/vaalsideareas	The Red Stair	Vaal Areas	-1	1	Maps are four times as likely to hold a Vaal side area~2362=300|20% chance for it to be a greater one~15990=20
s	4k/atlastrees/vaalsideareasnode	Old Blood	Vaal Areas	-1	1	Items dropped by Rare Monsters have 1% chance to be Corrupted~19192=1
N	4k/atlastrees/vaalnotable2	Coins for the Queen	Vaal Areas	-1	1	Vaal Vessels hold 3 additional Vaal Orbs~11051=3
N	4k/atlastrees/vaalnotable1	Second Offering	Vaal Areas	-1	1	Maps are three times as likely to hold a Vaal side area~2362=200|Vaal Vessels have 20% chance to give their rewards twice~18985=20
s	4k/atlastrees/vaalsideareasnode	Corrupted Finds	Vaal Areas	-1	1	Items found in Maps have 1% chance to drop Corrupted~5241=1
P	4k/atlastrees/vaalcluster	She Is Awake	Vaal Areas	-1	2	Vaal side areas have 50% chance to be greater ones~15990=50|Maps are five times as likely to hold one~2362=400|Their Bosses have 60% more Life~18983=60
K	4k/unifiedfrontkeystone	Shoulder to Shoulder	Packs	-1	1	15% increased Pack Size~1026=15|12% increased Toughness of Monsters in Area~19387=12|and they deal 8% more Damage~!might=8
s	4k/atlastrees/legionpacksize	Pack Size	Packs	-1	1	2% increased Pack Size~1026=2
N	4k/atlastrees/ultimatumnotablemonsters1	Crowded Halls	Packs	-1	1	5% increased Pack Size~1026=5|Maps contain 3 additional packs of Monsters~5171=3
s	4k/atlastrees/raremonstersnode	Rare Monsters	Packs	-1	1	4% increased number of Rare packs~1028=4
N	atlastrees/merdex	Seen Twice	Packs	-1	1	Maps contain an additional pack with mirrored Rare Monsters~5169=1
N	4k/atlastrees/necropolisnotable2	Marked Skulls	Packs	-1	1	20% increased number of Rare packs~1028=20|8% increased Toughness of Monsters in Area~19387=8
s	4k/atlastrees/ultimatumnotablemonsters2	Magic Packs	Packs	-1	1	4% increased Magic Pack Size~5182=4
P	4k/atlastrees/raremonstersnotable	Too Many Kings	Packs	-1	2	Rare Monsters have 1% chance to bring a Map Boss when slain~19487=1|Map Bosses have 50% increased Toughness~!btough=50|They deal 20% more Damage~!bmight=20
K	4k/atlastrees/meticulousappraiser	Everything That Shines	Riches	-1	1	40% increased Rarity of Items found in Maps~1246=40|4% reduced Quantity of Items found in Maps~1041=-4
s	4k/atlastrees/itemquantity	Map Quantity	Riches	-1	1	1% increased Quantity of Items found in Maps~1041=1
N	4k/atlastrees/kiracnotable1	Full Sacks	Riches	-1	1	6% increased Quantity of Items found in Maps~1041=6
s	4k/atlastrees/strongboxcurrency	Gold	Riches	-1	1	4% increased Gold found in Maps~20961=4
N	4k/atlastrees/kiracnotable3	Polished Bone	Riches	-1	1	14% increased Rarity of Items found in Maps~1246=14
N	atlastrees/mercgold	Coins on the Eyes	Riches	-1	1	20% increased Gold found in Maps~20961=20
s	4k/atlastrees/itemquantityandrarity	Map Rarity	Riches	-1	1	3% increased Rarity of Items found in Maps~1246=3
P	4k/atlastrees/kalguurnotable1	Blood Price	Riches	-1	2	50% increased Gold found in Maps~20961=50|5% reduced Quantity of Items found in Maps~1041=-5
M		Suit of Bones	The Deck	-1	1	Magic cards have 10% increased effect~!eff0=10
M		Suit of Rust	The Deck	-1	1	Rare cards have 8% increased effect~!eff1=8
M		Suit of Crowns	The Deck	-1	1	Unique cards have 6% increased effect~!eff2=6
M		The Missing Suit	The Deck	-1	1	Deals have +10% chance to bring a Mythic card~!mythic=10
M		The Cube Turns	The Hollow	-1	1	Maps have +8% chance to contain the Hollow Reliquary~!hchance=8
M		Broken Edges	The Hollow	-1	1	15% increased Hollow Shards dropped~!hshards=15
M		Green Eyes	The Hollow	-1	1	12% increased number of Hollowed~!hollowed=12
M		Drawn by Paper	The Hollow	-1	1	Maps with a card have +10% chance to contain the Hollow Reliquary~!hcard=10
M		The Hungry Face	The Faces	-1	1	4% increased Quantity of Items found in Maps~1041=4
M		The Vain Face	The Faces	-1	1	10% increased Rarity of Items found in Maps~1246=10
M		The Crowd	The Faces	-1	1	Maps contain 2 additional Magic packs~5172=2
M		The Scarred	The Faces	-1	1	10% increased number of Rare packs~1028=10
M		Open Graves	The Wardens	-1	1	Guardians drop 15% increased Quantity of Items~!gquant=15
M		Old Wounds	The Wardens	-1	1	Guardians have 15% reduced Toughness~!gtough=-15
M		Their Coin	The Wardens	-1	1	Guardians drop an additional Currency Item~!gcoin=1
M		Beetles of the Court	The Wardens	-1	1	Map Bosses have 15% chance to drop an additional Scarab~14002=150
M		Purer Blood	Essence	0	1	Essences have 15% chance to be one tier higher~13884=15
M		Black Veins	Essence	0	1	Prisons have 15% chance to hold an Essence of Corruption~9957=15
M		Crowded Glass	Essence	0	1	Imprisoned Monsters have 15% chance to hold an additional Essence~13786=15
M		Grown Into Iron	Essence	0	1	Imprisoned Monsters have 15% chance to drop a Rare Item with an Essence Modifier~13785=15
M		Tracks in the Wilds	Beasts	0	1	Red Beasts are 150% more likely to come from the Wilds~13823=150
M		Tracks in the Sands	Beasts	0	1	Red Beasts are 150% more likely to come from the Sands~13825=150
M		Tracks in the Caverns	Beasts	0	1	Red Beasts are 150% more likely to come from the Caverns~13824=150
M		Tracks in the Deep	Beasts	0	1	Red Beasts are 150% more likely to come from the Deep~13822=150
M		Deeper Cups	Ritual	0	1	Rituals grant 15% increased Tribute~14255=15
M		Heavy Splinters	Ritual	0	1	Ritual Splinters are offered in 40% larger stacks~17772=40
M		A Patient Hand	Ritual	0	1	Favour rerolls cost 15% less Tribute~14318=-15
M		Kept Aside	Ritual	0	1	Deferring Favours costs 15% less Tribute~17775=-15
M		Wild Soil	Harvest	0	1	Harvests are 100% more likely to be Wild~17681=100
M		Vivid Soil	Harvest	0	1	Harvests are 100% more likely to be Vivid~17682=100
M		Primal Soil	Harvest	0	1	Harvests are 100% more likely to be Primal~17683=100
M		The Gardener's Eye	Harvest	0	1	The ruler of the Grove is 100% more likely to appear~13832=100
M		Call the Generals	Legion	1	1	Generals are 50% more likely to come~13715=50
M		Broken Ranks	Legion	1	1	Legion Monsters and Chests have 15% chance to drop an additional Splinter~13720=15
M		The Slow Hour	Legion	1	1	20% increased Legion duration~13718=20
M		Paid Sergeants	Legion	1	1	Sergeants have 25% chance to carry an additional reward~13951=25
M		Dannig's Trail	Expedition	1	1	Dannig is 150% more likely to lead the Expedition~17797=150
M		Tujen's Trail	Expedition	1	1	Tujen is 150% more likely to lead the Expedition~17795=150
M		Rog's Trail	Expedition	1	1	Rog is 150% more likely to lead the Expedition~17796=150
M		Gwennen's Trail	Expedition	1	1	Gwennen is 150% more likely to lead the Expedition~17794=150
M		Quiet Hands	Heist	1	1	Contracts are 60% more likely to need Lockpicking, Brute Force or Perception~17801=60
M		Loud Hands	Heist	1	1	Contracts are 60% more likely to need Demolition, Counter-Thaumaturgy or Trap Disarmament~17802=60
M		Clever Hands	Heist	1	1	Contracts are 60% more likely to need Agility, Deception or Engineering~17803=60
M		Marked Coins	Heist	1	1	Each Cache opened adds 3% more Rogue's Markers to the next~17815=3
M		Loose Tongues	Betrayal	1	1	25% increased Intelligence gained~13962=25
M		Better Offers	Betrayal	1	1	Targets offer Items 25% more often~13879=25
M		Under the Veil	Betrayal	1	1	Targets have 20% chance to drop a Veiled Item~13963=20
M		Dead Men's Shoes	Betrayal	1	1	Executed targets have 15% chance to gain an additional rank~13924=15
M		Oil in the Bark	Blight	2	1	Blights are 50% more likely to reward Oils~20353=50
M		Seeds of Another	Blight	2	1	Blights are 50% more likely to reward Blighted Maps~13908=50
M		Side Roads	Blight	2	1	Lanes have 20% chance for an additional Chest~13874=20
M		Slow Press	Blight	2	1	Oils have 10% chance to be one tier higher~13757=10
M		The Gluttons	Abyss	2	1	Every 100 slain Abyss Monsters wake the Gluttons~!aglut=100|The next Rare one drops 2 additional Currency Items, 4 times a Map at most~!aglutdrop=2
M		One More Mouth	Abyss	2	1	Abysses have an additional Pit~23013=1
M		The Stair Below	Abyss	2	1	40% increased chance for Abyssal Depths~13817=40
M		Set in Bone	Abyss	2	1	Abyssal Troves have 20% chance to drop a Rare Item with an Abyssal Socket~13949=20
M		Splintered	Delirium	2	1	25% increased Simulacrum Splinters~13829=25
M		Bottled Dreams	Delirium	2	1	20% increased chance for rewards to be Delirium Orbs~17763=20
M		Someone in There	Delirium	2	1	Delirium Bosses are 40% more likely to appear~13901=40
M		Pieces of Him	Delirium	2	1	Delirium Bosses are 50% more likely to drop a Unique Cluster Jewel~13912=50
M		Full Carts	Delve	2	1	20% increased Sulphite found~13501=20
M		Two Shovels	Delve	2	1	10% chance to gather twice the Sulphite~13502=10
M		Someone Was First	Delve	2	1	Veins have 13% chance to be guarded by an additional pack~14030=13
M		More Than Yellow	Delve	2	1	Maps contain 2 additional packs of Sulphite Golems~19394=2
M		Full Chambers	Incursion	3	1	20% increased Incursion Pack Size~15726=20
M		Carried Out	Incursion	3	1	25% increased Quantity of Items found in Incursions~13870=25
M		The Builders' Purse	Incursion	3	1	Architects have 30% chance to drop an Incursion Rare~14000=30
M		Higher Walls	Incursion	3	1	15% chance for an additional room upgrade~13886=15
M		Xoph's Heat	Breach	3	1	Breaches are 150% more likely to belong to Xoph~13749=150
M		Tul's Frost	Breach	3	1	Breaches are 150% more likely to belong to Tul~13751=150
M		Esh's Storm	Breach	3	1	Breaches are 150% more likely to belong to Esh~13750=150
M		Uul-Netol's Weight	Breach	3	1	Breaches are 150% more likely to belong to Uul-Netol~13752=150
M		Paid in Coin	Ultimatum	3	1	Inscribed Ultimatums are 100% more likely to reward Currency~19256=100
M		Paid in Cards	Ultimatum	3	1	Inscribed Ultimatums are 100% more likely to reward Divination Cards~19255=100
M		Paid in Relics	Ultimatum	3	1	Inscribed Ultimatums are 100% more likely to reward Unique Items~19257=100
M		He Is Watching	Ultimatum	3	1	The Trialmaster is four times as likely to appear~19263=300
M		The Pale Ones	Beyond	3	1	Demons of the Pale faction drop 30% more Currency~18962=30
M		The Flesh	Beyond	3	1	Demons of the Flesh faction drop 30% more Unique Items~18961=30
M		The Horned	Beyond	3	1	Demons of the Demon faction drop 30% more Divination Cards~18960=30
M		Names Called	Beyond	3	1	Beyond Bosses are 40% more likely to appear~16707=40
M		The King's Beetle	Boss Rush	-1	1	Map Bosses have 20% chance to drop an additional Scarab~14002=200
M		The King's Relic	Boss Rush	-1	1	Map Bosses have 15% chance to drop an additional Unique Item~14003=150
M		The King's Purse	Boss Rush	-1	1	Map Bosses drop an additional Currency Item~13488=1
M		The King's Road	Boss Rush	-1	1	Map Bosses have 20% chance to drop an additional Map~14008=200
M		Arcanist's Key	Strongboxes	-1	1	About one in five Strongboxes is an Arcanist's Strongbox, full of Currency~15737=1000
M		Diviner's Key	Strongboxes	-1	1	About one in five Strongboxes is a Diviner's Strongbox, full of Divination Cards~15739=2000
M		Cartographer's Key	Strongboxes	-1	1	About one in five Strongboxes is a Cartographer's Strongbox, full of Maps~15738=2000
M		Gemcutter's Key	Strongboxes	-1	1	About one in five Strongboxes is a Gemcutter's Strongbox, full of Gems~17239=3000
M		Operative's Key	Strongboxes	-1	1	15% of Strongboxes are Operative's Strongboxes, full of Scarabs~15747=15
M		The Key Without a Name	Strongboxes	-1	1	About one in fifteen Strongboxes is Unique~14031=1000
M		Stacked Hands	Divination Cards	-1	1	10% increased Divination Cards found in Maps~8894=10
M		The King Deals	Divination Cards	-1	1	Map Bosses have 20% chance to drop an additional Divination Card~13763=200
M		Travelling Dealers	Divination Cards	-1	1	Maps contain an additional pack that carries Divination Cards~20731=1
M		Locked Decks	Divination Cards	-1	1	About one in nine Strongboxes is a Diviner's Strongbox~15739=1000
M		Every Crossroads	Shrines	-1	1	Maps have +30% chance to contain an additional Shrine~14012=30
M		Gilded Bowls	Shrines	-1	1	Shrines have 15% chance to be Greed Shrines~15730=15
M		The Faithful	Shrines	-1	1	Shrines have 25% chance to be guarded by an additional pack~16028=25
M		It Has Changed	Shrines	-1	1	Maps contain an additional Evolving Shrine~20910=1
M		Another Name	Rogue Exiles	-1	1	Maps have +25% chance to contain an additional Rogue Exile~14015=25
M		Well Dressed	Rogue Exiles	-1	1	40% increased Rarity of Items dropped by Rogue Exiles~17245=40
M		Sewn Into the Coat	Rogue Exiles	-1	1	Rogue Exiles drop an additional Jewel~5185=1
M		Old Steel	Rogue Exiles	-1	1	Items dropped by Rogue Exiles have 20% chance to be Fractured~17036=20
M		The Swarm	Scarabs	-1	1	8% increased Scarabs found in Maps~19994=8
M		The Crowned	Scarabs	-1	1	Map Bosses have 15% chance to drop an additional Scarab~14002=150
M		The Marked	Scarabs	-1	1	Rare Monsters drop 2% increased Scarabs for each of their Modifiers~20182=2
M		The Locked	Scarabs	-1	1	Strongboxes have 10% chance to be Operative's Strongboxes~15747=10
M		The Graverobber	Spirits	-1	1	Maps contain an additional Tormented Graverobber~9539=1
M		The Betrayer	Spirits	-1	1	Maps contain an additional Tormented Betrayer~9540=1
M		The Heretic	Spirits	-1	1	Maps contain an additional Tormented Heretic~9541=1
M		The Borrowed	Spirits	-1	1	Possessed Monsters drop 15% increased Quantity of Items~13725=15
M		Black Ink	Map Modifiers	-1	1	6% increased effect of Modifiers on your Maps~10959=6
M		Written Over	Map Modifiers	-1	1	1% increased effect of Modifiers on your Maps for each Modifier on them~20169=1
M		Sealed With Four	Map Modifiers	-1	1	1% increased effect of Modifiers on your Maps for each Fragment used~20170=1
M		Gold Ink	Map Modifiers	-1	1	4% increased Quantity of Items found in Maps~1041=4
M		Another Herald	Harbingers	-1	1	Maps have +25% chance to contain an additional Harbinger~14013=25
M		Said Twice	Harbingers	-1	1	Harbinger Currency Shards have 15% chance to be duplicated~19917=15
M		A Loud Voice	Harbingers	-1	1	Harbingers have 15% chance to drop an additional stack of Shards~14035=15
M		The Honour Guard	Harbingers	-1	1	Monsters called by Harbingers have 15% chance to be Rare~20397=15
M		Red Orbs	Vaal Areas	-1	1	Vaal Vessels hold an additional Vaal Orb~11051=1
M		Red Gems	Vaal Areas	-1	1	Vaal Vessels hold a levelled Vaal Gem~11052=1
M		Red Cards	Vaal Areas	-1	1	Vaal Vessels hold 2 Divination Cards~11049=2
M		Red Stairs	Vaal Areas	-1	1	Vaal side areas have 20% chance to be greater ones~15990=20
M		Shoulder Room	Packs	-1	1	4% increased Pack Size~1026=4
M		Blue Banners	Packs	-1	1	15% increased Magic Pack Size~5182=15
M		Yellow Banners	Packs	-1	1	15% increased number of Rare packs~1028=15
M		Seen Twice Again	Packs	-1	1	Maps contain an additional pack with mirrored Rare Monsters~5169=1
M		Plenty	Riches	-1	1	4% increased Quantity of Items found in Maps~1041=4
M		Splendour	Riches	-1	1	14% increased Rarity of Items found in Maps~1246=14
M		Gold	Riches	-1	1	25% increased Gold found in Maps~20961=25
M		Shells	Riches	-1	1	6% increased Scarabs found in Maps~19994=6
""";

    internal const string Nodes = """
0,0,0,0 -1042,-381,1,0 -1880,-687,2,0 -2508,-916,3,0 -4700,-1717,1,0 -5616,-2051,2,0 -7370,-3610,4,0 -8159,-4033,5,0 -6486,-1955,6,0 -6806,-1955,6,0 -7144,-1955,7,0 -7373,-1609,8,0
-7227,-1283,9,0 -7498,-1222,8,0 -7802,-1278,10,1 -7896,-1939,11,0 -8188,-1653,12,0 -8253,-1923,11,0 -8201,-2228,13,1 -7370,-2300,14,0 -7227,-2627,15,0 -7498,-2688,14,0 -7802,-2632,16,1 -7547,-1411,8,0
-7987,-1756,11,0 -7547,-2500,14,0 -8016,-2064,11,0 -7520,-1955,17,1 -7194,-1717,18,0 -5640,-2369,19,0 -5640,-2688,19,0 -5640,-3027,20,0 -5985,-3254,21,0 -6240,-2982,22,0 -6341,-3187,21,0 -6372,-3446,23,1
-5913,-3661,24,0 -6212,-3862,25,0 -6042,-4016,24,0 -5803,-4118,26,1 -5367,-3661,27,0 -5068,-3862,28,0 -5238,-4016,27,0 -5477,-4118,29,1 -5319,-3207,30,0 -5040,-2982,31,0 -4939,-3187,30,0 -4908,-3446,32,1
-5640,-3403,33,1 -5877,-3076,34,0 -3760,-2369,35,0 -3760,-2688,35,0 -3760,-3027,36,0 -4106,-3256,37,0 -4432,-3110,38,0 -4493,-3381,37,0 -4437,-3684,39,1 -3776,-3778,40,0 -4062,-4071,41,0 -3792,-4135,40,0
-3488,-4084,42,1 -3415,-3253,43,0 -3088,-3110,44,0 -3027,-3381,43,0 -3083,-3684,45,1 -4305,-3430,37,0 -3602,-3885,40,0 -3215,-3430,43,0 -3760,-3403,46,1 -3999,-3077,47,0 -1880,-2369,48,0 -1880,-2688,48,0
-1880,-3027,49,0 -2226,-3256,50,0 -2552,-3110,51,0 -2613,-3381,50,0 -2557,-3684,52,1 -1896,-3778,53,0 -2182,-4071,54,0 -1912,-4135,53,0 -1608,-4084,55,1 -1535,-3253,56,0 -1208,-3110,57,0 -1147,-3381,56,0
-1203,-3684,58,1 -1880,-3403,59,1 -2119,-3077,60,0 1042,-381,61,0 1880,-687,62,0 2508,-916,63,0 4700,-1717,61,0 5616,-2051,62,0 7370,-3610,64,0 8159,-4033,5,0 1880,-2369,65,0 1880,-2688,65,0
1880,-3027,66,0 1534,-3256,67,0 1208,-3110,68,0 1147,-3381,67,0 1203,-3684,69,1 1864,-3778,70,0 1578,-4071,71,0 1848,-4135,70,0 2152,-4084,72,1 2225,-3253,73,0 2552,-3110,74,0 2613,-3381,73,0
2557,-3684,75,1 1680,-3870,70,0 1989,-3899,70,0 1880,-3403,76,1 1641,-3077,77,0 3760,-2369,78,0 3760,-2688,78,0 3760,-3027,79,0 3414,-3256,80,0 3088,-3110,81,0 3027,-3381,80,0 3083,-3684,82,1
3744,-3778,83,0 3458,-4071,84,0 3728,-4135,83,0 4032,-4084,85,1 4105,-3253,86,0 4432,-3110,87,0 4493,-3381,86,0 4437,-3684,88,1 3918,-3885,83,0 3215,-3430,80,0 3760,-3403,89,1 3521,-3077,90,0
5640,-2369,91,0 5640,-2688,91,0 5640,-3027,92,0 5294,-3256,93,0 4968,-3110,94,0 4907,-3381,93,0 4963,-3684,95,1 5624,-3778,96,0 5338,-4071,97,0 5608,-4135,96,0 5912,-4084,98,1 5985,-3253,99,0
6312,-3110,100,0 6373,-3381,99,0 6317,-3684,101,1 5440,-3870,96,0 5749,-3899,96,0 5095,-3430,93,0 5640,-3403,102,1 5401,-3077,103,0 6486,-1955,104,0 6806,-1955,104,0 7144,-1955,105,0 7373,-2301,106,0
7227,-2627,107,0 7498,-2688,106,0 7802,-2632,108,1 7896,-1972,109,0 8188,-2257,110,0 8253,-1987,109,0 8201,-1683,111,1 7370,-1610,112,0 7227,-1283,113,0 7498,-1222,112,0 7802,-1278,114,1 7520,-1955,115,1
7194,-2194,116,0 -1042,381,117,0 -1880,687,118,0 -2508,916,119,0 -4700,1717,117,0 -5616,2051,118,0 -7370,3610,120,0 -8159,4033,5,0 -1880,2369,121,0 -1880,2688,121,0 -1880,3027,122,0 -1534,3256,123,0
-1208,3110,124,0 -1147,3381,123,0 -1203,3684,125,1 -1864,3778,126,0 -1578,4071,127,0 -1848,4135,126,0 -2152,4084,128,1 -2225,3253,129,0 -2552,3110,130,0 -2613,3381,129,0 -2557,3684,131,1 -1680,3870,126,0
-1989,3899,126,0 -1335,3430,123,0 -1880,3403,132,1 -1641,3077,133,0 -3760,2369,134,0 -3760,2688,134,0 -3760,3027,135,0 -3415,3254,136,0 -3160,2982,137,0 -3059,3187,136,0 -3028,3446,138,1 -3487,3661,139,0
-3188,3862,140,0 -3358,4016,139,0 -3597,4118,141,1 -4033,3661,142,0 -4332,3862,143,0 -4162,4016,142,0 -3923,4118,144,1 -4081,3207,145,0 -4360,2982,146,0 -4461,3187,145,0 -4492,3446,147,1 -3760,3403,148,1
-3523,3076,149,0 -5640,2369,150,0 -5640,2688,150,0 -5640,3027,151,0 -5294,3256,152,0 -4968,3110,153,0 -4907,3381,152,0 -4963,3684,154,1 -5624,3778,155,0 -5338,4071,156,0 -5608,4135,155,0 -5912,4084,157,1
-5985,3253,158,0 -6312,3110,159,0 -6373,3381,158,0 -6317,3684,160,1 -5798,3885,155,0 -5095,3430,152,0 -5640,3403,161,1 -5401,3077,162,0 -6486,1955,163,0 -6806,1955,163,0 -7144,1955,164,0 -7373,2301,165,0
-7227,2627,166,0 -7498,2688,165,0 -7802,2632,167,1 -7896,1972,168,0 -8188,2257,169,0 -8253,1987,168,0 -8201,1683,170,1 -7370,1610,171,0 -7227,1283,172,0 -7498,1222,171,0 -7802,1278,173,1 -7520,1955,174,1
-7194,2194,175,0 1042,381,176,0 1880,687,177,0 2508,916,178,0 4700,1717,176,0 5616,2051,177,0 7370,3610,179,0 8159,4033,5,0 6486,1955,180,0 6806,1955,180,0 7144,1955,181,0 7373,1609,182,0
7227,1283,183,0 7498,1222,182,0 7802,1278,184,1 7896,1939,185,0 8188,1653,186,0 8253,1923,185,0 8201,2228,187,1 7370,2300,188,0 7227,2627,189,0 7498,2688,188,0 7802,2632,190,1 7987,1756,185,0
8016,2064,185,0 7520,1955,191,1 7194,1717,192,0 5640,2369,193,0 5640,2688,193,0 5640,3027,194,0 5986,3256,195,0 6312,3110,196,0 6373,3381,195,0 6317,3684,197,1 5656,3778,198,0 5942,4071,199,0
5672,4135,198,0 5368,4084,200,1 5295,3253,201,0 4968,3110,202,0 4907,3381,201,0 4963,3684,203,1 5640,3403,204,1 5879,3077,205,0 3760,2369,206,0 3760,2688,206,0 3760,3027,207,0 4105,3254,208,0
4335,2862,209,0 4457,3032,208,0 4536,3259,210,1 4092,3579,211,0 4504,3667,212,0 4408,3854,211,0 4242,4028,213,1 3775,3778,214,0 3998,4156,215,0 3792,4192,214,0 3552,4165,216,1 3420,3564,217,0
3016,3667,218,0 3112,3854,217,0 3278,4028,219,1 3447,3194,220,0 3185,2862,221,0 3063,3032,220,0 2984,3259,222,1 3760,3403,223,1 3997,3076,224,0 1880,2369,225,0 1880,2688,225,0 1880,3027,226,0
2226,3256,227,0 2552,3110,228,0 2613,3381,227,0 2557,3684,229,1 1896,3778,230,0 2182,4071,231,0 1912,4135,230,0 1608,4084,232,1 1535,3253,233,0 1208,3110,234,0 1147,3381,233,0 1203,3684,235,1
2425,3430,227,0 1880,3403,236,1 2119,3077,237,0 0,-526,238,0 0,-996,238,0 0,-1457,238,0 0,-1918,238,0 0,-3027,239,0 -357,-3285,240,0 -682,-3134,241,0 -730,-3331,240,0 -715,-3564,242,0
-244,-3689,243,0 -528,-3912,244,0 -368,-4037,243,0 -150,-4121,245,0 244,-3689,246,0 528,-3912,247,0 368,-4037,246,0 150,-4121,248,0 357,-3285,249,0 682,-3134,250,0 730,-3331,249,0 715,-3564,251,0
0,-3403,252,0 -556,-2925,5,0 0,526,253,0 0,996,253,0 0,1457,253,0 0,1918,253,0 0,3027,254,0 373,3353,255,0 724,3285,256,0 723,3526,255,0 627,3782,257,0 16,3778,258,0
268,4085,259,0 32,4135,258,0 -238,4096,260,0 -373,3353,261,0 -724,3285,262,0 -723,3526,261,0 -627,3782,263,0 0,3403,264,0 625,3020,5,0 -1175,0,265,0 -1934,0,265,0 -3450,0,265,0
-4208,0,265,0 -7144,0,266,0 -7471,373,267,0 -7402,724,268,0 -7644,723,267,0 -7899,627,269,0 -7896,16,270,0 -8202,268,271,0 -8253,32,270,0 -8213,-238,272,0 -7471,-373,273,0 -7402,-724,274,0
-7644,-723,273,0 -7899,-627,275,0 -7520,0,276,0 1175,0,277,0 1934,0,277,0 3450,0,277,0 4208,0,277,0 7144,0,278,0 7471,-373,279,0 7402,-724,280,0 7644,-723,279,0 7899,-627,281,0
7896,-16,282,0 8202,-268,283,0 8253,-32,282,0 8213,238,284,0 7471,373,285,0 7402,724,286,0 7644,723,285,0 7899,627,287,0 7520,0,288,0 5715,978,5,0 -5715,978,5,0 5715,-978,5,0
-5715,-978,5,0 -1880,1542,289,2 -4700,837,290,2 1880,-1542,291,2 -4700,-837,292,2 -3760,-1875,293,2 1880,1542,294,2 3760,-1875,295,2 4700,-837,296,2 0,-2369,297,0 0,-2688,297,0 -271,-3142,240,0
-413,-3047,240,0 0,2369,297,0 0,2688,297,0 315,3197,255,0 465,3118,255,0 6486,0,298,0 2692,0,299,0 4967,0,298,0 5726,0,298,0 6806,0,298,0 7314,-315,279,0 7235,-465,279,0
7137,-625,300,0 -6486,0,298,0 -2692,0,299,0 -4967,0,298,0 -5726,0,298,0 -6806,0,298,0 -7314,315,267,0 -7235,465,267,0 -7137,625,301,0 -3134,-1145,302,0 -3760,-1373,297,0 -6486,-2369,297,0
-6749,-2782,303,0 -6984,-3215,303,0 -7774,-3826,303,0 -940,-2369,304,0 -2820,-2369,304,0 -4700,-2369,304,0 -6486,-978,303,0 -6242,-978,303,0 -5997,-978,303,0 -583,-479,305,0 3134,-1145,302,0 3760,-1373,297,0
6486,-2369,297,0 6749,-2782,303,0 6984,-3215,303,0 7774,-3826,303,0 940,-2369,304,0 2820,-2369,304,0 4700,-2369,304,0 6486,-978,303,0 6242,-978,303,0 5997,-978,303,0 583,-479,306,0 -3134,1145,302,0
-3760,1373,297,0 -6486,2369,297,0 -6749,2782,303,0 -6984,3215,303,0 -7774,3826,303,0 -940,2369,304,0 -2820,2369,304,0 -4700,2369,304,0 -6486,978,303,0 -6242,978,303,0 -5997,978,303,0 -583,479,307,0
3134,1145,302,0 3760,1373,297,0 6486,2369,297,0 6749,2782,303,0 6984,3215,303,0 7774,3826,303,0 940,2369,304,0 2820,2369,304,0 4700,2369,304,0 6486,978,303,0 6242,978,303,0 5997,978,303,0
583,479,308,0 -343,-3556,238,0 -499,-3686,309,0 343,-3556,310,0 499,-3686,311,0 271,-3142,312,0 556,-2925,313,0 -167,-2689,314,0 -362,-2765,315,0 167,-2689,316,0 362,-2765,317,0 236,3695,253,0
360,3849,318,0 -236,3695,319,0 -360,3849,320,0 -315,3197,321,0 -625,3020,322,0 205,2699,323,0 428,2808,324,0 -205,2699,253,0 -428,2808,325,0 7813,-236,277,0 7966,-360,326,0 7813,236,327,0
7966,360,328,0 7314,315,285,0 7137,625,329,0 6816,-205,330,0 6925,-428,331,0 6816,205,285,0 6925,428,332,0 -7813,236,333,0 -7966,360,334,0 -7813,-236,335,0 -7966,-360,336,0 -7314,-315,337,0
-7137,-625,338,0 -6816,205,339,0 -6925,428,340,0 -6816,-205,333,0 -6925,-428,341,0 -2144,-3670,342,0 -2283,-3811,343,0 -1616,-3670,344,0 -1477,-3811,345,0 -1655,-3101,346,0 -1651,-2903,347,0 -2120,-2710,348,0
-2366,-2853,349,0 -1640,-2710,342,0 -1394,-2853,350,0 -4024,-3670,351,0 -4163,-3811,352,0 -3496,-3670,353,0 -3357,-3811,354,0 -3535,-3101,355,0 -3531,-2903,356,0 -4000,-2710,357,0 -4246,-2853,358,0 -3520,-2710,351,0
-3274,-2853,359,0 -5998,-3517,360,0 -6170,-3621,361,0 -5282,-3517,362,0 -5110,-3621,363,0 -5435,-3087,364,0 -5411,-2903,365,0 -5833,-2696,366,0 -6048,-2793,367,0 -5447,-2696,368,0 -5232,-2793,369,0 -7788,-1691,370,0
-7928,-1553,371,0 -7788,-2219,372,0 -7928,-2358,373,0 -7218,-2180,374,0 -7020,-2184,375,0 -6827,-1715,376,0 -6971,-1470,377,0 -6827,-2195,378,0 -6971,-2441,379,0 1616,-3670,380,0 1477,-3811,381,0 2144,-3670,382,0
2283,-3811,383,0 2105,-3101,384,0 2109,-2903,385,0 1640,-2710,386,0 1394,-2853,387,0 2120,-2710,388,0 2366,-2853,389,0 3496,-3670,390,0 3357,-3811,391,0 4024,-3670,392,0 4163,-3811,393,0 3985,-3101,394,0
3989,-2903,395,0 3520,-2710,396,0 3274,-2853,397,0 4000,-2710,398,0 4246,-2853,399,0 5376,-3670,400,0 5237,-3811,401,0 5904,-3670,402,0 6043,-3811,403,0 5865,-3101,404,0 5869,-2903,405,0 5400,-2710,404,0
5154,-2853,406,0 5880,-2710,400,0 6126,-2853,407,0 7788,-2219,408,0 7928,-2358,409,0 7788,-1691,410,0 7928,-1553,411,0 7218,-1731,412,0 7020,-1726,413,0 6827,-2195,414,0 6971,-2441,415,0 6827,-1715,408,0
6971,-1470,416,0 -1616,3670,417,0 -1477,3811,418,0 -2144,3670,419,0 -2283,3811,420,0 -2105,3101,421,0 -2109,2903,422,0 -1640,2710,423,0 -1394,2853,424,0 -2120,2710,425,0 -2366,2853,426,0 -3402,3517,427,0
-3230,3621,428,0 -4118,3517,429,0 -4290,3621,430,0 -3965,3087,431,0 -3989,2903,432,0 -3567,2696,433,0 -3352,2793,434,0 -3953,2696,435,0 -4168,2793,436,0 -5376,3670,437,0 -5237,3811,438,0 -5904,3670,439,0
-6043,3811,440,0 -5865,3101,441,0 -5869,2903,442,0 -5400,2710,443,0 -5154,2853,444,0 -5880,2710,437,0 -6126,2853,445,0 -7788,2219,446,0 -7928,2358,447,0 -7788,1691,448,0 -7928,1553,449,0 -7218,1731,450,0
-7020,1726,451,0 -6827,2195,452,0 -6971,2441,453,0 -6827,1715,446,0 -6971,1470,454,0 2144,3670,455,0 2283,3811,456,0 1616,3670,457,0 1477,3811,458,0 1655,3101,459,0 1651,2903,460,0 2120,2710,461,0
2366,2853,462,0 1640,2710,459,0 1394,2853,463,0 4136,3418,464,0 4331,3460,465,0 3384,3402,466,0 3189,3460,467,0 3568,3080,468,0 3531,2903,469,0 3934,2633,470,0 4137,2709,471,0 3586,2633,472,0
3383,2709,473,0 5904,3670,474,0 6043,3811,475,0 5376,3670,476,0 5237,3811,477,0 5415,3101,478,0 5411,2903,479,0 5880,2710,474,0 6126,2853,480,0 5400,2710,476,0 5154,2853,481,0 7788,1691,482,0
7928,1553,483,0 7788,2219,484,0 7928,2358,485,0 7218,2180,486,0 7020,2184,487,0 6827,1715,488,0 6971,1470,489,0 6827,2195,482,0 6971,2441,490,0 -1880,-1542,491,0 -1880,-832,492,0 -1880,-1043,492,0
-1880,-1260,492,0 -2124,-1401,493,0 -2124,-1683,493,0 -1880,-1824,492,0 -1636,-1683,494,0 -1636,-1401,494,0 -2270,-1108,495,0 -2420,-1323,493,0 -2461,-1582,496,0 -2385,-1833,493,0 -2206,-2025,497,0 -1490,-1108,498,0
-1340,-1323,494,0 -1299,-1582,499,0 -1375,-1833,494,0 -1554,-2025,500,0 -1880,-1974,492,0 -1880,-2162,501,0 1880,-832,502,0 1880,-1043,502,0 1880,-1260,502,0 1636,-1401,503,0 1636,-1683,503,0 1880,-1824,502,0
2124,-1683,504,0 2124,-1401,504,0 1490,-1108,505,0 1340,-1323,503,0 1299,-1582,506,0 1375,-1833,503,0 1554,-2025,507,0 2270,-1108,508,0 2420,-1323,504,0 2461,-1582,509,0 2385,-1833,504,0 2206,-2025,510,0
1880,-1974,502,0 1880,-2162,511,0 1880,832,512,0 1880,1043,512,0 1880,1260,512,0 2124,1401,513,0 2124,1683,513,0 1880,1824,512,0 1636,1683,512,0 1636,1401,512,0 2270,1108,514,0 2420,1323,513,0
2461,1582,515,0 2385,1833,513,0 2206,2025,516,0 1490,1108,517,0 1340,1323,512,0 1299,1582,518,0 1375,1833,512,0 1554,2025,519,0 1880,1974,512,0 1880,2162,520,0 -1880,832,521,0 -1880,1043,521,0
-1880,1260,521,0 -1636,1401,522,0 -1636,1683,522,0 -1880,1824,521,0 -2124,1683,523,0 -2124,1401,523,0 -1490,1108,524,0 -1340,1323,522,0 -1299,1582,525,0 -1375,1833,522,0 -1554,2025,526,0 -2270,1108,527,0
-2420,1323,523,0 -2461,1582,528,0 -2385,1833,523,0 -2206,2025,529,0 -1880,1974,521,0 -1880,2162,530,0 -4700,-1546,531,0 -4700,-1335,531,0 -4700,-1119,531,0 -4456,-978,532,0 -4456,-696,532,0 -4700,-555,531,0
-4944,-696,533,0 -4944,-978,533,0 -4310,-1270,534,0 -4160,-1055,532,0 -4119,-796,535,0 -4195,-545,532,0 -4374,-353,536,0 -5090,-1270,537,0 -5240,-1055,533,0 -5281,-796,538,0 -5205,-545,533,0 -5026,-353,539,0
-4700,-404,531,0 -4700,-216,540,0 4700,-1546,541,0 4700,-1335,541,0 4700,-1119,541,0 4944,-978,542,0 4944,-696,542,0 4700,-555,541,0 4456,-696,543,0 4456,-978,543,0 5090,-1270,544,0 5240,-1055,542,0
5281,-796,545,0 5205,-545,542,0 5026,-353,546,0 4310,-1270,547,0 4160,-1055,543,0 4119,-796,548,0 4195,-545,543,0 4374,-353,549,0 4700,-404,541,0 4700,-216,550,0 -4700,1546,551,0 -4700,1335,551,0
-4700,1119,551,0 -4944,978,552,0 -4944,696,552,0 -4700,555,551,0 -4456,696,553,0 -4456,978,553,0 -5090,1270,554,0 -5240,1055,552,0 -5281,796,555,0 -5205,545,552,0 -5026,353,556,0 -4310,1270,557,0
-4160,1055,553,0 -4119,796,558,0 -4195,545,553,0 -4374,353,559,0 -4700,404,551,0 -4700,216,560,0 4700,837,561,0 4700,1546,562,0 4700,1335,562,0 4700,1119,562,0 4456,978,563,0 4456,696,563,0
4700,555,562,0 4944,696,564,0 4944,978,564,0 4310,1270,565,0 4160,1055,563,0 4119,796,566,0 4195,545,563,0 4374,353,567,0 5090,1270,568,0 5240,1055,564,0 5281,796,569,0 5205,545,564,0
5026,353,570,0 4700,404,562,0 4700,216,571,0 -3760,-1556,572,0 -3986,-1649,573,0 -4080,-1875,574,0 -3986,-2101,575,0 -3760,-2195,572,0 -3534,-2101,576,0 -3440,-1875,577,0 -3534,-1649,578,0 3760,-1556,579,0
3534,-1649,580,0 3440,-1875,581,0 3534,-2101,582,0 3760,-2195,579,0 3986,-2101,583,0 4080,-1875,584,0 3986,-1649,585,0 -3760,1875,586,0 -3760,1556,587,0 -3534,1649,588,0 -3440,1875,589,0 -3534,2101,590,0
-3760,2195,587,0 -3986,2101,591,0 -4080,1875,592,0 -3986,1649,593,0 3760,1875,594,0 3760,1556,595,0 3986,1649,596,0 4080,1875,597,0 3986,2101,598,0 3760,2195,595,0 3534,2101,599,0 3440,1875,600,0
3534,1649,601,0 0,-3403,602,0,360 0,-3403,603,0,360 0,-3403,604,0,360 0,-3403,605,0,360 0,3403,606,0,379 0,3403,607,0,379 0,3403,608,0,379 0,3403,609,0,379 7520,0,610,0,416 7520,0,611,0,416 7520,0,612,0,416
7520,0,613,0,416 -7520,0,614,0,398 -7520,0,615,0,398 -7520,0,616,0,398 -7520,0,617,0,398 -1880,-3403,618,0,85 -1880,-3403,619,0,85 -1880,-3403,620,0,85 -1880,-3403,621,0,85 -3760,-3403,622,0,68 -3760,-3403,623,0,68 -3760,-3403,624,0,68
-3760,-3403,625,0,68 -5640,-3403,626,0,48 -5640,-3403,627,0,48 -5640,-3403,628,0,48 -5640,-3403,629,0,48 -7520,-1955,630,0,27 -7520,-1955,631,0,27 -7520,-1955,632,0,27 -7520,-1955,633,0,27 1880,-3403,634,0,111 1880,-3403,635,0,111 1880,-3403,636,0,111
1880,-3403,637,0,111 3760,-3403,638,0,130 3760,-3403,639,0,130 3760,-3403,640,0,130 3760,-3403,641,0,130 5640,-3403,642,0,150 5640,-3403,643,0,150 5640,-3403,644,0,150 5640,-3403,645,0,150 7520,-1955,646,0,167 7520,-1955,647,0,167 7520,-1955,648,0,167
7520,-1955,649,0,167 -1880,3403,650,0,194 -1880,3403,651,0,194 -1880,3403,652,0,194 -1880,3403,653,0,194 -3760,3403,654,0,215 -3760,3403,655,0,215 -3760,3403,656,0,215 -3760,3403,657,0,215 -5640,3403,658,0,234 -5640,3403,659,0,234 -5640,3403,660,0,234
-5640,3403,661,0,234 -7520,1955,662,0,251 -7520,1955,663,0,251 -7520,1955,664,0,251 -7520,1955,665,0,251 1880,3403,666,0,337 1880,3403,667,0,337 1880,3403,668,0,337 1880,3403,669,0,337 3760,3403,670,0,319 3760,3403,671,0,319 3760,3403,672,0,319
3760,3403,673,0,319 5640,3403,674,0,294 5640,3403,675,0,294 5640,3403,676,0,294 5640,3403,677,0,294 7520,1955,678,0,277 7520,1955,679,0,277 7520,1955,680,0,277 7520,1955,681,0,277 -1880,-1542,682,0,705 -1880,-1542,683,0,705 -1880,-1542,684,0,705
-1880,-1542,685,0,705 1880,-1542,686,0,423 1880,-1542,687,0,423 1880,-1542,688,0,423 1880,-1542,689,0,423 1880,-1542,690,0,423 1880,-1542,691,0,423 1880,1542,692,0,426 1880,1542,693,0,426 1880,1542,694,0,426 1880,1542,695,0,426 -1880,1542,696,0,421
-1880,1542,697,0,421 -1880,1542,698,0,421 -1880,1542,699,0,421 -4700,-837,700,0,424 -4700,-837,701,0,424 -4700,-837,702,0,424 -4700,-837,703,0,424 4700,-837,704,0,428 4700,-837,705,0,428 4700,-837,706,0,428 4700,-837,707,0,428 -4700,837,708,0,422
-4700,837,709,0,422 -4700,837,710,0,422 -4700,837,711,0,422 4700,837,712,0,846 4700,837,713,0,846 4700,837,714,0,846 4700,837,715,0,846 -3760,-1875,716,0,425 -3760,-1875,717,0,425 -3760,-1875,718,0,425 -3760,-1875,719,0,425 3760,-1875,720,0,427
3760,-1875,721,0,427 3760,-1875,722,0,427 3760,-1875,723,0,427 -3760,1875,724,0,883 -3760,1875,725,0,883 -3760,1875,726,0,883 -3760,1875,727,0,883 3760,1875,728,0,892 3760,1875,729,0,892 3760,1875,730,0,892 3760,1875,731,0,892
""";

    internal const string Edges = """
0,339 339,340 340,341 341,342 342,429 429,430 0,362 362,363 363,364 364,365 365,433 433,434 0,399 399,400 400,438 438,401
401,402 402,439 439,440 440,437 437,441 0,381 381,382 382,446 446,383 383,384 384,447 447,448 448,445 445,449 0,1 1,2
2,3 3,453 453,454 454,4 4,5 5,455 455,456 456,457 457,6 6,458 458,7 70,71 50,51 29,30 8,9 429,459
459,70 70,460 460,50 50,461 461,29 29,455 455,8 8,462 462,445 462,463 463,464 464,420 339,465 465,1 0,87 87,88
88,89 89,466 466,467 467,90 90,91 91,468 468,469 469,470 470,92 92,471 471,93 94,95 113,114 132,133 152,153 429,472
472,94 94,473 473,113 113,474 474,132 132,468 468,152 152,475 475,437 475,476 476,477 477,419 339,478 478,87 0,169 169,170
170,171 171,479 479,480 480,172 172,173 173,481 481,482 482,483 483,174 174,484 484,175 176,177 196,197 217,218 236,237 433,485
485,176 176,486 486,196 196,487 487,217 217,481 481,236 236,488 488,445 488,489 489,490 490,418 362,491 491,169 0,253 253,254
254,255 255,492 492,493 493,256 256,257 257,494 494,495 495,496 496,258 258,497 497,259 321,322 296,297 279,280 260,261 433,498
498,321 321,499 499,296 296,500 500,279 279,494 494,260 260,501 501,437 501,502 502,503 503,417 362,504 504,253 1,381 87,399
169,381 253,399 430,511 511,512 344,345 345,346 346,347 505,506 348,349 349,350 350,351 352,353 353,354 354,355 507,508 356,357
357,358 358,359 430,513 513,514 509,510 431,432 432,361 430,343 343,360 343,431 431,344 344,505 505,348 348,352 352,507 507,356
356,509 509,343 434,521 521,522 367,368 368,369 369,370 515,516 371,372 372,373 373,374 517,518 375,376 376,377 377,378 434,523
523,524 519,520 435,436 436,380 434,366 366,379 366,435 435,367 367,515 515,371 371,517 517,375 375,519 519,366 441,531 531,532
404,405 405,406 406,407 525,526 408,409 409,410 410,411 527,528 412,413 413,414 414,415 441,533 533,534 529,530 442,443 443,444
441,403 403,416 403,442 442,404 404,525 525,408 408,527 527,412 412,529 529,403 449,541 541,542 386,387 387,388 388,389 535,536
390,391 391,392 392,393 537,538 394,395 395,396 396,397 449,543 543,544 539,540 450,451 451,452 449,385 385,398 385,450 450,386
386,535 535,390 390,537 537,394 394,539 539,385 71,551 551,552 73,74 74,75 75,76 545,546 77,78 78,79 79,80 547,548
81,82 82,83 83,84 71,553 553,554 549,550 71,72 72,85 72,86 86,73 73,545 545,77 77,547 547,81 81,549 549,72
51,561 561,562 53,54 54,55 55,56 55,65 555,556 57,58 58,59 59,60 59,66 557,558 61,62 62,63 63,64 63,67
51,563 563,564 559,560 51,52 52,68 52,69 69,53 53,555 555,57 57,557 557,61 61,559 559,52 30,571 571,572 32,33
33,34 34,35 565,566 36,37 37,38 38,39 40,41 41,42 42,43 567,568 44,45 45,46 46,47 30,573 573,574 569,570
30,31 31,48 31,49 49,32 32,565 565,36 36,40 40,567 567,44 44,569 569,31 9,581 581,582 11,12 12,13 13,14
13,23 575,576 15,16 16,17 17,18 16,24 17,26 577,578 19,20 20,21 21,22 21,25 9,583 583,584 579,580 9,10
10,27 10,28 28,11 11,575 575,15 15,577 577,19 19,579 579,10 95,591 591,592 97,98 98,99 99,100 585,586 101,102
102,103 103,104 102,109 103,110 587,588 105,106 106,107 107,108 95,593 593,594 589,590 95,96 96,111 96,112 112,97 97,585
585,101 101,587 587,105 105,589 589,96 114,601 601,602 116,117 117,118 118,119 118,129 595,596 120,121 121,122 122,123 122,128
597,598 124,125 125,126 126,127 114,603 603,604 599,600 114,115 115,130 115,131 131,116 116,595 595,120 120,597 597,124 124,599
599,115 133,611 611,612 135,136 136,137 137,138 137,149 605,606 139,140 140,141 141,142 140,147 141,148 607,608 143,144 144,145
145,146 133,613 613,614 609,610 133,134 134,150 134,151 151,135 135,605 605,139 139,607 607,143 143,609 609,134 153,621 621,622
155,156 156,157 157,158 615,616 159,160 160,161 161,162 617,618 163,164 164,165 165,166 153,623 623,624 619,620 153,154 154,167
154,168 168,155 155,615 615,159 159,617 617,163 163,619 619,154 177,631 631,632 179,180 180,181 181,182 181,193 625,626 183,184
184,185 185,186 184,191 185,192 627,628 187,188 188,189 189,190 177,633 633,634 629,630 177,178 178,194 178,195 195,179 179,625
625,183 183,627 627,187 187,629 629,178 197,641 641,642 199,200 200,201 201,202 635,636 203,204 204,205 205,206 207,208 208,209
209,210 637,638 211,212 212,213 213,214 197,643 643,644 639,640 197,198 198,215 198,216 216,199 199,635 635,203 203,207 207,637
637,211 211,639 639,198 218,651 651,652 220,221 221,222 222,223 222,233 645,646 224,225 225,226 226,227 226,232 647,648 228,229
229,230 230,231 218,653 653,654 649,650 218,219 219,234 219,235 235,220 220,645 645,224 224,647 647,228 228,649 649,219 237,661
661,662 239,240 240,241 241,242 655,656 243,244 244,245 245,246 657,658 247,248 248,249 249,250 237,663 663,664 659,660 237,238
238,251 238,252 252,239 239,655 655,243 243,657 657,247 247,659 659,238 322,671 671,672 324,325 325,326 326,327 326,336 665,666
328,329 329,330 330,331 667,668 332,333 333,334 334,335 322,673 673,674 669,670 322,323 323,337 323,338 338,324 324,665 665,328
328,667 667,332 332,669 669,323 297,681 681,682 299,300 300,301 301,302 675,676 303,304 304,305 305,306 307,308 308,309 309,310
311,312 312,313 313,314 677,678 315,316 316,317 317,318 297,683 683,684 679,680 297,298 298,319 298,320 320,299 299,675 675,303
303,307 307,311 311,677 677,315 315,679 679,298 280,691 691,692 282,283 283,284 284,285 685,686 286,287 287,288 288,289 687,688
290,291 291,292 292,293 280,693 693,694 689,690 280,281 281,294 281,295 295,282 282,685 685,286 286,687 687,290 290,689 689,281
261,701 701,702 263,264 264,265 265,266 695,696 267,268 268,269 269,270 268,275 269,276 697,698 271,272 272,273 273,274 261,703
703,704 699,700 261,262 262,277 262,278 278,263 263,695 695,267 267,697 697,271 271,699 699,262 2,706 706,707 707,708 708,709
709,710 710,711 711,712 712,713 713,708 711,705 714,715 715,716 716,717 717,718 709,715 710,717 719,720 720,721 721,722 722,723
713,720 712,722 711,724 724,725 88,726 726,727 727,728 728,729 729,730 730,731 731,732 732,733 733,728 731,423 734,735 735,736
736,737 737,738 729,735 730,737 739,740 740,741 741,742 742,743 733,740 732,742 731,744 744,745 254,746 746,747 747,748 748,749
749,750 750,751 751,752 752,753 753,748 751,426 754,755 755,756 756,757 757,758 749,755 750,757 759,760 760,761 761,762 762,763
753,760 752,762 751,764 764,765 170,766 766,767 767,768 768,769 769,770 770,771 771,772 772,773 773,768 771,421 774,775 775,776
776,777 777,778 769,775 770,777 779,780 780,781 781,782 782,783 773,780 772,782 771,784 784,785 4,786 786,787 787,788 788,789
789,790 790,791 791,792 792,793 793,788 791,424 794,795 795,796 796,797 797,798 789,795 790,797 799,800 800,801 801,802 802,803
793,800 792,802 791,804 804,805 90,806 806,807 807,808 808,809 809,810 810,811 811,812 812,813 813,808 811,428 814,815 815,816
816,817 817,818 809,815 810,817 819,820 820,821 821,822 822,823 813,820 812,822 811,824 824,825 172,826 826,827 827,828 828,829
829,830 830,831 831,832 832,833 833,828 831,422 834,835 835,836 836,837 837,838 829,835 830,837 839,840 840,841 841,842 842,843
833,840 832,842 831,844 844,845 256,847 847,848 848,849 849,850 850,851 851,852 852,853 853,854 854,849 852,846 855,856 856,857
857,858 858,859 850,856 851,858 860,861 861,862 862,863 863,864 854,861 853,863 852,865 865,866 867,868 868,869 869,870 870,871
871,872 872,873 873,874 874,867 454,867 871,425 875,876 876,877 877,878 878,879 879,880 880,881 881,882 882,875 467,875 879,427
884,885 885,886 886,887 887,888 888,889 889,890 890,891 891,884 480,884 888,883 893,894 894,895 895,896 896,897 897,898 898,899
899,900 900,893 493,893 897,892
""";

    internal const string Plates = """
The Deck|arm|0|-3403|874|376|733|t|0||0|258|30|343 360 430 511 512 361 345 346 347 349 350 351 355 354 353 359 358 357 510 514 513 344 505 506 348 352 507 508 356 509 431 432
The Hollow|arm|0|3403|874|376|733|b|0||0|222|46|366 379 434 521 522 380 368 369 370 372 373 374 378 377 376 520 524 523 367 515 516 371 517 518 375 519 435 436
The Faces|arm|7520|0|874|376|733|t|0||0|312|26|403 416 441 531 532 444 405 406 407 409 410 411 415 414 413 530 534 533 404 525 526 408 527 528 412 529 442 443
The Wardens|arm|-7520|0|874|376|733|t|0||0|14|34|385 398 449 541 542 452 387 388 389 391 392 393 397 396 395 540 544 543 386 535 536 390 537 538 394 539 450 451
Essence|arm|-1880|-3403|874|376|733|t|15734||0|196|34|72 85 71 551 552 74 75 76 78 79 80 84 83 82 554 553 73 545 546 77 547 548 81 549 550 86
Beasts|arm|-3760|-3403|874|376|733|t|20087||0|24|40|52 68 51 561 562 54 55 56 58 59 60 64 63 62 564 563 53 65 555 556 57 66 557 558 61 67 559 560 69
Ritual|arm|-5640|-3403|874|376|733|t|14254||0|356|44|31 48 30 571 572 33 34 35 37 38 39 43 42 41 47 46 45 574 573 32 565 566 36 40 567 568 44 569 570 49
Harvest|arm|-7520|-1955|874|376|733|t|13520||0|96|30|10 27 9 581 582 12 13 14 16 17 18 22 21 20 584 583 11 23 575 576 15 24 26 577 578 19 25 579 580 28
Legion|arm|1880|-3403|874|376|733|t|13727||0|44|42|96 111 95 591 592 98 99 100 102 103 104 108 107 106 594 593 97 585 586 101 109 110 587 588 105 589 590 112
Expedition|arm|3760|-3403|874|376|733|t|14936||0|212|32|115 130 114 601 602 117 118 119 121 122 123 127 126 125 604 603 116 129 595 596 120 128 597 598 124 599 600 131
Heist|arm|5640|-3403|874|376|733|t|13897||0|168|26|134 150 133 611 612 136 137 138 140 141 142 146 145 144 614 613 135 149 605 606 139 147 148 607 608 143 609 610 151
Betrayal|arm|7520|-1955|874|376|733|t|20089||0|330|26|154 167 153 621 622 156 157 158 160 161 162 166 165 164 624 623 155 615 616 159 617 618 163 619 620 168
Blight|arm|-1880|3403|874|376|733|b|13871||0|72|34|178 194 177 631 632 180 181 182 184 185 186 190 189 188 634 633 179 193 625 626 183 191 192 627 628 187 629 630 195
Abyss|arm|-3760|3403|874|376|733|b|13957||0|146|34|198 215 197 641 642 200 201 202 204 205 206 210 209 208 214 213 212 644 643 199 635 636 203 207 637 638 211 639 640 216
Delirium|arm|-5640|3403|874|376|733|b|13863||0|218|10|219 234 218 651 652 221 222 223 225 226 227 231 230 229 654 653 220 233 645 646 224 232 647 648 228 649 650 235
Delve|arm|-7520|1955|874|376|733|b|20090||0|186|44|238 251 237 661 662 240 241 242 244 245 246 250 249 248 664 663 239 655 656 243 657 658 247 659 660 252
Incursion|arm|1880|3403|874|376|733|b|20088||0|126|28|323 337 322 671 672 325 326 327 329 330 331 335 334 333 674 673 324 336 665 666 328 667 668 332 669 670 338
Breach|arm|3760|3403|931|376|790|b|13510||0|282|34|298 319 297 681 682 300 301 302 304 305 306 308 309 310 314 313 312 318 317 316 684 683 299 675 676 303 307 311 677 678 315 679 680 320
Ultimatum|arm|5640|3403|874|376|733|b|19233||0|34|46|281 294 280 691 692 283 284 285 287 288 289 293 292 291 694 693 282 685 686 286 687 688 290 689 690 295
Beyond|arm|7520|1955|874|376|733|b|16706||0|8|42|262 277 261 701 702 264 265 266 268 269 270 274 273 272 704 703 263 695 696 267 275 276 697 698 271 699 700 278
Boss Rush|mid|-1880|-1542|724|282|583|m|0|150,837,1|0|4|30|705 706 707 708 709 710 711 712 713 714 715 716 717 718 719 720 721 722 723 724 725
Strongboxes|mid|1880|-1542|724|282|583|m|0|-150,837,-1|0|30|26|423 726 727 728 729 730 731 732 733 734 735 736 737 738 739 740 741 742 743 744 745
Divination Cards|mid|1880|1542|724|282|583|m|0|-150,-837,-1|0|206|22|426 746 747 748 749 750 751 752 753 754 755 756 757 758 759 760 761 762 763 764 765
Shrines|mid|-1880|1542|724|282|583|m|0|150,-837,1|0|48|24|421 766 767 768 769 770 771 772 773 774 775 776 777 778 779 780 781 782 783 784 785
Rogue Exiles|mid|-4700|-837|724|282|583|m|0|-150,-855,-1|0|16|20|424 786 787 788 789 790 791 792 793 794 795 796 797 798 799 800 801 802 803 804 805
Scarabs|mid|4700|-837|724|282|583|m|0|150,-855,1|0|40|28|428 806 807 808 809 810 811 812 813 814 815 816 817 818 819 820 821 822 823 824 825
Spirits|mid|-4700|837|724|282|583|m|0|-150,855,-1|0|164|18|422 826 827 828 829 830 831 832 833 834 835 836 837 838 839 840 841 842 843 844 845
Map Modifiers|mid|4700|837|724|282|583|m|0|150,855,1|0|232|20|846 847 848 849 850 851 852 853 854 855 856 857 858 859 860 861 862 863 864 865 866
Harbingers|mid|-3760|-1875|442|320|0|m|0|-451,-263,-1|1|200|26|425 867 868 869 870 871 872 873 874
Vaal Areas|mid|3760|-1875|442|320|0|m|0|451,-263,1|1|352|26|427 875 876 877 878 879 880 881 882
Packs|mid|-3760|1875|442|320|0|m|0|-451,263,-1|1|90|14|883 884 885 886 887 888 889 890 891
Riches|mid|3760|1875|442|320|0|m|0|451,263,1|1|46|34|892 893 894 895 896 897 898 899 900
""";

    internal const string Masteries = """
360|Mastery of the Deck
379|Mastery of the Hollow
416|Mastery of the Faces
398|Mastery of the Wardens
85|Mastery of Essences
68|Mastery of the Hunt
48|Mastery of Blood
27|Mastery of the Grove
111|Mastery of War
130|Mastery of the Dig
150|Mastery of Thieves
167|Mastery of Secrets
194|Mastery of the Root
215|Mastery of the Abyss
234|Mastery of the Fog
251|Mastery of the Mine
337|Mastery of the Temple
319|Mastery of the Hand
294|Mastery of the Wager
277|Mastery of the Tear
705|Mastery of Kings
423|Mastery of Locks
426|Mastery of Cards
421|Mastery of Shrines
424|Mastery of Exiles
428|Mastery of Scarabs
422|Mastery of Spirits
846|Mastery of Ink
425|Mastery of Harbingers
427|Mastery of the Vaal
883|Mastery of Numbers
892|Mastery of Riches
""";
}

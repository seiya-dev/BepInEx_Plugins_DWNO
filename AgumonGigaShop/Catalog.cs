namespace AgumonGigaShop;

public sealed partial class Plugin
{
    // Same order as the shop menu, excluding Leave. Zero uses the game price.
    static readonly (int Price, uint[] Items)[] Catalog =
    {
        // Recovery Items
        (0, new uint[]
        {
            ItemId("item_other_001"), // Portable Toilet (150)
            ItemId("item_other_002"), // Auto-Pilot (800)
            ItemId("item_other_003"), // Bandage (300)
            ItemId("item_other_004"), // Medicine (2500)
            ItemId("item_recover_001"), // Recovery Disk (100)
            ItemId("item_recover_002"), // Medium Recovery Disk (250)
            ItemId("item_recover_003"), // Large Recovery Disk (750)
            ItemId("item_recover_004"), // Super Recovery Disk (1500)
            ItemId("item_recover_005"), // Large Recovery Holo-Disk (1000)
            ItemId("item_recover_006"), // Super Recovery Holo-Disk (2000)
            ItemId("item_recover_009"), // MP Disk (100)
            ItemId("item_recover_010"), // Medium MP Disk (250)
            ItemId("item_recover_011"), // Large MP Disk (750)
            ItemId("item_recover_012"), // Large MP Holo-Disk (1000)
            ItemId("item_recover_015"), // Double Disk (1000)
            ItemId("item_recover_016"), // Large Double Disk (2000)
            ItemId("item_recover_017"), // Super Double Disk (3000)
            ItemId("item_recover_018"), // Super Double Holo-Disk (5500)
            ItemId("item_battle_025"), // Remedy Disk (250)
            ItemId("item_battle_026"), // Full Remedy Disk (1000)
            ItemId("item_battle_027"), // Remedy Holo-Disk (500)
            ItemId("item_battle_028"), // Full Remedy Holo-Disk (2500)
            ItemId("item_battle_029"), // Regen Disk (500)
            ItemId("item_battle_030"), // Super Regen Disk (2500)
            ItemId("item_other_020"), // Stealth Chip (1500)
        }),
        // Battle Items
        (0, new uint[]
        {
            ItemId("item_battle_001"), // Attack Plugin (100)
            ItemId("item_battle_002"), // Attack Plugin S (500)
            ItemId("item_battle_003"), // Attack Plugin X (1500)
            ItemId("item_battle_004"), // Defense Plugin (100)
            ItemId("item_battle_005"), // Defense Plugin S (500)
            ItemId("item_battle_006"), // Defense Plugin X (1500)
            ItemId("item_battle_007"), // Utility Plugin (1000)
            ItemId("item_battle_008"), // Utility Plugin S (2000)
            ItemId("item_battle_009"), // Utility Plugin X (5000)
            ItemId("item_battle_010"), // Attack Booster S (1500)
            ItemId("item_battle_011"), // Attack Booster X (3000)
            ItemId("item_battle_012"), // Defense Booster S (1500)
            ItemId("item_battle_013"), // Defense Booster X (3000)
            ItemId("item_battle_014"), // Utility Booster S (3000)
            ItemId("item_battle_015"), // Utility Booster X (7500)
        }),
        // Stat Chips
        (0, new uint[]
        {
            ItemId("item_other_005"), // HP Chip (5000)
            ItemId("item_other_006"), // MP Chip (5000)
            ItemId("item_other_007"), // Strength Chip (5000)
            ItemId("item_other_008"), // Stamina Chip (5000)
            ItemId("item_other_009"), // Wisdom Chip (5000)
            ItemId("item_other_010"), // Speed Chip (5000)
            ItemId("item_other_011"), // Devil Chip A (2500)
            ItemId("item_other_012"), // Devil Chip D (2500)
            ItemId("item_other_013"), // Devil Chip E (2500)
            ItemId("item_other_014"), // HP Chip Mini (2500)
            ItemId("item_other_015"), // MP Chip Mini (2500)
            ItemId("item_other_016"), // Strength Chip Mini (2500)
            ItemId("item_other_017"), // Stamina Chip Mini (2500)
            ItemId("item_other_018"), // Wisdom Chip Mini (2500)
            ItemId("item_other_019"), // Speed Chip Mini (2500)
        }),
        // Digivolution Items
        (0, new uint[]
        {
            ItemId("item_evolution_001"), // Onychauxite (1000)
            ItemId("item_evolution_002"), // Lupargentite (1000)
            ItemId("item_evolution_003"), // Flagralacite (1000)
            ItemId("item_evolution_004"), // Sacravestite (1000)
            ItemId("item_evolution_005"), // Galeamite (1000)
            ItemId("item_evolution_006"), // Cornargentite (1000)
            ItemId("item_evolution_007"), // Spinaviridite (1000)
            ItemId("item_evolution_008"), // Felideusite (1000)
            ItemId("item_evolution_009"), // Dracocursite (1000)
            ItemId("item_evolution_011"), // Frumentadgressite (1000)
            ItemId("item_evolution_012"), // Porphyrinite (1000)
            ItemId("item_evolution_013"), // Armacanisite (1000)
            ItemId("item_evolution_014"), // Leporobscurite (1000)
            ItemId("item_evolution_015"), // Campanavulpesite (1000)
            ItemId("item_evolution_016"), // Bestiapugnite (1000)
            ItemId("item_evolution_018"), // Tonitrumagusite (1000)
            ItemId("item_evolution_019"), // Magusalaite (1000)
            ItemId("item_evolution_020"), // Virtumilitite (1000)
            ItemId("item_evolution_021"), // Displodungulite (1000)
            ItemId("item_evolution_023"), // Animossisite (1000)
            ItemId("item_evolution_024"), // Leorectite (1000)
            ItemId("item_evolution_025"), // Ignisite (1000)
            ItemId("item_evolution_027"), // Holusagerite (1000)
            ItemId("item_evolution_029"), // Belluite (1000)
            ItemId("item_evolution_032"), // Mareserpensite (1000)
            ItemId("item_evolution_033"), // Caesaforfexite (1000)
            ItemId("item_evolution_034"), // Armaferrite (1000)
            ItemId("item_evolution_037"), // Inanarborite (1000)
            ItemId("item_evolution_038"), // Reliquite (1000)
            ItemId("item_evolution_039"), // Pilagelumite (1000)
            ItemId("item_evolution_040"), // Frigusanimite (1000)
            ItemId("item_evolution_041"), // Caelamorite (1000)
            ItemId("item_evolution_042"), // Catullargentite (1000)
            ItemId("item_evolution_043"), // Fremilupusite (1000)
            ItemId("item_evolution_044"), // Umbralaite (1000)
            ItemId("item_evolution_045"), // Felitenebrite (1000)
            ItemId("item_evolution_047"), // Ventanimite (1000)
            ItemId("item_evolution_048"), // Protegaurite (1000)
            ItemId("item_evolution_049"), // Nymphavulpesite (1000)
            ItemId("item_evolution_050"), // Rubemilitite (1000)
            ItemId("item_evolution_051"), // Aurimilitite (1000)
            ItemId("item_evolution_052"), // Aliquaestite (1000)
            ItemId("item_evolution_053"), // Indicungulite (1000)
            ItemId("item_evolution_054"), // Luparcanite (1000)
            ItemId("item_evolution_055"), // Holurufite (1000)
            ItemId("item_evolution_056"), // Grandimagite (1000)
            ItemId("item_evolution_057"), // Crystallumagite (1000)
            ItemId("item_evolution_058"), // Perdepupite (1000)
            ItemId("item_evolution_059"), // Ossoculite (1000)
            ItemId("item_evolution_060"), // Extracaptivite (1000)
            ItemId("item_evolution_061"), // Verteconligite (1000)
            ItemId("item_evolution_062"), // Vertecandescite (1000)
            ItemId("item_evolution_063"), // Dracocatullite (1000)
            ItemId("item_evolution_064"), // Dracoturbidite (1000)
            ItemId("item_evolution_065"), // Feliprudentite (1000)
            ItemId("item_evolution_066"), // Ferrumachinice (2000)
            ItemId("item_evolution_067"), // Lupugnice (2000)
            ItemId("item_evolution_068"), // Caelumagnice (2000)
            ItemId("item_evolution_069"), // Argentalice (2000)
            ItemId("item_evolution_070"), // Rexicornice (2000)
            ItemId("item_evolution_071"), // Maripecusice (2000)
            ItemId("item_evolution_072"), // Lilice (2000)
            ItemId("item_evolution_073"), // Sacrarcice (2000)
            ItemId("item_evolution_074"), // Dracobestiolice (2000)
            ItemId("item_evolution_076"), // Geminalaminice (2000)
            ItemId("item_evolution_077"), // Scitiferinice (2000)
            ItemId("item_evolution_078"), // Altisolumice (2000)
            ItemId("item_evolution_079"), // Fortunice (2000)
            ItemId("item_evolution_080"), // Extimicelerice (2000)
            ItemId("item_evolution_082"), // Bellatoralice (2000)
            ItemId("item_evolution_083"), // Noxipretiosice (2000)
            ItemId("item_evolution_084"), // Nymphalice (2000)
            ItemId("item_evolution_086"), // Parvuliplumbice (2000)
            ItemId("item_evolution_087"), // Parvularmice (2000)
            ItemId("item_evolution_089"), // Sacramagice (2000)
            ItemId("item_evolution_090"), // Dirumpimpetice (2000)
            ItemId("item_evolution_091"), // Tenebrossice (2000)
            ItemId("item_evolution_092"), // Nigeribrachice (2000)
            ItemId("item_evolution_093"), // Dracobrachice (2000)
            ItemId("item_evolution_094"), // Blancorexice (2000)
            ItemId("item_evolution_095"), // Pugnusice (2000)
            ItemId("item_evolution_098"), // Caerulignice (2000)
            ItemId("item_evolution_101"), // Tonitrulaminice (2000)
            ItemId("item_evolution_102"), // Malisarculice (2000)
            ItemId("item_evolution_107"), // Quantice (2000)
            ItemId("item_evolution_109"), // Lapsapraecepice (2000)
            ItemId("item_evolution_110"), // Machinindicice (2000)
            ItemId("item_evolution_111"), // Lupumbrice (2000)
            ItemId("item_evolution_112"), // Caerulicornice (2000)
            ItemId("item_evolution_113"), // Lutelaminice (2000)
            ItemId("item_evolution_114"), // Arcanalaminice (2000)
            ItemId("item_evolution_115"), // Auriferinice (2000)
            ItemId("item_evolution_116"), // Quinquelementice (2000)
            ItemId("item_evolution_117"), // Viaplenice (2000)
            ItemId("item_evolution_118"), // Malicoluberice (2000)
            ItemId("item_evolution_119"), // Risicoelice (2000)
            ItemId("item_evolution_120"), // Amorostice (2000)
            ItemId("item_evolution_121"), // Pugnilignice (2000)
            ItemId("item_evolution_122"), // Mortiperditice (2000)
            ItemId("item_evolution_123"), // Felimagice (2000)
            ItemId("item_evolution_124"), // Fortidracine (5000)
            ItemId("item_evolution_125"), // Solluxine (5000)
            ItemId("item_evolution_126"), // Tormentilupine (5000)
            ItemId("item_evolution_128"), // Phoenixine (5000)
            ItemId("item_evolution_129"), // Archangeline (5000)
            ItemId("item_evolution_130"), // Ferrigaleatine (5000)
            ItemId("item_evolution_131"), // Stiriacine (5000)
            ItemId("item_evolution_132"), // Bellaspinine (5000)
            ItemId("item_evolution_133"), // Sacradracine (5000)
            ItemId("item_evolution_134"), // Oceadivine (5000)
            ItemId("item_evolution_135"), // Armaesquetrine (5000)
            ItemId("item_evolution_137"), // Lanceaesquetrine (5000)
            ItemId("item_evolution_138"), // Gravivestitine (5000)
            ItemId("item_evolution_139"), // Sophicoeline (5000)
            ItemId("item_evolution_140"), // Veneficiflorine (5000)
            ItemId("item_evolution_141"), // Umbrilunine (5000)
            ItemId("item_evolution_143"), // Indicaesquetrine (5000)
            ItemId("item_evolution_144"), // Tenebrivirine (5000)
            ItemId("item_evolution_145"), // Cupidimagine (5000)
            ItemId("item_evolution_146"), // Justivine (5000)
            ItemId("item_evolution_148"), // Pulcineline (5000)
            ItemId("item_evolution_149"), // Superbimagine (5000)
            ItemId("item_evolution_150"), // Hebetimpetine (5000)
            ItemId("item_evolution_151"), // Censurexine (5000)
            ItemId("item_evolution_152"), // Infinitine (5000)
            ItemId("item_evolution_153"), // Impetimagine (5000)
            ItemId("item_evolution_155"), // Supermyriadine (5000)
            ItemId("item_evolution_156"), // Invidimagine (5000)
            ItemId("item_evolution_157"), // Candescaesquetrine (5000)
            ItemId("item_evolution_158"), // Hatchetrambine (5000)
            ItemId("item_evolution_159"), // Iramagine (5000)
            ItemId("item_evolution_162"), // Machinimarine (5000)
            ItemId("item_evolution_163"), // Magiforcepine (5000)
            ItemId("item_evolution_165"), // Incurimagine (5000)
            ItemId("item_evolution_166"), // Fortimagine (5000)
            ItemId("item_evolution_167"), // Dracaesquetrine (5000)
            ItemId("item_evolution_168"), // Larvidivine (5000)
            ItemId("item_evolution_169"), // Duraesquetrine (5000)
            ItemId("item_evolution_170"), // Arcaesquetrine (5000)
            ItemId("item_evolution_171"), // Cranaesquetrine (5000)
            ItemId("item_evolution_172"), // Purinegrine (5000)
            ItemId("item_evolution_173"), // Negrilupine (5000)
            ItemId("item_evolution_174"), // Immiscechaosine (5000)
            ItemId("item_evolution_175"), // Hederafoline (5000)
            ItemId("item_evolution_176"), // Auctimaline (5000)
            ItemId("item_evolution_177"), // Supersimine (5000)
            ItemId("item_evolution_178"), // Impudentine (5000)
            ItemId("item_evolution_179"), // Locicoeline (5000)
            ItemId("item_evolution_180"), // Imperadracine (5000)
            ItemId("item_evolution_182"), // Bestaesquetrine (5000)
            ItemId("item_evolution_183"), // Justitaesquetrine (5000)
            ItemId("item_evolution_184"), // Misericordisenexine (5000)
            ItemId("item_evolution_185"), // Negraesquetrine (5000)
            ItemId("item_evolution_186"), // Studaesquetrine (5000)
            ItemId("item_evolution_187"), // Magicoeline (5000)
            ItemId("item_evolution_200"), // Swordivine (5000)
            ItemId("item_evolution_201"), // Lunadivine (5000)
            ItemId("item_evolution_202"), // Shadracotine (5000)
            ItemId("item_evolution_203"), // Heropotentatine (5000)
            ItemId("item_evolution_204"), // Sollupusine (5000)
            ItemId("item_evolution_208"), // Draconite (5000)
            ItemId("item_evolution_209"), // Dracoferocetine (5000)
            ItemId("item_evolution_188"), // Salicelerine (10000)
            ItemId("item_evolution_190"), // Imperapugnine (10000)
            ItemId("item_evolution_191"), // Sacrimperine (10000)
            ItemId("item_evolution_192"), // Septamagine (10000)
            ItemId("item_evolution_194"), // Interitine (10000)
            ItemId("item_evolution_195"), // Rufaesquetrine (10000)
            ItemId("item_evolution_196"), // Summaesquetrine (10000)
            ItemId("item_evolution_197"), // Summanegrine (10000)
            ItemId("item_evolution_198"), // Ministerine (10000)
            ItemId("item_evolution_199"), // Mutatinegrine (10000)
            ItemId("item_evolution_205"), // Crenasolarine (10000)
            ItemId("item_evolution_206"), // Crenaspine (10000)
            ItemId("item_evolution_207"), // Eddimansine (10000)
            ItemId("item_evolution_210"), // Pernicite (10000)
        }),
        // Food
        (0, new uint[]
        {
            ItemId("item_food_001"), // Meat (100)
            ItemId("item_food_002"), // Hunk of Meat (300)
            ItemId("item_food_003"), // Best Meat (1000)
            ItemId("item_food_004"), // Well Done Meat (1500)
            ItemId("item_food_005"), // Rotten Meat (50)
            ItemId("item_food_006"), // Marbled Beef (2000)
            ItemId("item_food_007"), // Cube Meat (2500)
            ItemId("item_food_008"), // Steel Meat (3000)
            ItemId("item_food_009"), // Colorful Meat (5000)
            ItemId("item_food_013"), // Cheerful Apple (100)
            ItemId("item_food_014"), // Conductor Lemon (200)
            ItemId("item_food_015"), // Golden Acorn (4000)
            ItemId("item_food_016"), // Baby Strawberry (500)
            ItemId("item_food_017"), // Celestial Chestnut (500)
            ItemId("item_food_018"), // Orange Banana (1000)
            ItemId("item_food_019"), // Rotting Melon (30000)
            ItemId("item_food_020"), // Cloudy Orange (1500)
            ItemId("item_food_021"), // Confusion Cherry (2000)
            ItemId("item_food_025"), // Ginseng (300)
            ItemId("item_food_026"), // Sakura Bird Radish (300)
            ItemId("item_food_027"), // Obscure Onion (300)
            ItemId("item_food_028"), // Drizzle Cabbage (800)
            ItemId("item_food_029"), // Soft Gold Pumpkin (5000)
            ItemId("item_food_030"), // Spotted Tomato (1000)
            ItemId("item_food_031"), // Jaguar Potato (1500)
            ItemId("item_food_032"), // Kamon Aubergine (2000)
            ItemId("item_food_033"), // Mandrake (5000)
            ItemId("item_food_037"), // Digistalk (100)
            ItemId("item_food_038"), // Green Digistalk (200)
            ItemId("item_food_039"), // Frostcut Mushroom (500)
            ItemId("item_food_040"), // Unlucky Shroom (500)
            ItemId("item_food_041"), // Deluxe Mushroom (2000)
            ItemId("item_food_042"), // Fighty Fungus (1000)
            ItemId("item_food_043"), // Celebration Nameko (3000)
            ItemId("item_food_044"), // Coriander (3000)
            ItemId("item_food_045"), // Scratchy Grass (100)
            ItemId("item_food_049"), // Salty Fruit (100)
            ItemId("item_food_050"), // Quick Fruit (100)
            ItemId("item_food_051"), // Acrid Fruit (100)
            ItemId("item_food_052"), // Rolly Fruit (100)
            ItemId("item_food_053"), // Duty Fruit (300)
            ItemId("item_food_054"), // Dozy Fruit (300)
            ItemId("item_food_055"), // Az Nut (300)
            ItemId("item_food_056"), // Cobb Fruit (500)
            ItemId("item_food_057"), // Oily Fruit (500)
            ItemId("item_food_061"), // Digital Ion Water (100)
            ItemId("item_food_062"), // Neon Drink (200)
            ItemId("item_food_063"), // File Soda (300)
            ItemId("item_food_064"), // Infini-Water (300)
            ItemId("item_food_065"), // Hot Water (300)
            ItemId("item_food_066"), // Absolute Zero Water (300)
            ItemId("item_food_067"), // Triangular Milk (300)
            ItemId("item_food_068"), // Deep Sea Essence (300)
            ItemId("item_food_069"), // Phantom Nectar (5000)
            ItemId("item_food_073"), // Digifry (200)
            ItemId("item_food_074"), // Digicrucian (400)
            ItemId("item_food_075"), // Digikoi (600)
            ItemId("item_food_076"), // Digicarp (800)
            ItemId("item_food_077"), // Digibitterling (800)
            ItemId("item_food_078"), // Digisalmon (1000)
            ItemId("item_food_079"), // Digitrout (800)
            ItemId("item_food_080"), // Black Digitrout (1600)
            ItemId("item_food_081"), // Digiloach (1000)
            ItemId("item_food_082"), // Digieel (3000)
            ItemId("item_food_083"), // Digicatfish (3000)
            ItemId("item_food_084"), // Digiarowana (4000)
            ItemId("item_food_085"), // Digipirarucu (4000)
            ItemId("item_food_086"), // Digisnakehead (8000)
            ItemId("item_food_087"), // Digituna (10000)
        }),
        // Pirate Items
        (100, new uint[]
        {
            ItemId("item_other_049"), // Red Pirate Flag
            ItemId("item_other_050"), // Red Pirate Glove
            ItemId("item_other_051"), // Red Pirate Bandanna
            ItemId("item_other_052"), // Dark Pirate Flag
            ItemId("item_other_053"), // Dark Pirate Box
            ItemId("item_other_054"), // Dark Pirate Rope
            ItemId("item_other_055"), // Blue Pirate Flag
            ItemId("item_other_056"), // Blue Pirate Shirt
            ItemId("item_other_057"), // Blue Pirate Bottle
            ItemId("item_other_058"), // Gold Pirate Mug
        }),
    };

    // Only these item IDs have seasonal stock counters in the original shop.
    static readonly System.Collections.Generic.HashSet<uint> Seasonal = new()
    {
        // Seller 7
        ItemId("item_food_016"), // Baby Strawberry
        ItemId("item_food_027"), // Obscure Onion
        ItemId("item_food_028"), // Drizzle Cabbage
        ItemId("item_food_038"), // Green Digistalk
        ItemId("item_other_014"), // HP Chip Mini
        ItemId("item_other_019"), // Speed Chip Mini
        // Seller 8
        ItemId("item_food_018"), // Orange Banana
        ItemId("item_food_021"), // Confusion Cherry
        ItemId("item_food_030"), // Spotted Tomato
        ItemId("item_food_031"), // Jaguar Potato
        ItemId("item_food_082"), // Digieel
        ItemId("item_other_016"), // Strength Chip Mini
        // Seller 9
        ItemId("item_food_017"), // Celestial Chestnut
        ItemId("item_food_029"), // Soft Gold Pumpkin
        ItemId("item_food_032"), // Kamon Aubergine
        ItemId("item_food_042"), // Fighty Fungus
        ItemId("item_food_078"), // Digisalmon
        ItemId("item_other_015"), // MP Chip Mini
        // Seller 10
        ItemId("item_food_013"), // Cheerful Apple
        ItemId("item_food_020"), // Cloudy Orange
        ItemId("item_food_026"), // Sakura Bird Radish
        ItemId("item_food_039"), // Frostcut Mushroom
        ItemId("item_other_017"), // Stamina Chip Mini
        ItemId("item_other_018"), // Wisdom Chip Mini
    };
}

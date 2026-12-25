using UnityEngine;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// Story section (build #418, v410; chronology build #419,
    /// v411; Dune system build #420, v412; chronology
    /// correction build #421, v413; Dune pulse timing
    /// build #423, v415; Jesse 2026-12-19):
    /// opened from the main menu STORY button. Keith
    /// T. Maxwell's bio and the entire story in chronological
    /// order — Galaxy on Fire 1, the thirty-five year jump
    /// into Galaxy on Fire 2 (Void mothership, Valkyrie and
    /// Alice, then Trunt Harval's artificial Ginoya supernova
    /// reversed by the plasma array Alice fired at the cost
    /// of her life), five years married to Carla and the
    /// Dustlands call, Alliances in the Shroud Nebula and
    /// Manticore in Neox as meanwhile events of those same
    /// five years, the recently discovered Dune system and
    /// Arrakis (revealed when the reversed-supernova
    /// pulse, travelling at light speed, reached the
    /// Void distortion years later — which is why Dune
    /// was only found after Manticore; little is known
    /// about it), the Dustlands adventure, and the Void
    /// Boss dragon secretly constructed to destroy every
    /// system known to man — only Keith can defeat it and
    /// stop the apocalypse. Scrollable
    /// panel in the CreditsUI pattern
    /// (one Text per paragraph, well under the UI vertex limit).
    ///
    /// PLAY (Jesse follow-up): the British female voice Paloma
    /// reads the entire storyline aloud — a pre-recorded narration
    /// clip (Resources/Audio/StoryNarration, generated with the
    /// Paloma voice from exactly the text below) played on this
    /// panel's own AudioSource. The button reads STOP while it
    /// plays; closing the panel stops it. Menu music drops very low (not off)
    /// under the narration and returns after. If the clip is missing the
    /// button greys out and the text still reads fine.
    ///
    /// PAUSE (build #421, v413 staged; Jesse 2026-12-19): a
    /// PAUSE button beside PLAY pauses Paloma mid-sentence and
    /// reads RESUME; resuming continues from the exact spot
    /// instead of starting the story all over again. Menu music
    /// returns to normal while paused and drops very low again
    /// on resume. STOP and CLOSE still stop her entirely.
    /// </summary>
    public class StoryMenuUI : MonoBehaviour
    {
        private static StoryMenuUI instance;
        public static StoryMenuUI Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("StoryMenuUI");
                    instance = go.AddComponent<StoryMenuUI>();
                }
                return instance;
            }
        }

        public static bool IsCreated { get { return instance != null; } }

        public bool IsShowing { get; private set; }

        public const string NarrationPath = "Audio/StoryNarration";
        // Build #513 (Jesse 2026-12-24): the story page offers
        // LONG STORY (the current full chronology above) and
        // SHORT STORY (the previous, shorter story from build
        // #418). Each has its own Paloma narration clip recorded
        // from exactly its own text, so PLAY always reads the
        // story on screen.
        public const string ShortNarrationPath =
            "Audio/StoryNarrationShort";

        private struct StoryChunk
        {
            public readonly bool Heading;
            public readonly string Text;
            public StoryChunk(bool heading, string text)
            {
                Heading = heading;
                Text = text;
            }
        }

        // LONG STORY: the entire current storyline, in reading
        // order. The Paloma narration clip was generated from
        // this exact text.
        private static readonly StoryChunk[] Chunks = new StoryChunk[]
        {
                new StoryChunk(true, "KEITH T. MAXWELL"),
                new StoryChunk(false, "Keith T. Maxwell is a Terran pilot, mercenary and adventurer — the hero of Galaxy on Fire 1 and Galaxy on Fire 2, and a living legend by the time of Galaxy on Fire 3. Quick with a joke, quicker on the trigger, Keith has flown for federations, empires, republics and confederations, and somehow lived through all of it."),
                new StoryChunk(false, "He is married to Carla, the love of his life. They have been married for five years, ever since Keith came home from the supernova mission. Five quiet years — well, quiet for Keith. A pilot like him can only sit still for so long before the stars start calling again."),
                new StoryChunk(true, "WHAT IS GROUNDFIRE?"),
                new StoryChunk(false, "Groundfire is Keith T. Maxwell’s new adventure across a living galaxy of hundreds of systems and worlds. It begins in the Dustlands, but it does not end there: Terran and Vossk homeworlds, Nivelian and Midorian space, pirate systems, the Shroud Nebula, the Neox Sector, deep oceans, the recently discovered Dune system and Arrakis, and far beyond them the hidden Void Boss System all wait to be explored. Every world is a place to land, trade, take work, make allies, make enemies, and uncover what the Void are planning."),
                new StoryChunk(false, "This is not a war fought only among the stars. Keith can fly through space and planetary skies, drive across the ground, dive beneath the oceans, dock at stations and hangars, buy and upgrade ships and vehicles, fit weapons and equipment for space, land and underwater combat, hire wingmen, carry cargo, answer distress calls, and choose which factions to help or cross. Factions remember his actions, rivals watch for weakness, and every victory or mistake can change who stands beside him when the real enemy arrives."),
                new StoryChunk(false, "Groundfire is the story of what happens after the old wars: five years of hard-won peace, a marriage worth coming home to, new frontiers opening across the galaxy — and an ancient terror returning with a plan far worse than its first invasion. To understand why Keith is the one pilot who might stop it, the story has to begin where his legend began."),
                new StoryChunk(true, "GALAXY ON FIRE 1 — THE FIRST WAR"),
                new StoryChunk(false, "Keith's story began long before the Void. Fresh from an honourable discharge from the Terran Space Fleet, he arrived at Eden Prime, where Admiral Smith gave him a ship of his own and a second chance as a mercenary. Lieutenant Christine Hammond showed him the ropes — and somewhere between the patrols and the dogfights, the two of them fell in love."),
                new StoryChunk(false, "The galaxy Keith flew into was already at war. The Vossk, an aggressive insectoid empire, pressed hard against Terran space, and behind the fighting hid a conspiracy of pirates and traitors led by the criminal Vlad Borsikov. Keith flew the dangerous missions, uncovered the plot piece by piece, and paid for it dearly: Christine was killed by Borsikov. Keith hunted him down and avenged her, but some victories leave a mark that never quite fades."),
                new StoryChunk(true, "GALAXY ON FIRE 2 — THIRTY-FIVE YEARS LATER"),
                new StoryChunk(false, "Then fate took a hand. Hunting pirates for their bounty, Keith was caught in an ambush when his hyperdrive malfunctioned — and threw him thirty-five years into the future. He woke at Var Hastra in the Mido system, rescued by the scrap dealer Gunant Breh, in a galaxy where Admiral Smith was long dead, the Nivelian civil war had spawned the Midorian Confederation, and a new terror had arrived: the Void."),
                new StoryChunk(false, "Alien Void ships poured through wormholes, striking without warning, and no faction — Terran, Vossk, Nivelian or Midorian — could stand against them alone. Keith became the pilot everybody called, and along the way he found Carla Paolini of Deep Science, the one person who could keep up with him. In the end Terran and Vossk fleets fought side by side, an explosive-packed freighter destroyed the Void mothership, and the wormholes closed behind it. Keith's reward was the one he wanted most: a date with Carla."),
                new StoryChunk(false, "The peace did not hold for long. Carla's sister Alice dragged Keith into the Valkyrie conspiracy, where a whole station had been turned into a weapon. That adventure ended with Keith stuck in Void space, cut off from everything he knew — and even after he made it home, worse trouble was gathering at Ginoya."),
                new StoryChunk(false, "Months later, the star at Ginoya began to explode — and this time the Void had nothing to do with it. The supernova was artificial, engineered by Trunt Harval, a Nivelian radical who meant it as a weapon against the Midorians. Keith flew evacuations under deadly gamma radiation and fought stealth fighters in the glare of a dying star, while the one hope of stopping it was assembled: a plasma array charged with Chromo Plasma, built to reverse the supernova itself. Alice fired that array from the Valkyrie station, and gave her life doing it. The supernova turned back on itself and imploded, Keith killed Harval, and against every odd, he came home to Carla."),
                new StoryChunk(true, "FIVE YEARS LATER"),
                new StoryChunk(false, "That was five years ago. Keith and Carla married soon after he returned from the supernova, and for five years they have built a life together in a galaxy at peace — or as close to peace as this galaxy ever gets. But out on the frontier, in a hard land called the Dustlands, ordinary people still need somebody willing to fly the dangerous runs."),
                new StoryChunk(false, "So when the call came from Dusthaven — a Midorian frontier town whose lifeline, the Iron Convoy, was being bled dry by raiders calling themselves the Rustjackals — Keith did what Keith has always done. He kissed Carla goodbye, promised he'd be careful, and went. Carla, who knows him better than anyone, just smiled. Careful was never really his style."),
                new StoryChunk(true, "MEANWHILE IN THE SHROUD — ALLIANCES"),
                new StoryChunk(false, "While Keith and Carla built their quiet life, the galaxy did not sit still. During those same five years, word spread of the Shroud Nebula, a newly discovered region rich in resources and artefacts of the Old Ones. The Terrans, the Vossk and the Nivelians each sent their best commanders to claim dominion — the Midorians had no seat in that race — and thousands of pilots formed alliances, built colonies and fought over the new frontier. That race is still going on. Nobody has won the Shroud yet."),
                new StoryChunk(false, "Lately, though, darker reports have come out of the nebula: strange ships at its edge, pilots who swear the Void are finding their way back to the Shroud. Nothing is proven. Keith hopes the rumours are wrong — because if the Void truly are returning, the alliances squabbling over the Shroud will have to stand together, or fall one by one."),
                new StoryChunk(true, "MEANWHILE IN NEOX — MANTICORE"),
                new StoryChunk(false, "Further out still, in those same years, lay the Neox Sector. Old Brent Snocom, Keith's friend from the Void war, died of old age sometime in the years after it, but his granddaughter Hayley Snocom — callsign Manticore — took up the family trade against the Indigo Brink, and her fight led straight into a wider hunt. The mercenary carrier Manticore, under Commander Bryce Vantok, hunted Neox's most wanted criminals, and when a cataclysm called the Shattering left thousands dead, a new bounty hunter rose from the wreckage to break the pirate gangs. That hunter was not Keith. Keith had already flown his war."),
                new StoryChunk(false, "His name is still spoken in Neox like a legend, and the stories do not agree. Some reports claim Keith went missing out there, piloting a ship called the Bloodstar, his fate unknown. The truth is simpler, and better: the missing-Keith reports are rumours, and rumours are all they ever were. Keith came home to Carla."),
                new StoryChunk(true, "THE DUNE SYSTEM — A RECENT DISCOVERY"),
                new StoryChunk(false, "There is one more mystery Keith carries with him, and it began with the supernova. When the Ginoya supernova reversed and imploded — on top of the earlier collapse of the Void wormholes — the two together sent a pulse of energy rolling across the galaxy, and far beyond every charted route, something answered. Survey stations picked up a whole system where the maps had shown empty dark: more than twenty worlds, hidden until that moment behind the distortion the Void had left in space. Nobody knows whether the Void were hiding it, guarding it, or had not found it themselves. The system was only recently discovered, and little is known about it."),
                new StoryChunk(false, "Why did nobody find it sooner? Because even that pulse could not outrun light itself. The reversed supernova did not unveil the whole galaxy in a single instant: its energy rolled outward at the speed of light, no faster, and the Void distortion hiding the Dune system lay far beyond every charted route, years of light-travel from Ginoya. So the pulse was still crossing the dark while Keith and Carla married, while the factions raced into the Shroud, and while the Manticore hunted pirates through Neox. Only after those events — roughly five years after Ginoya — did the pulse finally reach the distortion and tear it apart. That is why Dune is only being found now, after Manticore, and not in the days after the supernova: the unveiling itself had to make the journey, and light takes its time."),
                new StoryChunk(false, "The first long-range transmissions gave the galaxy a name for it: the Dune system. Its best-known world is Arrakis, a desert planet of endless dunes with no ocean at all, where beneath the sand swim colossal sandworms, creatures so large that pilots who have seen one up close go quiet when they try to describe it. Other names have come back from the first scouts — Caladan, Giedi Prime, Ix, Kaitain, Salusa Secundus — worlds ruled, so the messages claim, by great Houses who have never heard of the Terran Federation, the Vossk Empire, or Keith T. Maxwell. Whether those Houses are friends or enemies, nobody in the known galaxy can yet say."),
                new StoryChunk(false, "That is what makes the Dune system unlike anywhere Keith has ever flown. The Shroud is a frontier the factions are still racing to claim, and Neox is a sector the Manticore already patrols, but Dune was not empty space waiting for a flag. It was a civilisation that had grown up entirely apart, with its own worlds, rulers and dangers, and the charts are still mostly blank. Every faction wants to be first to make contact, and every faction fears what the others might find. A route in now exists, and pilots brave or foolish enough can reach Arrakis — but what waits beyond the first dunes remains a question nobody can answer."),
                new StoryChunk(false, "Carla has a theory, of course. She thinks the Void knew exactly what was hidden out there, and that whatever they were building in secret, the Dune system was meant to be part of it — a prize, a fortress, or a first target. Keith hopes she is wrong. One day, when the Dustlands call is answered, he intends to see Arrakis with his own eyes."),
                new StoryChunk(true, "THE NEW ADVENTURE"),
                new StoryChunk(false, "In the Dustlands, Keith flies and drives for Mara, who runs the Dusthaven hangar. Food for Iron Flats. A road ambush by the Rustjackals and their leader, Vex. A buried relay, a Grey informant named Kess, and a frequency list that points to the raiders' camp. Machine parts for Rustport, arranged by an Octopod broker named Orrux. An attack on Iron Flats itself. And one last run — the Last Convoy, eight med kits from Dusthaven to Rustport, with Vex waiting on the road and the Void riding with him."),
                new StoryChunk(false, "But the Dustlands are only the beginning. Beyond them lies the whole galaxy Keith saved: Terran and Vossk homeworlds, the Nivelian Republic and the Midorian Confederation, the Shroud Nebula, the Neox Sector, the pirate systems, the Kaamo Club, the deep oceans, Arrakis, and hundreds of systems besides — every hangar with work for a pilot of his reputation. Factions will remember what Keith does: help them, and they will stand with him; cross them, and their rivals will welcome him instead."),
                new StoryChunk(true, "THE DRAGON APOCALYPSE"),
                new StoryChunk(false, "What nobody in the galaxy knows — not the Terran Federation, not the Vossk Empire, not even Carla — is that the Void never accepted defeat. While the factions fought over the Shroud and the Manticore hunted pirates in Neox, the Void were building in secret, far beyond the charts, in a hidden system of their own: a single colossal dragon ship, the Void Boss, grown and forged for one purpose. Not a raid. Not a war. An apocalypse."),
                new StoryChunk(false, "The Void terror that originally came through the wormholes to haunt space itself is returning — and this time it is not coming merely to raid shipping lanes or frighten the factions. It is coming to wipe out every single planet in the known universe. When the dragon wakes, it will lead a galaxy-wide attack bigger than anything the Void ever unleashed: a campaign to destroy every single system known to man, one by one, until nothing is left but silence."),
                new StoryChunk(false, "There will be nowhere to hide from that campaign. The Void will meet the defenders of every world in one-on-one combat — on the ground, in the air, and in space, whatever it takes. Their ships will darken orbit, their fighters will hunt through planetary skies, and their forces will come down to the surface to finish what the bombardment began. A planet that wins in space may still fall in its own streets; a world that holds its ground may still be cut off among the stars. That is the true horror of the dragon’s plan: every home becomes a battlefield, and every battlefield must be won. No fleet can stop it. No faction can stand against it, not even all of them together. The dragon was built to be unstoppable."),
                new StoryChunk(false, "And this is not a threat waiting in some distant future. The first Void attacks have already fallen on people’s home planets. From Terran cities and Vossk hives to Nivelian and Midorian worlds, pirate havens, frontier towns and colonies whose names Keith has never heard, the same desperate message is going out across the galaxy: every planet is calling for help. Mothers, fathers, children, soldiers and farmers are looking up at skies darkened by Void ships, knowing their own fleets cannot save them. Their distress calls are piling up faster than any faction can answer them, and behind every call is a home that may not survive another night. That is why Keith cannot turn away. Every world is begging for a champion, and the whole galaxy is calling his name."),
                new StoryChunk(false, "Almost. Because there is one pilot the Void have never been able to kill — the man who helped break their mothership, who survived Ginoya, and who has beaten every enemy the galaxy ever threw at him. Only Keith T. Maxwell can reach the Void Boss System, face the dragon in single combat, defeat it, and stop the apocalypse before it begins. The Void know it too. That is why the dragon is waiting for him."),
                new StoryChunk(false, "Five years after the supernova, Keith T. Maxwell is off on new adventures. Carla is waiting at home. The galaxy is wide open. And somewhere beyond the charts, in the dark, a dragon is opening its eyes. Trouble usually finds Keith first. This time, Keith is going to find it."),
                // Build #516 (Jesse 2026-12-24): the Black Hole
                // story addition — unknown alien race invading
                // all known regions, Keith tasked to investigate
                // the Black Hole the invaders come from, nine
                // City Destroyers ringing it. Narration clips
                // regenerated for BOTH stories (follow-up).
                new StoryChunk(true, "THE BLACK HOLE INVASION"),
                new StoryChunk(false, "As if a dragon apocalypse were not enough, a second enemy has appeared — and this one nobody can name. An unknown alien race has begun invading all the known regions. Their sleek fighters strike without warning, spitting purple energy plasma, and they answer to no faction Keith has ever met. They are not the Void. They are something else entirely, and every region they touch sends out the same desperate call for help."),
                new StoryChunk(false, "The attacks fall like a second front in a war the galaxy is already losing. Between the Void incursions, Black Hole incursions now strike the worlds Keith visits — fifteen alien fighters at a time, pouring into the sky over the planet below him and attacking everything they find. Tracking the invaders back, scout after scout has traced them to the same impossible place: a giant black hole beyond the charts, with the alien fighters streaming out of it without end."),
                new StoryChunk(false, "And the hole is not unguarded. Nine colossal City Destroyers hang in a vast circle around it, spread far apart in the dark, never moving, never speaking — each one endlessly launching its own alien fighters into the fight. Whoever these invaders are, they did not stumble through that black hole by accident. They built a fortress around it, and they are using it as a door into every known region."),
                new StoryChunk(false, "So Keith has been given a new task, on top of everything else: investigate the Black Hole itself. Fly to the place the invaders are coming from, find out who they are and what they want, and stop the invasion at its source before every known region falls. Carla told him to be careful. Keith promised he would. Then he pointed his ship at the darkest place in the galaxy, and went to see what was looking back."),
                new StoryChunk(true, "— GROUNDFIRE —"),
        };

        // SHORT STORY (Jesse 2026-12-25): rewritten to match
        // the LONG STORY timeline and events in condensed
        // form — Galaxy on Fire 1, the thirty-five year jump
        // into Galaxy on Fire 2, five years married to Carla,
        // the Shroud and Neox meanwhile events, the Dune
        // system discovery, the Dustlands adventure, the Void
        // Dragon apocalypse and the Black Hole Invasion, in
        // the same order. Its Paloma clip
        // (Resources/Audio/StoryNarrationShort) was generated
        // from exactly this text.
        private static readonly StoryChunk[] ShortChunks =
            new StoryChunk[]
        {
                new StoryChunk(true, "KEITH T. MAXWELL"),
                new StoryChunk(false, "Keith T. Maxwell is a Terran pilot, mercenary and adventurer — the hero of Galaxy on Fire 1 and Galaxy on Fire 2, and a living legend by the time of Galaxy on Fire 3. Quick with a joke, quicker on the trigger, Keith has flown for federations, empires, republics and confederations, and somehow lived through all of it."),
                new StoryChunk(false, "He is married to Carla, the love of his life. They have been married for five years, ever since Keith came home from the supernova mission. Five quiet years — well, quiet for Keith. A pilot like him can only sit still for so long before the stars start calling again."),
                new StoryChunk(true, "WHAT IS GROUNDFIRE?"),
                new StoryChunk(false, "Groundfire is Keith's new adventure across hundreds of systems and worlds. It begins in the Dustlands, but it does not end there: Terran and Vossk homeworlds, Nivelian and Midorian space, the Shroud Nebula, the Neox Sector, deep oceans, the recently discovered Dune system and Arrakis, and far beyond them the hidden Void Boss System. Keith can fly, drive and dive beneath the oceans — and the factions will remember what he does, because an ancient terror is returning."),
                new StoryChunk(true, "GALAXY ON FIRE 1 — THE FIRST WAR"),
                new StoryChunk(false, "Keith's story began long before the Void. Fresh from an honourable discharge from the Terran Space Fleet, he arrived at Eden Prime, where Admiral Smith gave him a ship of his own and a second chance as a mercenary. Lieutenant Christine Hammond showed him the ropes — and somewhere between the patrols and the dogfights, the two of them fell in love."),
                new StoryChunk(false, "The galaxy Keith flew into was already at war. The Vossk, an aggressive insectoid empire, pressed hard against Terran space, and behind the fighting hid a conspiracy of pirates and traitors led by the criminal Vlad Borsikov. Keith flew the dangerous missions and uncovered the plot piece by piece, but Christine was killed by Borsikov. Keith hunted him down and avenged her, though some victories leave a mark that never quite fades."),
                new StoryChunk(true, "GALAXY ON FIRE 2 — THIRTY-FIVE YEARS LATER"),
                new StoryChunk(false, "Then fate took a hand. Hunting pirates for their bounty, Keith was caught in an ambush when his hyperdrive malfunctioned — and threw him thirty-five years into the future. He woke at Var Hastra in the Mido system, rescued by the scrap dealer Gunant Breh, in a galaxy where Admiral Smith was long dead, the Nivelian civil war had spawned the Midorian Confederation, and a new terror had arrived: the Void."),
                new StoryChunk(false, "Alien Void ships poured through wormholes, striking without warning, and no faction — Terran, Vossk, Nivelian or Midorian — could stand against them alone. Keith became the pilot everybody called, and along the way he found Carla Paolini of Deep Science, the one person who could keep up with him. In the end Terran and Vossk fleets fought side by side, an explosive-packed freighter destroyed the Void mothership, and the wormholes closed behind it. Keith's reward was the one he wanted most: a date with Carla."),
                new StoryChunk(false, "The peace did not hold for long. Carla's sister Alice dragged Keith into the Valkyrie conspiracy, where a whole station had been turned into a weapon, and that adventure ended with Keith stuck in Void space before he finally made it home. Months later the star at Ginoya began to explode — an artificial supernova, engineered by Trunt Harval, a Nivelian radical who meant it as a weapon against the Midorians. Keith flew evacuations under deadly gamma radiation while a plasma array charged with Chromo Plasma was assembled to reverse the supernova itself. Alice fired that array from the Valkyrie station and gave her life doing it. The supernova imploded, Keith killed Harval, and against every odd, he came home to Carla."),
                new StoryChunk(true, "FIVE YEARS LATER"),
                new StoryChunk(false, "That was five years ago. Keith and Carla married soon after he returned from the supernova, and for five years they have built a life together in a galaxy at peace — or as close to peace as this galaxy ever gets. But out on the frontier, in a hard land called the Dustlands, ordinary people still need somebody willing to fly the dangerous runs. So when the call came from Dusthaven — a Midorian frontier town whose lifeline, the Iron Convoy, was being bled dry by raiders calling themselves the Rustjackals — Keith kissed Carla goodbye, promised he'd be careful, and went. Carla, who knows him better than anyone, just smiled. Careful was never really his style."),
                new StoryChunk(true, "MEANWHILE — THE SHROUD AND NEOX"),
                new StoryChunk(false, "While Keith and Carla built their quiet life, the galaxy did not sit still. During those same five years, the Terrans, the Vossk and the Nivelians raced to claim the Shroud Nebula, a newly discovered region rich in resources and artefacts of the Old Ones, while thousands of pilots formed alliances and fought over the new frontier. That race is still going on, nobody has won the Shroud yet — and lately, darker reports say the Void are finding their way back to the nebula."),
                new StoryChunk(false, "Further out still lay the Neox Sector, where Hayley Snocom — callsign Manticore, granddaughter of Keith's old friend Brent Snocom — fought the Indigo Brink, and the mercenary carrier Manticore under Commander Bryce Vantok hunted Neox's most wanted criminals. When a cataclysm called the Shattering left thousands dead, a new bounty hunter rose from the wreckage to break the pirate gangs. That hunter was not Keith. Some reports claim Keith went missing out there, piloting a ship called the Bloodstar, but those reports are rumours, and rumours are all they ever were. Keith came home to Carla."),
                new StoryChunk(true, "THE DUNE SYSTEM — A RECENT DISCOVERY"),
                new StoryChunk(false, "There is one more mystery Keith carries with him, and it began with the supernova. When the Ginoya supernova reversed and imploded, on top of the earlier collapse of the Void wormholes, the two together sent a pulse of energy rolling across the galaxy — but even that pulse could not outrun light itself. It was still crossing the dark while Keith and Carla married, while the factions raced into the Shroud, and while the Manticore hunted pirates through Neox. Only after those events, roughly five years after Ginoya, did the pulse reach the Void distortion hiding the Dune system and tear it apart. That is why Dune is only being found now, after Manticore: the unveiling itself had to make the journey, and light takes its time."),
                new StoryChunk(false, "Beyond that distortion lay a whole system where the maps had shown empty dark: more than twenty worlds, hidden until that moment. Its best-known world is Arrakis, a desert planet of endless dunes with no ocean at all, where beneath the sand swim colossal sandworms. Other names have come back from the first scouts — Caladan, Giedi Prime, Ix, Kaitain, Salusa Secundus — worlds ruled by great Houses who have never heard of the Terran Federation, the Vossk Empire, or Keith T. Maxwell. Carla thinks the Void knew exactly what was hidden out there, and that the Dune system was meant to be part of whatever they were building in secret — a prize, a fortress, or a first target. One day, when the Dustlands call is answered, Keith intends to see Arrakis with his own eyes."),
                new StoryChunk(true, "THE NEW ADVENTURE"),
                new StoryChunk(false, "In the Dustlands, Keith flies and drives for Mara, who runs the Dusthaven hangar. Food for Iron Flats. A road ambush by the Rustjackals and their leader, Vex. A buried relay, a Grey informant named Kess, and a frequency list that points to the raiders' camp. Machine parts for Rustport, arranged by an Octopod broker named Orrux. An attack on Iron Flats itself. And one last run — the Last Convoy, eight med kits from Dusthaven to Rustport, with Vex waiting on the road and the Void riding with him."),
                new StoryChunk(false, "But the Dustlands are only the beginning. Beyond them lies the whole galaxy Keith saved: Terran and Vossk homeworlds, the Nivelian Republic and the Midorian Confederation, the Shroud Nebula, the Neox Sector, the pirate systems, the Kaamo Club, the deep oceans, Arrakis, and hundreds of systems besides — every hangar with work for a pilot of his reputation. Help a faction, and they will stand with him; cross them, and their rivals will welcome him instead."),
                new StoryChunk(true, "THE DRAGON APOCALYPSE"),
                new StoryChunk(false, "What nobody in the galaxy knows — not the Terran Federation, not the Vossk Empire, not even Carla — is that the Void never accepted defeat. While the factions fought over the Shroud and the Manticore hunted pirates in Neox, the Void were building in secret, far beyond the charts, in a hidden system of their own: a single colossal dragon ship, the Void Dragon, grown and forged for one purpose. Not a raid. Not a war. An apocalypse — a campaign to wipe out every single planet and destroy every system known to man, meeting the defenders of every world in one-on-one combat on the ground, in the air, and in space."),
                new StoryChunk(false, "And this is not a threat waiting in some distant future. The first Void attacks have already fallen on people's home planets, and every world is calling for help faster than any faction can answer. No fleet can stop the dragon, and no faction can stand against it, not even all of them together. Almost. Because there is one pilot the Void have never been able to kill. Only Keith T. Maxwell can reach the Void Boss System, face the dragon in single combat, defeat it, and stop the apocalypse before it begins. The dragon is waiting for him — and this time, Keith is going to find trouble first."),
                new StoryChunk(true, "THE BLACK HOLE INVASION"),
                new StoryChunk(false, "As if a dragon apocalypse were not enough, a second enemy has appeared — and this one nobody can name. An unknown alien race has begun invading all the known regions, its sleek fighters spitting purple energy plasma. They are not the Void. They are something else entirely. Between the Void incursions, Black Hole incursions now strike the worlds Keith visits — fifteen alien fighters at a time, pouring into the sky over the planet below him and attacking everything they find."),
                new StoryChunk(false, "Tracking the invaders back, scout after scout has traced them to the same impossible place: a giant black hole beyond the charts, with alien fighters streaming out of it without end. And the hole is not unguarded. Nine colossal City Destroyers hang in a vast circle around it, never moving, never speaking — each one endlessly launching its own alien fighters into the fight. Whoever these invaders are, they built a fortress around that black hole, and they are using it as a door into every known region. So Keith has been given a new task, on top of everything else: investigate the Black Hole itself, find out who they are and what they want, and stop the invasion at its source. Carla told him to be careful. Keith promised he would. Then he pointed his ship at the darkest place in the galaxy, and went to see what was looking back."),
                new StoryChunk(true, "— GROUNDFIRE —"),
        
        };

        private GameObject canvasObj;
        private AudioSource narrationSource;
        private AudioClip narrationClip;
        private AudioClip shortNarrationClip;
        // False = LONG STORY (default), true = SHORT STORY.
        private bool shortStorySelected;
        private Button longStoryButton;
        private Button shortStoryButton;
        private Transform contentTransform;
        private RectTransform contentRectTransform;
        private ScrollRect contentScroll;
        private Button playButton;
        private Text playLabel;
        private Button pauseButton;
        private Text pauseLabel;
        // True while narration is paused mid-clip. A paused
        // AudioSource reports isPlaying == false, so the state
        // is tracked here rather than read off the source.
        private bool narrationPaused;
        private Font defaultFont;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            narrationSource = gameObject.AddComponent<AudioSource>();
            narrationSource.playOnAwake = false;
            narrationSource.loop = false;
            narrationClip = Resources.Load<AudioClip>(NarrationPath);
            shortNarrationClip =
                Resources.Load<AudioClip>(ShortNarrationPath);
            BuildUI();
            SetVisible(false);
        }

        private void Update()
        {
            // Narration finished on its own: restore the button
            // and the menu music level.
            if (narrationSource != null && playLabel != null
                && playLabel.text == "STOP" && !narrationSource.isPlaying
                && !narrationPaused)
            {
                playLabel.text = "PLAY";
                RefreshPauseButton();
                AudioManager.SetNarrationMusicDuck(false);
            }
        }

        public void Show()
        {
            IsShowing = true;
            SetVisible(true);
        }

        public void Hide()
        {
            IsShowing = false;
            StopNarration();
            SetVisible(false);
        }

        private void SetVisible(bool visible)
        {
            if (canvasObj != null)
            {
                canvasObj.SetActive(visible);
            }
        }

        private AudioClip SelectedClip
        {
            get
            {
                return shortStorySelected
                    ? shortNarrationClip : narrationClip;
            }
        }

        private void OnPlayClicked()
        {
            if (SelectedClip == null || narrationSource == null)
            {
                return;
            }
            // STOP while playing or paused: full stop, and the
            // next PLAY starts the story from the beginning.
            if (narrationSource.isPlaying || narrationPaused)
            {
                StopNarration();
                return;
            }
            AudioManager.SetNarrationMusicDuck(true);
            narrationSource.clip = SelectedClip;
            narrationSource.time = 0f;
            narrationPaused = false;
            narrationSource.Play();
            if (playLabel != null)
            {
                playLabel.text = "STOP";
            }
            RefreshPauseButton();
        }

        // PAUSE / RESUME (Jesse): pause Paloma where she is and
        // carry on from the same spot, no restart.
        private void OnPauseClicked()
        {
            if (SelectedClip == null || narrationSource == null)
            {
                return;
            }
            if (narrationPaused)
            {
                narrationPaused = false;
                AudioManager.SetNarrationMusicDuck(true);
                narrationSource.UnPause();
            }
            else if (narrationSource.isPlaying)
            {
                narrationSource.Pause();
                narrationPaused = true;
                AudioManager.SetNarrationMusicDuck(false);
            }
            else
            {
                return;
            }
            RefreshPauseButton();
        }

        private void StopNarration()
        {
            if (narrationSource != null
                && (narrationSource.isPlaying || narrationPaused))
            {
                narrationSource.Stop();
            }
            narrationPaused = false;
            if (playLabel != null)
            {
                playLabel.text = "PLAY";
            }
            RefreshPauseButton();
            AudioManager.SetNarrationMusicDuck(false);
        }

        // PAUSE is only live while narration is playing or
        // paused; its label flips to RESUME while paused.
        private void RefreshPauseButton()
        {
            // Keyed off the PLAY/STOP label, not isPlaying, so
            // the button is live the moment PLAY is tapped.
            bool active = playLabel != null && playLabel.text == "STOP";
            if (pauseButton != null)
            {
                pauseButton.interactable = active;
            }
            if (pauseLabel != null)
            {
                pauseLabel.text = narrationPaused ? "RESUME" : "PAUSE";
            }
        }

        // ---------- code-built UI (legacy UnityEngine.UI only) ----------

        private void BuildUI()
        {
            defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            canvasObj = new GameObject("StoryCanvas");
            canvasObj.transform.SetParent(transform, false);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Above the main menu (60), below the garage (100),
            // same layer as CreditsUI.
            canvas.sortingOrder = 70;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            GameObject dimGO = CreatePanel(canvasObj.transform,
                new Color(0f, 0f, 0f, 0.72f), "Dim");
            RectTransform dimRect = dimGO.GetComponent<RectTransform>();
            dimRect.anchorMin = Vector2.zero;
            dimRect.anchorMax = Vector2.one;
            dimRect.offsetMin = Vector2.zero;
            dimRect.offsetMax = Vector2.zero;

            GameObject mainGO = CreatePanel(dimGO.transform,
                new Color(0.07f, 0.08f, 0.10f, 0.98f), "MainPanel");
            RectTransform mainRect = mainGO.GetComponent<RectTransform>();
            mainRect.anchorMin = new Vector2(0.08f, 0.05f);
            mainRect.anchorMax = new Vector2(0.92f, 0.95f);
            mainRect.offsetMin = Vector2.zero;
            mainRect.offsetMax = Vector2.zero;
            VerticalLayoutGroup mainLayout =
                mainGO.AddComponent<VerticalLayoutGroup>();
            mainLayout.spacing = 6f;
            mainLayout.padding = new RectOffset(14, 14, 12, 12);
            mainLayout.childControlWidth = true;
            mainLayout.childControlHeight = true;
            mainLayout.childForceExpandWidth = true;
            mainLayout.childForceExpandHeight = false;

            // Header row: title + PLAY + PAUSE + CLOSE
            // (disjoint, layout row).
            GameObject headerGO = new GameObject("Header", typeof(RectTransform));
            headerGO.transform.SetParent(mainGO.transform, false);
            HorizontalLayoutGroup headerLayout =
                headerGO.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 10f;
            headerLayout.childControlWidth = true;
            headerLayout.childControlHeight = true;
            headerLayout.childForceExpandWidth = false;
            headerLayout.childForceExpandHeight = false;
            LayoutElement headerSize = headerGO.AddComponent<LayoutElement>();
            headerSize.minHeight = 56f;
            headerSize.flexibleWidth = 1f;

            // Build #463 (Jesse): Paloma's profile picture beside
            // the title (she reads the story from PLAY). 56x56 in
            // the header row; the title keeps the flexible width,
            // so PLAY/PAUSE/CLOSE do not move or shrink.
            Texture2D palomaTexture =
                Resources.Load<Texture2D>("VoicePortraits/Paloma");
            if (palomaTexture != null)
            {
                GameObject palomaObj = new GameObject("PalomaPortrait");
                palomaObj.transform.SetParent(headerGO.transform, false);
                RawImage palomaImage = palomaObj.AddComponent<RawImage>();
                palomaImage.texture = palomaTexture;
                palomaImage.raycastTarget = false;
                LayoutElement palomaSize =
                    palomaObj.AddComponent<LayoutElement>();
                palomaSize.minWidth = 56f;
                palomaSize.preferredWidth = 56f;
                palomaSize.minHeight = 56f;
                palomaSize.preferredHeight = 56f;
            }

            Text title = CreateText(headerGO.transform, "STORY", 30,
                new Color(1f, 0.72f, 0.15f, 1f), TextAnchor.MiddleLeft);
            LayoutElement titleSize = title.gameObject.AddComponent<LayoutElement>();
            titleSize.flexibleWidth = 1f;

            // PLAY: Paloma reads the entire storyline. Greyed out
            // only if the narration clip failed to load.
            playButton = CreateButton(headerGO.transform, "PLAY", 20,
                new Color(0.55f, 0.30f, 0.05f, 1f), OnPlayClicked);
            LayoutElement playSize = playButton.gameObject.AddComponent<LayoutElement>();
            playSize.minWidth = 140f;
            playSize.minHeight = 56f;
            playLabel = playButton.GetComponentInChildren<Text>();
            playButton.interactable = narrationClip != null;

            // PAUSE: pause Paloma mid-story and resume from the
            // same spot instead of starting all over again.
            // Greyed out until narration is playing or paused.
            pauseButton = CreateButton(headerGO.transform, "PAUSE", 20,
                new Color(0.10f, 0.30f, 0.38f, 1f), OnPauseClicked);
            LayoutElement pauseSize = pauseButton.gameObject.AddComponent<LayoutElement>();
            pauseSize.minWidth = 140f;
            pauseSize.minHeight = 56f;
            pauseLabel = pauseButton.GetComponentInChildren<Text>();
            pauseButton.interactable = false;

            Button closeButton = CreateButton(headerGO.transform, "CLOSE", 20,
                new Color(0.35f, 0.12f, 0.10f, 1f), Hide);
            LayoutElement closeSize = closeButton.gameObject.AddComponent<LayoutElement>();
            closeSize.minWidth = 140f;
            closeSize.minHeight = 56f;

            BuildStoryChoiceRow(mainGO.transform);
            BuildContentScroll(mainGO.transform);
        }

        // LONG STORY / SHORT STORY choice row (Jesse): two
        // disjoint buttons under the header; the selected one
        // is highlighted. Switching stops any narration so
        // Paloma never reads the other story over this text.
        private void BuildStoryChoiceRow(Transform parent)
        {
            GameObject rowGO = new GameObject("StoryChoice",
                typeof(RectTransform));
            rowGO.transform.SetParent(parent, false);
            HorizontalLayoutGroup rowLayout =
                rowGO.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 10f;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = true;
            rowLayout.childForceExpandHeight = false;
            LayoutElement rowSize = rowGO.AddComponent<LayoutElement>();
            rowSize.minHeight = 52f;
            rowSize.flexibleWidth = 1f;

            longStoryButton = CreateButton(rowGO.transform,
                "LONG STORY", 22,
                new Color(0.55f, 0.30f, 0.05f, 1f),
                delegate { SelectStory(false); });
            LayoutElement longSize =
                longStoryButton.gameObject.AddComponent<LayoutElement>();
            longSize.flexibleWidth = 1f;
            longSize.minHeight = 52f;

            shortStoryButton = CreateButton(rowGO.transform,
                "SHORT STORY", 22,
                new Color(0.10f, 0.30f, 0.38f, 1f),
                delegate { SelectStory(true); });
            LayoutElement shortSize =
                shortStoryButton.gameObject.AddComponent<LayoutElement>();
            shortSize.flexibleWidth = 1f;
            shortSize.minHeight = 52f;
            RefreshStoryChoiceButtons();
        }

        private void SelectStory(bool shortStory)
        {
            if (shortStorySelected == shortStory)
            {
                return;
            }
            StopNarration();
            shortStorySelected = shortStory;
            RefreshStoryChoiceButtons();
            RebuildContent();
            if (playButton != null)
            {
                playButton.interactable = SelectedClip != null;
            }
        }

        private void RefreshStoryChoiceButtons()
        {
            SetChoiceButtonColor(longStoryButton, !shortStorySelected);
            SetChoiceButtonColor(shortStoryButton, shortStorySelected);
        }

        private void SetChoiceButtonColor(Button button, bool selected)
        {
            if (button == null)
            {
                return;
            }
            Color color = selected
                ? new Color(0.55f, 0.30f, 0.05f, 1f)
                : new Color(0.16f, 0.18f, 0.22f, 1f);
            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.selectedColor = color;
            button.colors = colors;
            Image image = button.GetComponent<Image>();
            if (image != null)
            {
                image.color = color;
            }
        }

        private void RebuildContent()
        {
            if (contentTransform == null)
            {
                return;
            }
            for (int i = contentTransform.childCount - 1; i >= 0; i--)
            {
                Destroy(contentTransform.GetChild(i).gameObject);
            }
            FillContent(contentTransform);
            if (contentRectTransform != null)
            {
                contentRectTransform.anchoredPosition = Vector2.zero;
            }
            if (contentScroll != null)
            {
                contentScroll.verticalNormalizedPosition = 1f;
            }
        }

        private void FillContent(Transform contentParent)
        {
            StoryChunk[] chunks =
                shortStorySelected ? ShortChunks : Chunks;
            foreach (StoryChunk chunk in chunks)
            {
                Text body = CreateText(contentParent, chunk.Text,
                    chunk.Heading ? 26 : 20,
                    chunk.Heading
                        ? new Color(1f, 0.72f, 0.15f, 1f)
                        : new Color(0.92f, 0.90f, 0.85f, 1f),
                    chunk.Heading ? TextAnchor.MiddleCenter
                        : TextAnchor.UpperLeft);
                LayoutElement bodySize =
                    body.gameObject.AddComponent<LayoutElement>();
                bodySize.flexibleWidth = 1f;
            }
        }

        private void BuildContentScroll(Transform parent)
        {
            GameObject scrollGO = new GameObject("ContentScroll",
                typeof(RectTransform), typeof(ScrollRect));
            scrollGO.transform.SetParent(parent, false);
            ScrollRect scroll = scrollGO.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            LayoutElement scrollSize = scrollGO.AddComponent<LayoutElement>();
            scrollSize.flexibleHeight = 1f;
            scrollSize.flexibleWidth = 1f;
            scrollSize.minHeight = 200f;

            GameObject viewportGO = new GameObject("Viewport", typeof(RectTransform));
            viewportGO.transform.SetParent(scrollGO.transform, false);
            RectTransform viewportRect = viewportGO.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            Image viewportImage = viewportGO.AddComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0f);
            // RectMask2D, not stencil Mask (CreditsUI/GarageUI lesson:
            // the Mask hid all scroll content on the phone).
            viewportGO.AddComponent<RectMask2D>();

            GameObject contentGO = new GameObject("Content", typeof(RectTransform));
            contentGO.transform.SetParent(viewportGO.transform, false);
            RectTransform contentRect = contentGO.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(0f, 0f);
            VerticalLayoutGroup contentLayout =
                contentGO.AddComponent<VerticalLayoutGroup>();
            contentLayout.spacing = 10f;
            contentLayout.padding = new RectOffset(4, 4, 4, 4);
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;
            ContentSizeFitter fitter = contentGO.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewportRect;
            scroll.content = contentRect;
            contentTransform = contentGO.transform;
            contentRectTransform = contentRect;
            contentScroll = scroll;
            FillContent(contentGO.transform);
        }

        private GameObject CreatePanel(Transform parent, Color color, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = color;
            return go;
        }

        private Text CreateText(Transform parent, string text, int fontSize,
            Color color, TextAnchor anchor)
        {
            GameObject textGO = new GameObject("Text", typeof(RectTransform));
            textGO.transform.SetParent(parent, false);
            Text uiText = textGO.AddComponent<Text>();
            uiText.font = defaultFont;
            uiText.fontSize = fontSize;
            uiText.color = color;
            uiText.alignment = anchor;
            uiText.horizontalOverflow = HorizontalWrapMode.Wrap;
            uiText.verticalOverflow = VerticalWrapMode.Truncate;
            uiText.text = text;
            uiText.resizeTextForBestFit = false;
            return uiText;
        }

        private Button CreateButton(Transform parent, string label, int fontSize,
            Color normalColor, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject("Button", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = normalColor;
            Button button = go.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = normalColor;
            colors.highlightedColor = new Color(0.32f, 0.35f, 0.42f, 1.0f);
            colors.pressedColor = new Color(0.15f, 0.17f, 0.21f, 1.0f);
            colors.disabledColor = new Color(0.35f, 0.35f, 0.35f, 1.0f);
            button.colors = colors;
            button.onClick.AddListener(AudioManager.PlayClick);
            if (onClick != null)
            {
                button.onClick.AddListener(onClick);
            }
            Text labelText = CreateText(go.transform, label, fontSize,
                Color.white, TextAnchor.MiddleCenter);
            RectTransform labelRect = labelText.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            return button;
        }
    }
}

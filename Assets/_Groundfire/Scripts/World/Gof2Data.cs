// Groundfire — Galaxy on Fire 2 systems data (build #402 /
// v394, Jesse, 2026-12-18: "GoF2 systems in 394 too").
//
// The 34 Galaxy on Fire 2 systems with their 135 planets, in
// wiki faction order (Terran Federation, Vossk Empire,
// Nivelian Republic, Mido Confederation, Other), placed in
// Galaxy Map order between Astere and Midorian. System /
// planet / security / station-tech / jumpgate / plasma data
// from the Galaxy on Fire Wiki, Systems (GOF2) table
// (https://galaxyonfire.fandom.com/wiki/Systems_(GOF2));
// Jesse's source https://galaxyonfire.wiki.gg/wiki/
// Galaxy_on_Fire_2 — credited in CreditsUI.
//
// Duplicate handling: Shima/Kaamo already exists in
// Groundfire (WorldId.Kaamo, with the Pirate2 outpost), so
// the Shima system below maps onto those existing worlds and
// no second Kaamo is created — 134 new planet worlds are
// appended (WorldIds 52-185, TownIds 1459-5210). The existing
// Vossk / Nivelian / Midorian homeworld systems are NOT GoF2
// systems (GoF2's Vossk systems are K'ontrr, Me'enkk, ...;
// GoF2's Mido is distinct from the Midorian System), so they
// stay separate after the GoF2 block. Ground-town names are
// creative (the wiki names planets/stations, not towns);
// the sky station carries the planet's GoF2 station name
// ("<Planet> Station" — in GoF2 the dockable station shares
// its planet's name; tech-0 planets have NO station, see
// HasOriginalStation below). Build #403 station audit
// (Jesse): exterior mesh + hangar interior matched to the
// original station faction (StationKindFor); Ginoya space
// background wears the Supernova nebula palette
// (SpaceEnvironment.NebulaPaletteFor, background only).
// Each planet lazy-builds through the generalized Dune
// generic-planet machinery (DuneWorlds + WorldData slot
// arithmetic); accent colour is by faction.
using UnityEngine;

namespace Groundfire
{
    public static class Gof2Data
    {
        public struct SystemInfo
        {
            public string Name;
            public string Faction;
            public Color AccentColor;
            public WorldId[] Members;
            public string[] MemberNames;
        }

        public static readonly DuneData.PlanetInfo[] Planets =
            new DuneData.PlanetInfo[]
        {
            new DuneData.PlanetInfo
            {
                World = WorldId.IoOmbak,
                Name = "Io Ombak",
                Subtitle = "Aquila System — Terran Federation, risky, station tech 8, jumpgate planet, blue plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.92f, 0.844f, 1f),
                GroundTowns = new string[] { "Io Ombak Port", "Io Ombak Landing", "Io Ombak District", "Io Ombak Reach", "Io Ombak Harbor", "Io Ombak Prime", "Io Ombak Market", "Io Ombak Heights" },
                SkyStationName = "Io Ombak Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.DendraEkta,
                Name = "Dendra Ekta",
                Subtitle = "Aquila System — Terran Federation, risky, station tech 3, blue plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.89f, 0.92f, 1f),
                GroundTowns = new string[] { "Dendra Ekta Port", "Dendra Ekta Landing", "Dendra Ekta District", "Dendra Ekta Reach", "Dendra Ekta Harbor", "Dendra Ekta Prime", "Dendra Ekta Market", "Dendra Ekta Heights" },
                SkyStationName = "Dendra Ekta Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Carme,
                Name = "Carme",
                Subtitle = "Aquila System — Terran Federation, risky, station tech 10, blue plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.783f, 0.92f, 1f),
                GroundTowns = new string[] { "Carme Port", "Carme Landing", "Carme District", "Carme Reach", "Carme Harbor", "Carme Prime", "Carme Market", "Carme Heights" },
                SkyStationName = "Carme Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Nepis,
                Name = "Nepis",
                Subtitle = "Aquila System — Terran Federation, risky, station tech 7, blue plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.677f, 0.92f, 1f),
                GroundTowns = new string[] { "Nepis Port", "Nepis Landing", "Nepis District", "Nepis Reach", "Nepis Harbor", "Nepis Prime", "Nepis Market", "Nepis Heights" },
                SkyStationName = "Nepis Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.TsojDelev,
                Name = "Tsoj Delev",
                Subtitle = "Aquila System — Terran Federation, risky, station tech 7, blue plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.571f, 0.92f, 1f),
                GroundTowns = new string[] { "Tsoj Delev Port", "Tsoj Delev Landing", "Tsoj Delev District", "Tsoj Delev Reach", "Tsoj Delev Harbor", "Tsoj Delev Prime", "Tsoj Delev Market", "Tsoj Delev Heights" },
                SkyStationName = "Tsoj Delev Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.KalunAmir,
                Name = "Kalun Amir",
                Subtitle = "Augmenta System — Terran Federation, secure, station tech 8, purple plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.677f, 0.92f, 1f),
                GroundTowns = new string[] { "Kalun Amir Port", "Kalun Amir Landing", "Kalun Amir District", "Kalun Amir Reach", "Kalun Amir Harbor", "Kalun Amir Prime", "Kalun Amir Market", "Kalun Amir Heights" },
                SkyStationName = "Kalun Amir Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.GomeC,
                Name = "Gome C",
                Subtitle = "Augmenta System — Terran Federation, secure, station tech 1, jumpgate planet, purple plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.571f, 0.92f, 1f),
                GroundTowns = new string[] { "Gome C Port", "Gome C Landing", "Gome C District", "Gome C Reach", "Gome C Harbor", "Gome C Prime", "Gome C Market", "Gome C Heights" },
                SkyStationName = "Gome C Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Nyrand,
                Name = "Nyrand",
                Subtitle = "Augmenta System — Terran Federation, secure, station tech 6, purple plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.465f, 0.92f, 1f),
                GroundTowns = new string[] { "Nyrand Port", "Nyrand Landing", "Nyrand District", "Nyrand Reach", "Nyrand Harbor", "Nyrand Prime", "Nyrand Market", "Nyrand Heights" },
                SkyStationName = "Nyrand Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Alioth,
                Name = "Alioth",
                Subtitle = "Augmenta System — Terran Federation, secure, station tech 6, purple plasma — 19 stations",
                AccentColor = new Color(0.47f, 0.414f, 0.92f, 1f),
                GroundTowns = new string[] { "Alioth Port", "Alioth Landing", "Alioth District", "Alioth Reach", "Alioth Harbor", "Alioth Prime", "Alioth Market", "Alioth Heights" },
                SkyStationName = "Alioth Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.DamarqueI,
                Name = "Damarque I",
                Subtitle = "Augmenta System — Terran Federation, secure, station tech 5, purple plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.92f, 0.844f, 1f),
                GroundTowns = new string[] { "Damarque I Port", "Damarque I Landing", "Damarque I District", "Damarque I Reach", "Damarque I Harbor", "Damarque I Prime", "Damarque I Market", "Damarque I Heights" },
                SkyStationName = "Damarque I Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Kothar,
                Name = "Kothar",
                Subtitle = "Beidan System — Terran Federation, secure, station tech 10, no Space Lounge in GoF2, Khador-only system in GoF2, blue plasma — 19 stations",
                AccentColor = new Color(0.47f, 0.414f, 0.92f, 1f),
                GroundTowns = new string[] { "Kothar Port", "Kothar Landing", "Kothar District", "Kothar Reach", "Kothar Harbor", "Kothar Prime", "Kothar Market", "Kothar Heights" },
                SkyStationName = "Kothar Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Valadon,
                Name = "Valadon",
                Subtitle = "Buntta System — Terran Federation, average, station tech 3, jumpgate planet, purple plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.783f, 0.92f, 1f),
                GroundTowns = new string[] { "Valadon Port", "Valadon Landing", "Valadon District", "Valadon Reach", "Valadon Harbor", "Valadon Prime", "Valadon Market", "Valadon Heights" },
                SkyStationName = "Valadon Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.KoOn,
                Name = "Ko-on",
                Subtitle = "Buntta System — Terran Federation, average, station tech 5, purple plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.677f, 0.92f, 1f),
                GroundTowns = new string[] { "Ko-on Port", "Ko-on Landing", "Ko-on District", "Ko-on Reach", "Ko-on Harbor", "Ko-on Prime", "Ko-on Market", "Ko-on Heights" },
                SkyStationName = "Ko-on Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Epigome,
                Name = "Epigome",
                Subtitle = "Buntta System — Terran Federation, average, station tech 8, purple plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.571f, 0.92f, 1f),
                GroundTowns = new string[] { "Epigome Port", "Epigome Landing", "Epigome District", "Epigome Reach", "Epigome Harbor", "Epigome Prime", "Epigome Market", "Epigome Heights" },
                SkyStationName = "Epigome Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Arpalys,
                Name = "Arpalys",
                Subtitle = "Buntta System — Terran Federation, average, station tech 4, purple plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.465f, 0.92f, 1f),
                GroundTowns = new string[] { "Arpalys Port", "Arpalys Landing", "Arpalys District", "Arpalys Reach", "Arpalys Harbor", "Arpalys Prime", "Arpalys Market", "Arpalys Heights" },
                SkyStationName = "Arpalys Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Isonoma,
                Name = "Isonoma",
                Subtitle = "Buntta System — Terran Federation, average, station tech 9, purple plasma — 19 stations",
                AccentColor = new Color(0.47f, 0.414f, 0.92f, 1f),
                GroundTowns = new string[] { "Isonoma Port", "Isonoma Landing", "Isonoma District", "Isonoma Reach", "Isonoma Harbor", "Isonoma Prime", "Isonoma Market", "Isonoma Heights" },
                SkyStationName = "Isonoma Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Dis,
                Name = "Dis",
                Subtitle = "Magnetar System — Terran Federation, secure, station tech 7, jumpgate planet, blue plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.465f, 0.92f, 1f),
                GroundTowns = new string[] { "Dis Port", "Dis Landing", "Dis District", "Dis Reach", "Dis Harbor", "Dis Prime", "Dis Market", "Dis Heights" },
                SkyStationName = "Dis Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Unotok,
                Name = "Unotok",
                Subtitle = "Magnetar System — Terran Federation, secure, station tech 2, blue plasma — 19 stations",
                AccentColor = new Color(0.47f, 0.414f, 0.92f, 1f),
                GroundTowns = new string[] { "Unotok Port", "Unotok Landing", "Unotok District", "Unotok Reach", "Unotok Harbor", "Unotok Prime", "Unotok Market", "Unotok Heights" },
                SkyStationName = "Unotok Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Zepar,
                Name = "Zepar",
                Subtitle = "Magnetar System — Terran Federation, secure, station tech 4, blue plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.92f, 0.844f, 1f),
                GroundTowns = new string[] { "Zepar Port", "Zepar Landing", "Zepar District", "Zepar Reach", "Zepar Harbor", "Zepar Prime", "Zepar Market", "Zepar Heights" },
                SkyStationName = "Zepar Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.LonNion,
                Name = "Lon Nion",
                Subtitle = "Magnetar System — Terran Federation, secure, station tech 4, blue plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.89f, 0.92f, 1f),
                GroundTowns = new string[] { "Lon Nion Port", "Lon Nion Landing", "Lon Nion District", "Lon Nion Reach", "Lon Nion Harbor", "Lon Nion Prime", "Lon Nion Market", "Lon Nion Heights" },
                SkyStationName = "Lon Nion Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Kanado,
                Name = "Kanado",
                Subtitle = "Magnetar System — Terran Federation, secure, station tech 1, blue plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.783f, 0.92f, 1f),
                GroundTowns = new string[] { "Kanado Port", "Kanado Landing", "Kanado District", "Kanado Reach", "Kanado Harbor", "Kanado Prime", "Kanado Market", "Kanado Heights" },
                SkyStationName = "Kanado Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Decimus,
                Name = "Decimus",
                Subtitle = "Pan System — Terran Federation, risky, station tech 9, jumpgate planet, purple plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.89f, 0.92f, 1f),
                GroundTowns = new string[] { "Decimus Port", "Decimus Landing", "Decimus District", "Decimus Reach", "Decimus Harbor", "Decimus Prime", "Decimus Market", "Decimus Heights" },
                SkyStationName = "Decimus Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Emisto,
                Name = "Emisto",
                Subtitle = "Pan System — Terran Federation, risky, station tech 9, purple plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.783f, 0.92f, 1f),
                GroundTowns = new string[] { "Emisto Port", "Emisto Landing", "Emisto District", "Emisto Reach", "Emisto Harbor", "Emisto Prime", "Emisto Market", "Emisto Heights" },
                SkyStationName = "Emisto Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Binon,
                Name = "Binon",
                Subtitle = "Pan System — Terran Federation, risky, station tech 10, purple plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.677f, 0.92f, 1f),
                GroundTowns = new string[] { "Binon Port", "Binon Landing", "Binon District", "Binon Reach", "Binon Harbor", "Binon Prime", "Binon Market", "Binon Heights" },
                SkyStationName = "Binon Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Coppolite,
                Name = "Coppolite",
                Subtitle = "Pan System — Terran Federation, risky, station tech 8, purple plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.571f, 0.92f, 1f),
                GroundTowns = new string[] { "Coppolite Port", "Coppolite Landing", "Coppolite District", "Coppolite Reach", "Coppolite Harbor", "Coppolite Prime", "Coppolite Market", "Coppolite Heights" },
                SkyStationName = "Coppolite Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Taygete,
                Name = "Taygete",
                Subtitle = "Pan System — Terran Federation, risky, station tech 9, purple plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.465f, 0.92f, 1f),
                GroundTowns = new string[] { "Taygete Port", "Taygete Landing", "Taygete District", "Taygete Reach", "Taygete Harbor", "Taygete Prime", "Taygete Market", "Taygete Heights" },
                SkyStationName = "Taygete Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Festus,
                Name = "Festus",
                Subtitle = "Pescal Inartu System — Terran Federation, risky, station tech 7, jumpgate planet, purple plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.571f, 0.92f, 1f),
                GroundTowns = new string[] { "Festus Port", "Festus Landing", "Festus District", "Festus Reach", "Festus Harbor", "Festus Prime", "Festus Market", "Festus Heights" },
                SkyStationName = "Festus Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Dima,
                Name = "Dima",
                Subtitle = "Pescal Inartu System — Terran Federation, risky, station tech 4, purple plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.465f, 0.92f, 1f),
                GroundTowns = new string[] { "Dima Port", "Dima Landing", "Dima District", "Dima Reach", "Dima Harbor", "Dima Prime", "Dima Market", "Dima Heights" },
                SkyStationName = "Dima Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Fejar,
                Name = "Fejar",
                Subtitle = "Pescal Inartu System — Terran Federation, risky, station tech 2, purple plasma — 19 stations",
                AccentColor = new Color(0.47f, 0.414f, 0.92f, 1f),
                GroundTowns = new string[] { "Fejar Port", "Fejar Landing", "Fejar District", "Fejar Reach", "Fejar Harbor", "Fejar Prime", "Fejar Market", "Fejar Heights" },
                SkyStationName = "Fejar Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Maissa,
                Name = "Maissa",
                Subtitle = "Pescal Inartu System — Terran Federation, risky, station tech 2, purple plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.92f, 0.844f, 1f),
                GroundTowns = new string[] { "Maissa Port", "Maissa Landing", "Maissa District", "Maissa Reach", "Maissa Harbor", "Maissa Prime", "Maissa Market", "Maissa Heights" },
                SkyStationName = "Maissa Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Sobotnik,
                Name = "Sobotnik",
                Subtitle = "Pescal Inartu System — Terran Federation, risky, station tech 5, purple plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.89f, 0.92f, 1f),
                GroundTowns = new string[] { "Sobotnik Port", "Sobotnik Landing", "Sobotnik District", "Sobotnik Reach", "Sobotnik Harbor", "Sobotnik Prime", "Sobotnik Market", "Sobotnik Heights" },
                SkyStationName = "Sobotnik Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Kumppa,
                Name = "Kumppa",
                Subtitle = "Prospero System — Terran Federation, risky, station tech 1, jumpgate planet, blue plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.92f, 0.844f, 1f),
                GroundTowns = new string[] { "Kumppa Port", "Kumppa Landing", "Kumppa District", "Kumppa Reach", "Kumppa Harbor", "Kumppa Prime", "Kumppa Market", "Kumppa Heights" },
                SkyStationName = "Kumppa Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Teres,
                Name = "Teres",
                Subtitle = "Prospero System — Terran Federation, risky, station tech 4, blue plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.89f, 0.92f, 1f),
                GroundTowns = new string[] { "Teres Port", "Teres Landing", "Teres District", "Teres Reach", "Teres Harbor", "Teres Prime", "Teres Market", "Teres Heights" },
                SkyStationName = "Teres Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.PluralZ,
                Name = "Plural Z",
                Subtitle = "Prospero System — Terran Federation, risky, station tech 8, blue plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.783f, 0.92f, 1f),
                GroundTowns = new string[] { "Plural Z Port", "Plural Z Landing", "Plural Z District", "Plural Z Reach", "Plural Z Harbor", "Plural Z Prime", "Plural Z Market", "Plural Z Heights" },
                SkyStationName = "Plural Z Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Marktesh,
                Name = "Marktesh",
                Subtitle = "Prospero System — Terran Federation, risky, station tech 7, blue plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.677f, 0.92f, 1f),
                GroundTowns = new string[] { "Marktesh Port", "Marktesh Landing", "Marktesh District", "Marktesh Reach", "Marktesh Harbor", "Marktesh Prime", "Marktesh Market", "Marktesh Heights" },
                SkyStationName = "Marktesh Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.UrdaArcturius,
                Name = "Urda Arcturius",
                Subtitle = "Prospero System — Terran Federation, risky, station tech 7, blue plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.571f, 0.92f, 1f),
                GroundTowns = new string[] { "Urda Arcturius Port", "Urda Arcturius Landing", "Urda Arcturius District", "Urda Arcturius Reach", "Urda Arcturius Harbor", "Urda Arcturius Prime", "Urda Arcturius Market", "Urda Arcturius Heights" },
                SkyStationName = "Urda Arcturius Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Kappa,
                Name = "Kappa",
                Subtitle = "Union System — Terran Federation, average, station tech 5, jumpgate planet, blue plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.677f, 0.92f, 1f),
                GroundTowns = new string[] { "Kappa Port", "Kappa Landing", "Kappa District", "Kappa Reach", "Kappa Harbor", "Kappa Prime", "Kappa Market", "Kappa Heights" },
                SkyStationName = "Kappa Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Suttnar,
                Name = "Suttnar",
                Subtitle = "Union System — Terran Federation, average, station tech 2, blue plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.571f, 0.92f, 1f),
                GroundTowns = new string[] { "Suttnar Port", "Suttnar Landing", "Suttnar District", "Suttnar Reach", "Suttnar Harbor", "Suttnar Prime", "Suttnar Market", "Suttnar Heights" },
                SkyStationName = "Suttnar Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Tornard,
                Name = "Tornard",
                Subtitle = "Union System — Terran Federation, average, station tech 2, blue plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.465f, 0.92f, 1f),
                GroundTowns = new string[] { "Tornard Port", "Tornard Landing", "Tornard District", "Tornard Reach", "Tornard Harbor", "Tornard Prime", "Tornard Market", "Tornard Heights" },
                SkyStationName = "Tornard Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Lopat,
                Name = "Lopat",
                Subtitle = "Vulpes System — Terran Federation, risky, station tech 7, jumpgate planet, blue plasma — 19 stations",
                AccentColor = new Color(0.47f, 0.414f, 0.92f, 1f),
                GroundTowns = new string[] { "Lopat Port", "Lopat Landing", "Lopat District", "Lopat Reach", "Lopat Harbor", "Lopat Prime", "Lopat Market", "Lopat Heights" },
                SkyStationName = "Lopat Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.InariOnu,
                Name = "Inari Onu",
                Subtitle = "Vulpes System — Terran Federation, risky, station tech 9, blue plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.92f, 0.844f, 1f),
                GroundTowns = new string[] { "Inari Onu Port", "Inari Onu Landing", "Inari Onu District", "Inari Onu Reach", "Inari Onu Harbor", "Inari Onu Prime", "Inari Onu Market", "Inari Onu Heights" },
                SkyStationName = "Inari Onu Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Orcon,
                Name = "Orcon",
                Subtitle = "Vulpes System — Terran Federation, risky, station tech 4, blue plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.89f, 0.92f, 1f),
                GroundTowns = new string[] { "Orcon Port", "Orcon Landing", "Orcon District", "Orcon Reach", "Orcon Harbor", "Orcon Prime", "Orcon Market", "Orcon Heights" },
                SkyStationName = "Orcon Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Sorox,
                Name = "Sorox",
                Subtitle = "Vulpes System — Terran Federation, risky, station tech 5, blue plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.783f, 0.92f, 1f),
                GroundTowns = new string[] { "Sorox Port", "Sorox Landing", "Sorox District", "Sorox Reach", "Sorox Harbor", "Sorox Prime", "Sorox Market", "Sorox Heights" },
                SkyStationName = "Sorox Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Oni,
                Name = "Oni",
                Subtitle = "Vulpes System — Terran Federation, risky, station tech 6, blue plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.677f, 0.92f, 1f),
                GroundTowns = new string[] { "Oni Port", "Oni Landing", "Oni District", "Oni Reach", "Oni Harbor", "Oni Prime", "Oni Market", "Oni Heights" },
                SkyStationName = "Oni Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Thynome,
                Name = "Thynome",
                Subtitle = "Wolf-Reiser System — Terran Federation, secure, station tech 10, jumpgate planet, blue plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.783f, 0.92f, 1f),
                GroundTowns = new string[] { "Thynome Port", "Thynome Landing", "Thynome District", "Thynome Reach", "Thynome Harbor", "Thynome Prime", "Thynome Market", "Thynome Heights" },
                SkyStationName = "Thynome Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.BAkrram,
                Name = "B'akrram",
                Subtitle = "K'ontrr System — Vossk Empire, dangerous, station tech 10, red plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.687f, 0.414f, 1f),
                GroundTowns = new string[] { "B'akrram K'rrath", "B'akrram S'korr", "B'akrram M'akk", "B'akrram T'orr", "B'akrram V'esh", "B'akrram R'akkt", "B'akrram N'orr", "B'akrram G'esh" },
                SkyStationName = "B'akrram Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.EKkide,
                Name = "E'kkide",
                Subtitle = "K'ontrr System — Vossk Empire, dangerous, station tech 3, red plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.794f, 0.414f, 1f),
                GroundTowns = new string[] { "E'kkide K'rrath", "E'kkide S'korr", "E'kkide M'akk", "E'kkide T'orr", "E'kkide V'esh", "E'kkide R'akkt", "E'kkide N'orr", "E'kkide G'esh" },
                SkyStationName = "E'kkide Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.MakkeSIk,
                Name = "Makke S'ik",
                Subtitle = "K'ontrr System — Vossk Empire, dangerous, station tech 9, jumpgate planet, red plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.414f, 0.672f, 1f),
                GroundTowns = new string[] { "Makke S'ik K'rrath", "Makke S'ik S'korr", "Makke S'ik M'akk", "Makke S'ik T'orr", "Makke S'ik V'esh", "Makke S'ik R'akkt", "Makke S'ik N'orr", "Makke S'ik G'esh" },
                SkyStationName = "Makke S'ik Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.ARkOomk,
                Name = "A'rk Oomk",
                Subtitle = "K'ontrr System — Vossk Empire, dangerous, station tech 6, red plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.414f, 0.566f, 1f),
                GroundTowns = new string[] { "A'rk Oomk K'rrath", "A'rk Oomk S'korr", "A'rk Oomk M'akk", "A'rk Oomk T'orr", "A'rk Oomk V'esh", "A'rk Oomk R'akkt", "A'rk Oomk N'orr", "A'rk Oomk G'esh" },
                SkyStationName = "A'rk Oomk Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.BakWOk,
                Name = "Bak W'ok",
                Subtitle = "K'ontrr System — Vossk Empire, dangerous, station tech 8, red plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.414f, 0.46f, 1f),
                GroundTowns = new string[] { "Bak W'ok K'rrath", "Bak W'ok S'korr", "Bak W'ok M'akk", "Bak W'ok T'orr", "Bak W'ok V'esh", "Bak W'ok R'akkt", "Bak W'ok N'orr", "Bak W'ok G'esh" },
                SkyStationName = "Bak W'ok Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.VuS,
                Name = "Vu's",
                Subtitle = "Me'enkk System — Vossk Empire, dangerous, station tech 6, red plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.414f, 0.566f, 1f),
                GroundTowns = new string[] { "Vu's K'rrath", "Vu's S'korr", "Vu's M'akk", "Vu's T'orr", "Vu's V'esh", "Vu's R'akkt", "Vu's N'orr", "Vu's G'esh" },
                SkyStationName = "Vu's Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.BorMOkk,
                Name = "Bor M'okk",
                Subtitle = "Me'enkk System — Vossk Empire, dangerous, station tech 9, jumpgate planet, red plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.414f, 0.46f, 1f),
                GroundTowns = new string[] { "Bor M'okk K'rrath", "Bor M'okk S'korr", "Bor M'okk M'akk", "Bor M'okk T'orr", "Bor M'okk V'esh", "Bor M'okk R'akkt", "Bor M'okk N'orr", "Bor M'okk G'esh" },
                SkyStationName = "Bor M'okk Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.BakSOndorr,
                Name = "Bak S'ondorr",
                Subtitle = "Me'enkk System — Vossk Empire, dangerous, station tech 6, red plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.475f, 0.414f, 1f),
                GroundTowns = new string[] { "Bak S'ondorr K'rrath", "Bak S'ondorr S'korr", "Bak S'ondorr M'akk", "Bak S'ondorr T'orr", "Bak S'ondorr V'esh", "Bak S'ondorr R'akkt", "Bak S'ondorr N'orr", "Bak S'ondorr G'esh" },
                SkyStationName = "Bak S'ondorr Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.KanTarr,
                Name = "Kan'Tarr",
                Subtitle = "Me'enkk System — Vossk Empire, dangerous, station tech 8, red plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.581f, 0.414f, 1f),
                GroundTowns = new string[] { "Kan'Tarr K'rrath", "Kan'Tarr S'korr", "Kan'Tarr M'akk", "Kan'Tarr T'orr", "Kan'Tarr V'esh", "Kan'Tarr R'akkt", "Kan'Tarr N'orr", "Kan'Tarr G'esh" },
                SkyStationName = "Kan'Tarr Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.SPorrk,
                Name = "S'porrk",
                Subtitle = "Ni'mrrod System — Vossk Empire, dangerous, station tech 3, red plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.581f, 0.414f, 1f),
                GroundTowns = new string[] { "S'porrk K'rrath", "S'porrk S'korr", "S'porrk M'akk", "S'porrk T'orr", "S'porrk V'esh", "S'porrk R'akkt", "S'porrk N'orr", "S'porrk G'esh" },
                SkyStationName = "S'porrk Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.UkkaNIma,
                Name = "Ukka N'ima",
                Subtitle = "Ni'mrrod System — Vossk Empire, dangerous, station tech 2, jumpgate planet, red plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.687f, 0.414f, 1f),
                GroundTowns = new string[] { "Ukka N'ima K'rrath", "Ukka N'ima S'korr", "Ukka N'ima M'akk", "Ukka N'ima T'orr", "Ukka N'ima V'esh", "Ukka N'ima R'akkt", "Ukka N'ima N'orr", "Ukka N'ima G'esh" },
                SkyStationName = "Ukka N'ima Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.EkrrURra,
                Name = "Ekrr U'rra",
                Subtitle = "Ni'mrrod System — Vossk Empire, dangerous, station tech 1, red plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.794f, 0.414f, 1f),
                GroundTowns = new string[] { "Ekrr U'rra K'rrath", "Ekrr U'rra S'korr", "Ekrr U'rra M'akk", "Ekrr U'rra T'orr", "Ekrr U'rra V'esh", "Ekrr U'rra R'akkt", "Ekrr U'rra N'orr", "Ekrr U'rra G'esh" },
                SkyStationName = "Ekrr U'rra Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.KAne,
                Name = "K'ane",
                Subtitle = "Ni'mrrod System — Vossk Empire, dangerous, station tech 3, red plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.414f, 0.672f, 1f),
                GroundTowns = new string[] { "K'ane K'rrath", "K'ane S'korr", "K'ane M'akk", "K'ane T'orr", "K'ane V'esh", "K'ane R'akkt", "K'ane N'orr", "K'ane G'esh" },
                SkyStationName = "K'ane Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Narsaxa,
                Name = "Narsaxa",
                Subtitle = "Ni'mrrod System — Vossk Empire, dangerous, station tech 3, red plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.414f, 0.566f, 1f),
                GroundTowns = new string[] { "Narsaxa K'rrath", "Narsaxa S'korr", "Narsaxa M'akk", "Narsaxa T'orr", "Narsaxa V'esh", "Narsaxa R'akkt", "Narsaxa N'orr", "Narsaxa G'esh" },
                SkyStationName = "Narsaxa Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.KkitSUkk,
                Name = "Kkit S'ukk",
                Subtitle = "Oom'bak System — Vossk Empire, average, station tech 6, jumpgate planet, blue plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.414f, 0.672f, 1f),
                GroundTowns = new string[] { "Kkit S'ukk K'rrath", "Kkit S'ukk S'korr", "Kkit S'ukk M'akk", "Kkit S'ukk T'orr", "Kkit S'ukk V'esh", "Kkit S'ukk R'akkt", "Kkit S'ukk N'orr", "Kkit S'ukk G'esh" },
                SkyStationName = "Kkit S'ukk Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.LIkirr,
                Name = "L'ikirr",
                Subtitle = "Oom'bak System — Vossk Empire, average, station tech 6, blue plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.414f, 0.566f, 1f),
                GroundTowns = new string[] { "L'ikirr K'rrath", "L'ikirr S'korr", "L'ikirr M'akk", "L'ikirr T'orr", "L'ikirr V'esh", "L'ikirr R'akkt", "L'ikirr N'orr", "L'ikirr G'esh" },
                SkyStationName = "L'ikirr Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.SInokk,
                Name = "S'inokk",
                Subtitle = "S'kolptorr System — Vossk Empire, risky, station tech 5, jumpgate planet, red plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.475f, 0.414f, 1f),
                GroundTowns = new string[] { "S'inokk K'rrath", "S'inokk S'korr", "S'inokk M'akk", "S'inokk T'orr", "S'inokk V'esh", "S'inokk R'akkt", "S'inokk N'orr", "S'inokk G'esh" },
                SkyStationName = "S'inokk Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.FErr,
                Name = "F'err",
                Subtitle = "S'kolptorr System — Vossk Empire, risky, station tech 10, red plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.581f, 0.414f, 1f),
                GroundTowns = new string[] { "F'err K'rrath", "F'err S'korr", "F'err M'akk", "F'err T'orr", "F'err V'esh", "F'err R'akkt", "F'err N'orr", "F'err G'esh" },
                SkyStationName = "F'err Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.BAkka,
                Name = "B'akka",
                Subtitle = "S'kolptorr System — Vossk Empire, risky, station tech 4, red plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.687f, 0.414f, 1f),
                GroundTowns = new string[] { "B'akka K'rrath", "B'akka S'korr", "B'akka M'akk", "B'akka T'orr", "B'akka V'esh", "B'akka R'akkt", "B'akka N'orr", "B'akka G'esh" },
                SkyStationName = "B'akka Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.BErrokk,
                Name = "B'errokk",
                Subtitle = "S'kolptorr System — Vossk Empire, risky, station tech 9, red plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.794f, 0.414f, 1f),
                GroundTowns = new string[] { "B'errokk K'rrath", "B'errokk S'korr", "B'errokk M'akk", "B'errokk T'orr", "B'errokk V'esh", "B'errokk R'akkt", "B'errokk N'orr", "B'errokk G'esh" },
                SkyStationName = "B'errokk Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.GaKkrr,
                Name = "Ga'kkrr",
                Subtitle = "S'kolptorr System — Vossk Empire, risky, station tech 6, red plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.414f, 0.672f, 1f),
                GroundTowns = new string[] { "Ga'kkrr K'rrath", "Ga'kkrr S'korr", "Ga'kkrr M'akk", "Ga'kkrr T'orr", "Ga'kkrr V'esh", "Ga'kkrr R'akkt", "Ga'kkrr N'orr", "Ga'kkrr G'esh" },
                SkyStationName = "Ga'kkrr Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.TRryTRry,
                Name = "T'rry T'rry",
                Subtitle = "V'ikka System — Vossk Empire, average, station tech 3, jumpgate planet, purple plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.794f, 0.414f, 1f),
                GroundTowns = new string[] { "T'rry T'rry K'rrath", "T'rry T'rry S'korr", "T'rry T'rry M'akk", "T'rry T'rry T'orr", "T'rry T'rry V'esh", "T'rry T'rry R'akkt", "T'rry T'rry N'orr", "T'rry T'rry G'esh" },
                SkyStationName = "T'rry T'rry Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.NArrki,
                Name = "N'arrki",
                Subtitle = "V'ikka System — Vossk Empire, average, station tech 9, purple plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.414f, 0.672f, 1f),
                GroundTowns = new string[] { "N'arrki K'rrath", "N'arrki S'korr", "N'arrki M'akk", "N'arrki T'orr", "N'arrki V'esh", "N'arrki R'akkt", "N'arrki N'orr", "N'arrki G'esh" },
                SkyStationName = "N'arrki Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.MeTokka,
                Name = "Me'tokka",
                Subtitle = "V'ikka System — Vossk Empire, average, station tech 7, purple plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.414f, 0.566f, 1f),
                GroundTowns = new string[] { "Me'tokka K'rrath", "Me'tokka S'korr", "Me'tokka M'akk", "Me'tokka T'orr", "Me'tokka V'esh", "Me'tokka R'akkt", "Me'tokka N'orr", "Me'tokka G'esh" },
                SkyStationName = "Me'tokka Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.PErrka,
                Name = "P'errka",
                Subtitle = "V'ikka System — Vossk Empire, average, station tech 4, purple plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.414f, 0.46f, 1f),
                GroundTowns = new string[] { "P'errka K'rrath", "P'errka S'korr", "P'errka M'akk", "P'errka T'orr", "P'errka V'esh", "P'errka R'akkt", "P'errka N'orr", "P'errka G'esh" },
                SkyStationName = "P'errka Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.MaRrkka,
                Name = "Ma'rrkka",
                Subtitle = "V'ikka System — Vossk Empire, average, station tech 4, purple plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.475f, 0.414f, 1f),
                GroundTowns = new string[] { "Ma'rrkka K'rrath", "Ma'rrkka S'korr", "Ma'rrkka M'akk", "Ma'rrkka T'orr", "Ma'rrkka V'esh", "Ma'rrkka R'akkt", "Ma'rrkka N'orr", "Ma'rrkka G'esh" },
                SkyStationName = "Ma'rrkka Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.MAnkk,
                Name = "M'Ankk",
                Subtitle = "Wah'norr System — Vossk Empire, dangerous, station tech 6, red plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.414f, 0.46f, 1f),
                GroundTowns = new string[] { "M'Ankk K'rrath", "M'Ankk S'korr", "M'Ankk M'akk", "M'Ankk T'orr", "M'Ankk V'esh", "M'Ankk R'akkt", "M'Ankk N'orr", "M'Ankk G'esh" },
                SkyStationName = "M'Ankk Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.VaLerrm,
                Name = "Va'lerrm",
                Subtitle = "Wah'norr System — Vossk Empire, dangerous, station tech 9, red plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.475f, 0.414f, 1f),
                GroundTowns = new string[] { "Va'lerrm K'rrath", "Va'lerrm S'korr", "Va'lerrm M'akk", "Va'lerrm T'orr", "Va'lerrm V'esh", "Va'lerrm R'akkt", "Va'lerrm N'orr", "Va'lerrm G'esh" },
                SkyStationName = "Va'lerrm Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.OMuarkk,
                Name = "O'muarkk",
                Subtitle = "Wah'norr System — Vossk Empire, dangerous, station tech 6, jumpgate planet, red plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.581f, 0.414f, 1f),
                GroundTowns = new string[] { "O'muarkk K'rrath", "O'muarkk S'korr", "O'muarkk M'akk", "O'muarkk T'orr", "O'muarkk V'esh", "O'muarkk R'akkt", "O'muarkk N'orr", "O'muarkk G'esh" },
                SkyStationName = "O'muarkk Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.BraMurr,
                Name = "Bra'Murr",
                Subtitle = "Wah'norr System — Vossk Empire, dangerous, station tech 8, red plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.687f, 0.414f, 1f),
                GroundTowns = new string[] { "Bra'Murr K'rrath", "Bra'Murr S'korr", "Bra'Murr M'akk", "Bra'Murr T'orr", "Bra'Murr V'esh", "Bra'Murr R'akkt", "Bra'Murr N'orr", "Bra'Murr G'esh" },
                SkyStationName = "Bra'Murr Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.PArrenkk,
                Name = "P'arrenkk",
                Subtitle = "Y'mirr System — Vossk Empire, dangerous, station tech 10, Khador-only system in GoF2, red plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.687f, 0.414f, 1f),
                GroundTowns = new string[] { "P'arrenkk K'rrath", "P'arrenkk S'korr", "P'arrenkk M'akk", "P'arrenkk T'orr", "P'arrenkk V'esh", "P'arrenkk R'akkt", "P'arrenkk N'orr", "P'arrenkk G'esh" },
                SkyStationName = "P'arrenkk Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.RrOstam,
                Name = "Rr'ostam",
                Subtitle = "Y'mirr System — Vossk Empire, dangerous, station tech 10, Khador-only system in GoF2, red plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.794f, 0.414f, 1f),
                GroundTowns = new string[] { "Rr'ostam K'rrath", "Rr'ostam S'korr", "Rr'ostam M'akk", "Rr'ostam T'orr", "Rr'ostam V'esh", "Rr'ostam R'akkt", "Rr'ostam N'orr", "Rr'ostam G'esh" },
                SkyStationName = "Rr'ostam Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.GUkkion,
                Name = "G'ukkion",
                Subtitle = "Y'mirr System — Vossk Empire, dangerous, station tech 10, Khador-only system in GoF2, red plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.414f, 0.672f, 1f),
                GroundTowns = new string[] { "G'ukkion K'rrath", "G'ukkion S'korr", "G'ukkion M'akk", "G'ukkion T'orr", "G'ukkion V'esh", "G'ukkion R'akkt", "G'ukkion N'orr", "G'ukkion G'esh" },
                SkyStationName = "G'ukkion Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.BaRrtu,
                Name = "Ba'rrtu",
                Subtitle = "Y'mirr System — Vossk Empire, dangerous, station tech 9, Khador-only system in GoF2, red plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.414f, 0.566f, 1f),
                GroundTowns = new string[] { "Ba'rrtu K'rrath", "Ba'rrtu S'korr", "Ba'rrtu M'akk", "Ba'rrtu T'orr", "Ba'rrtu V'esh", "Ba'rrtu R'akkt", "Ba'rrtu N'orr", "Ba'rrtu G'esh" },
                SkyStationName = "Ba'rrtu Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.KMirkk,
                Name = "K'mirkk",
                Subtitle = "Y'mirr System — Vossk Empire, dangerous, station tech 10, Khador-only system in GoF2, red plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.414f, 0.46f, 1f),
                GroundTowns = new string[] { "K'mirkk K'rrath", "K'mirkk S'korr", "K'mirkk M'akk", "K'mirkk T'orr", "K'mirkk V'esh", "K'mirkk R'akkt", "K'mirkk N'orr", "K'mirkk G'esh" },
                SkyStationName = "K'mirkk Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Nehma,
                Name = "Néhma",
                Subtitle = "Behén System — Nivelian Republic, risky, station tech 6, jumpgate planet, green plasma — 19 stations",
                AccentColor = new Color(0.485f, 0.92f, 0.414f, 1f),
                GroundTowns = new string[] { "Néhma Éhma", "Néhma Suhnu", "Néhma Manéh", "Néhma Aehma", "Néhma Shelén", "Néhma Névan", "Néhma Bosméh", "Néhma Aoéh" },
                SkyStationName = "Néhma Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.NesoAehma,
                Name = "Neso Aehma",
                Subtitle = "Behén System — Nivelian Republic, risky, station tech 4, green plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.92f, 0.449f, 1f),
                GroundTowns = new string[] { "Neso Aehma Éhma", "Neso Aehma Suhnu", "Neso Aehma Manéh", "Neso Aehma Aehma", "Neso Aehma Shelén", "Neso Aehma Névan", "Neso Aehma Bosméh", "Neso Aehma Aoéh" },
                SkyStationName = "Neso Aehma Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Duhnu,
                Name = "Duhnu",
                Subtitle = "Behén System — Nivelian Republic, risky, station tech 6, green plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.92f, 0.556f, 1f),
                GroundTowns = new string[] { "Duhnu Éhma", "Duhnu Suhnu", "Duhnu Manéh", "Duhnu Aehma", "Duhnu Shelén", "Duhnu Névan", "Duhnu Bosméh", "Duhnu Aoéh" },
                SkyStationName = "Duhnu Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.NehSuhnu,
                Name = "Néh Suhnu",
                Subtitle = "Behén System — Nivelian Republic, risky, station tech 4, green plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.92f, 0.662f, 1f),
                GroundTowns = new string[] { "Néh Suhnu Éhma", "Néh Suhnu Suhnu", "Néh Suhnu Manéh", "Néh Suhnu Aehma", "Néh Suhnu Shelén", "Néh Suhnu Névan", "Néh Suhnu Bosméh", "Néh Suhnu Aoéh" },
                SkyStationName = "Néh Suhnu Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.LanManeh,
                Name = "Lan Manéh",
                Subtitle = "Paréah System — Nivelian Republic, average, station tech 7, green plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.92f, 0.662f, 1f),
                GroundTowns = new string[] { "Lan Manéh Éhma", "Lan Manéh Suhnu", "Lan Manéh Manéh", "Lan Manéh Aehma", "Lan Manéh Shelén", "Lan Manéh Névan", "Lan Manéh Bosméh", "Lan Manéh Aoéh" },
                SkyStationName = "Lan Manéh Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Katashan,
                Name = "Katashán",
                Subtitle = "Paréah System — Nivelian Republic, average, station tech 6, jumpgate planet, green plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.92f, 0.768f, 1f),
                GroundTowns = new string[] { "Katashán Éhma", "Katashán Suhnu", "Katashán Manéh", "Katashán Aehma", "Katashán Shelén", "Katashán Névan", "Katashán Bosméh", "Katashán Aoéh" },
                SkyStationName = "Katashán Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Nevan,
                Name = "Névan",
                Subtitle = "Paréah System — Nivelian Republic, average, station tech 7, green plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.92f, 0.874f, 1f),
                GroundTowns = new string[] { "Névan Éhma", "Névan Suhnu", "Névan Manéh", "Névan Aehma", "Névan Shelén", "Névan Névan", "Névan Bosméh", "Névan Aoéh" },
                SkyStationName = "Névan Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Okana,
                Name = "Okana",
                Subtitle = "Paréah System — Nivelian Republic, average, station tech 9, green plasma — 19 stations",
                AccentColor = new Color(0.591f, 0.92f, 0.414f, 1f),
                GroundTowns = new string[] { "Okana Éhma", "Okana Suhnu", "Okana Manéh", "Okana Aehma", "Okana Shelén", "Okana Névan", "Okana Bosméh", "Okana Aoéh" },
                SkyStationName = "Okana Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Shelen,
                Name = "Shelén",
                Subtitle = "Paréah System — Nivelian Republic, average, station tech 9, green plasma — 19 stations",
                AccentColor = new Color(0.485f, 0.92f, 0.414f, 1f),
                GroundTowns = new string[] { "Shelén Éhma", "Shelén Suhnu", "Shelén Manéh", "Shelén Aehma", "Shelén Shelén", "Shelén Névan", "Shelén Bosméh", "Shelén Aoéh" },
                SkyStationName = "Shelén Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Genoh,
                Name = "Genoh",
                Subtitle = "Nesla System — Nivelian Republic, risky, station tech 10, jumpgate planet, green plasma — 19 stations",
                AccentColor = new Color(0.591f, 0.92f, 0.414f, 1f),
                GroundTowns = new string[] { "Genoh Éhma", "Genoh Suhnu", "Genoh Manéh", "Genoh Aehma", "Genoh Shelén", "Genoh Névan", "Genoh Bosméh", "Genoh Aoéh" },
                SkyStationName = "Genoh Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Hamina,
                Name = "Hamina",
                Subtitle = "Nesla System — Nivelian Republic, risky, station tech 8, green plasma — 19 stations",
                AccentColor = new Color(0.485f, 0.92f, 0.414f, 1f),
                GroundTowns = new string[] { "Hamina Éhma", "Hamina Suhnu", "Hamina Manéh", "Hamina Aehma", "Hamina Shelén", "Hamina Névan", "Hamina Bosméh", "Hamina Aoéh" },
                SkyStationName = "Hamina Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Gesehn,
                Name = "Geséhn",
                Subtitle = "Nesla System — Nivelian Republic, risky, station tech 3, green plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.92f, 0.449f, 1f),
                GroundTowns = new string[] { "Geséhn Éhma", "Geséhn Suhnu", "Geséhn Manéh", "Geséhn Aehma", "Geséhn Shelén", "Geséhn Névan", "Geséhn Bosméh", "Geséhn Aoéh" },
                SkyStationName = "Geséhn Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Aoeh,
                Name = "Aoéh",
                Subtitle = "Nesla System — Nivelian Republic, risky, station tech 2, green plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.92f, 0.556f, 1f),
                GroundTowns = new string[] { "Aoéh Éhma", "Aoéh Suhnu", "Aoéh Manéh", "Aoéh Aehma", "Aoéh Shelén", "Aoéh Névan", "Aoéh Bosméh", "Aoéh Aoéh" },
                SkyStationName = "Aoéh Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.AhmaEsoh,
                Name = "Ahma Ésoh",
                Subtitle = "Nesla System — Nivelian Republic, risky, station tech 5, green plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.92f, 0.662f, 1f),
                GroundTowns = new string[] { "Ahma Ésoh Éhma", "Ahma Ésoh Suhnu", "Ahma Ésoh Manéh", "Ahma Ésoh Aehma", "Ahma Ésoh Shelén", "Ahma Ésoh Névan", "Ahma Ésoh Bosméh", "Ahma Ésoh Aoéh" },
                SkyStationName = "Ahma Ésoh Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Nehbru,
                Name = "Nehébru",
                Subtitle = "Suteo System — Nivelian Republic, risky, station tech 8, jumpgate planet, purple plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.92f, 0.556f, 1f),
                GroundTowns = new string[] { "Nehébru Éhma", "Nehébru Suhnu", "Nehébru Manéh", "Nehébru Aehma", "Nehébru Shelén", "Nehébru Névan", "Nehébru Bosméh", "Nehébru Aoéh" },
                SkyStationName = "Nehébru Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Mahasa,
                Name = "Mahasa",
                Subtitle = "Suteo System — Nivelian Republic, risky, station tech 7, purple plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.92f, 0.662f, 1f),
                GroundTowns = new string[] { "Mahasa Éhma", "Mahasa Suhnu", "Mahasa Manéh", "Mahasa Aehma", "Mahasa Shelén", "Mahasa Névan", "Mahasa Bosméh", "Mahasa Aoéh" },
                SkyStationName = "Mahasa Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Anesa,
                Name = "Anesa",
                Subtitle = "Suteo System — Nivelian Republic, risky, station tech 10, purple plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.92f, 0.768f, 1f),
                GroundTowns = new string[] { "Anesa Éhma", "Anesa Suhnu", "Anesa Manéh", "Anesa Aehma", "Anesa Shelén", "Anesa Névan", "Anesa Bosméh", "Anesa Aoéh" },
                SkyStationName = "Anesa Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Gehlon,
                Name = "Géhlon",
                Subtitle = "Suteo System — Nivelian Republic, risky, station tech 9, purple plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.92f, 0.874f, 1f),
                GroundTowns = new string[] { "Géhlon Éhma", "Géhlon Suhnu", "Géhlon Manéh", "Géhlon Aehma", "Géhlon Shelén", "Géhlon Névan", "Géhlon Bosméh", "Géhlon Aoéh" },
                SkyStationName = "Géhlon Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Poseho,
                Name = "Posého",
                Subtitle = "Suteo System — Nivelian Republic, risky, station tech 10, purple plasma — 19 stations",
                AccentColor = new Color(0.591f, 0.92f, 0.414f, 1f),
                GroundTowns = new string[] { "Posého Éhma", "Posého Suhnu", "Posého Manéh", "Posého Aehma", "Posého Shelén", "Posého Névan", "Posého Bosméh", "Posého Aoéh" },
                SkyStationName = "Posého Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Ehna,
                Name = "Éhna",
                Subtitle = "Weymire System — Nivelian Republic, average, station tech 3, jumpgate planet, green plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.92f, 0.874f, 1f),
                GroundTowns = new string[] { "Éhna Éhma", "Éhna Suhnu", "Éhna Manéh", "Éhna Aehma", "Éhna Shelén", "Éhna Névan", "Éhna Bosméh", "Éhna Aoéh" },
                SkyStationName = "Éhna Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Himo,
                Name = "Himo",
                Subtitle = "Weymire System — Nivelian Republic, average, station tech 6, green plasma — 19 stations",
                AccentColor = new Color(0.591f, 0.92f, 0.414f, 1f),
                GroundTowns = new string[] { "Himo Éhma", "Himo Suhnu", "Himo Manéh", "Himo Aehma", "Himo Shelén", "Himo Névan", "Himo Bosméh", "Himo Aoéh" },
                SkyStationName = "Himo Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Bosmeh,
                Name = "Bosméh",
                Subtitle = "Weymire System — Nivelian Republic, average, station tech 7, green plasma — 19 stations",
                AccentColor = new Color(0.485f, 0.92f, 0.414f, 1f),
                GroundTowns = new string[] { "Bosméh Éhma", "Bosméh Suhnu", "Bosméh Manéh", "Bosméh Aehma", "Bosméh Shelén", "Bosméh Névan", "Bosméh Bosméh", "Bosméh Aoéh" },
                SkyStationName = "Bosméh Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Sahi,
                Name = "Sahi",
                Subtitle = "Weymire System — Nivelian Republic, average, station tech 8, green plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.92f, 0.449f, 1f),
                GroundTowns = new string[] { "Sahi Éhma", "Sahi Suhnu", "Sahi Manéh", "Sahi Aehma", "Sahi Shelén", "Sahi Névan", "Sahi Bosméh", "Sahi Aoéh" },
                SkyStationName = "Sahi Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Siameh,
                Name = "Siaméh",
                Subtitle = "Weymire System — Nivelian Republic, average, station tech 1, green plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.92f, 0.556f, 1f),
                GroundTowns = new string[] { "Siaméh Éhma", "Siaméh Suhnu", "Siaméh Manéh", "Siaméh Aehma", "Siaméh Shelén", "Siaméh Névan", "Siaméh Bosméh", "Siaméh Aoéh" },
                SkyStationName = "Siaméh Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.KallstaOmba,
                Name = "Kallsta Omba",
                Subtitle = "Eanya System — Mido Confederation, dangerous, station tech 5, jumpgate planet, green plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.702f, 0.414f, 1f),
                GroundTowns = new string[] { "Kallsta Omba Var", "Kallsta Omba Sao", "Kallsta Omba Psa", "Kallsta Omba Port", "Kallsta Omba Reach", "Kallsta Omba Market", "Kallsta Omba Landing", "Kallsta Omba Prime" },
                SkyStationName = "Kallsta Omba Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Euclades,
                Name = "Euclades",
                Subtitle = "Eanya System — Mido Confederation, dangerous, station tech 1, green plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.809f, 0.414f, 1f),
                GroundTowns = new string[] { "Euclades Var", "Euclades Sao", "Euclades Psa", "Euclades Port", "Euclades Reach", "Euclades Market", "Euclades Landing", "Euclades Prime" },
                SkyStationName = "Euclades Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Dekato,
                Name = "Dekato",
                Subtitle = "Eanya System — Mido Confederation, dangerous, station tech 9, green plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.915f, 0.414f, 1f),
                GroundTowns = new string[] { "Dekato Var", "Dekato Sao", "Dekato Psa", "Dekato Port", "Dekato Reach", "Dekato Market", "Dekato Landing", "Dekato Prime" },
                SkyStationName = "Dekato Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.PsaTori,
                Name = "Psa Tori",
                Subtitle = "Eanya System — Mido Confederation, dangerous, station tech 8, green plasma — 19 stations",
                AccentColor = new Color(0.819f, 0.92f, 0.414f, 1f),
                GroundTowns = new string[] { "Psa Tori Var", "Psa Tori Sao", "Psa Tori Psa", "Psa Tori Port", "Psa Tori Reach", "Psa Tori Market", "Psa Tori Landing", "Psa Tori Prime" },
                SkyStationName = "Psa Tori Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.SaoNoma,
                Name = "Sao Noma",
                Subtitle = "Eanya System — Mido Confederation, dangerous, station tech 8, green plasma — 19 stations",
                AccentColor = new Color(0.713f, 0.92f, 0.414f, 1f),
                GroundTowns = new string[] { "Sao Noma Var", "Sao Noma Sao", "Sao Noma Psa", "Sao Noma Port", "Sao Noma Reach", "Sao Noma Market", "Sao Noma Landing", "Sao Noma Prime" },
                SkyStationName = "Sao Noma Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Naneroh,
                Name = "Naneroh",
                Subtitle = "Ginoya System — Mido Confederation, dangerous, station tech 4, station destroyed in the Supernova storyline, green plasma — 19 stations",
                AccentColor = new Color(0.819f, 0.92f, 0.414f, 1f),
                GroundTowns = new string[] { "Naneroh Var", "Naneroh Sao", "Naneroh Psa", "Naneroh Port", "Naneroh Reach", "Naneroh Market", "Naneroh Landing", "Naneroh Prime" },
                SkyStationName = "Naneroh Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Valpatro,
                Name = "Valpatro",
                Subtitle = "Ginoya System — Mido Confederation, dangerous, station tech 5, station destroyed in the Supernova storyline, green plasma — 19 stations",
                AccentColor = new Color(0.713f, 0.92f, 0.414f, 1f),
                GroundTowns = new string[] { "Valpatro Var", "Valpatro Sao", "Valpatro Psa", "Valpatro Port", "Valpatro Reach", "Valpatro Market", "Valpatro Landing", "Valpatro Prime" },
                SkyStationName = "Valpatro Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Luur,
                Name = "Luur",
                Subtitle = "Ginoya System — Mido Confederation, dangerous, station tech 5, station destroyed in the Supernova storyline, green plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.49f, 0.414f, 1f),
                GroundTowns = new string[] { "Luur Var", "Luur Sao", "Luur Psa", "Luur Port", "Luur Reach", "Luur Market", "Luur Landing", "Luur Prime" },
                SkyStationName = "Luur Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.VarLupra,
                Name = "Var Lupra",
                Subtitle = "Ginoya System — Mido Confederation, dangerous, station tech 3, jumpgate planet, green plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.596f, 0.414f, 1f),
                GroundTowns = new string[] { "Jack Sparrow", "Davey Jones", "One-Eyed Willie", "Captain Hook", "Blackbeard", "Captain Kidd", "Anne Bonny", "Henry Morgan" },
                SkyStationName = "Var Lupra Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Tadram,
                Name = "Tadram",
                Subtitle = "Ginoya System — Mido Confederation, dangerous, station tech 6, green plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.702f, 0.414f, 1f),
                GroundTowns = new string[] { "Tadram Var", "Tadram Sao", "Tadram Psa", "Tadram Port", "Tadram Reach", "Tadram Market", "Tadram Landing", "Tadram Prime" },
                SkyStationName = "Tadram Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.DeuterIV,
                Name = "Deuter IV",
                Subtitle = "Mido System — Mido Confederation, dangerous, station tech 3, Khador-only system in GoF2, green plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.596f, 0.414f, 1f),
                GroundTowns = new string[] { "Deuter IV Var", "Deuter IV Sao", "Deuter IV Psa", "Deuter IV Port", "Deuter IV Reach", "Deuter IV Market", "Deuter IV Landing", "Deuter IV Prime" },
                SkyStationName = "Deuter IV Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.YrdalGedal,
                Name = "Yrdal Gedal",
                Subtitle = "Mido System — Mido Confederation, dangerous, station tech 3, Khador-only system in GoF2, green plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.702f, 0.414f, 1f),
                GroundTowns = new string[] { "Yrdal Gedal Var", "Yrdal Gedal Sao", "Yrdal Gedal Psa", "Yrdal Gedal Port", "Yrdal Gedal Reach", "Yrdal Gedal Market", "Yrdal Gedal Landing", "Yrdal Gedal Prime" },
                SkyStationName = "Yrdal Gedal Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Heinsten,
                Name = "Heinsten",
                Subtitle = "Mido System — Mido Confederation, dangerous, station tech 2, Khador-only system in GoF2, green plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.809f, 0.414f, 1f),
                GroundTowns = new string[] { "Heinsten Var", "Heinsten Sao", "Heinsten Psa", "Heinsten Port", "Heinsten Reach", "Heinsten Market", "Heinsten Landing", "Heinsten Prime" },
                SkyStationName = "Heinsten Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.VarHastra,
                Name = "Var Hastra",
                Subtitle = "Mido System — Mido Confederation, dangerous, station tech 2, Khador-only system in GoF2, green plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.915f, 0.414f, 1f),
                // Build #415 (Jesse): the Mido system is not
                // pirate — Var Hastra towns take the normal
                // Midorian naming pattern, not pirate names.
                GroundTowns = new string[] { "Var Hastra Var", "Var Hastra Sao", "Var Hastra Psa", "Var Hastra Port", "Var Hastra Reach", "Var Hastra Market", "Var Hastra Landing", "Var Hastra Prime" },
                SkyStationName = "Var Hastra Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Kernstal,
                Name = "Kernstal",
                Subtitle = "Mido System — Mido Confederation, dangerous, station tech 3, Khador-only system in GoF2, green plasma — 19 stations",
                AccentColor = new Color(0.819f, 0.92f, 0.414f, 1f),
                GroundTowns = new string[] { "Kernstal Var", "Kernstal Sao", "Kernstal Psa", "Kernstal Port", "Kernstal Reach", "Kernstal Market", "Kernstal Landing", "Kernstal Prime" },
                SkyStationName = "Kernstal Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Midantha,
                Name = "Midantha",
                Subtitle = "Talidor System — Mido Confederation, dangerous, station tech 4, green plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.915f, 0.414f, 1f),
                GroundTowns = new string[] { "Midantha Var", "Midantha Sao", "Midantha Psa", "Midantha Port", "Midantha Reach", "Midantha Market", "Midantha Landing", "Midantha Prime" },
                SkyStationName = "Midantha Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Tergalon,
                Name = "Tergalon",
                Subtitle = "Talidor System — Mido Confederation, dangerous, station tech 4, green plasma — 19 stations",
                AccentColor = new Color(0.819f, 0.92f, 0.414f, 1f),
                GroundTowns = new string[] { "Tergalon Var", "Tergalon Sao", "Tergalon Psa", "Tergalon Port", "Tergalon Reach", "Tergalon Market", "Tergalon Landing", "Tergalon Prime" },
                SkyStationName = "Tergalon Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.PsaLeri,
                Name = "Psa Leri",
                Subtitle = "Talidor System — Mido Confederation, dangerous, station tech 5, jumpgate planet, green plasma — 19 stations",
                AccentColor = new Color(0.713f, 0.92f, 0.414f, 1f),
                GroundTowns = new string[] { "Psa Leri Var", "Psa Leri Sao", "Psa Leri Psa", "Psa Leri Port", "Psa Leri Reach", "Psa Leri Market", "Psa Leri Landing", "Psa Leri Prime" },
                SkyStationName = "Psa Leri Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Merlur,
                Name = "Merlur",
                Subtitle = "Talidor System — Mido Confederation, dangerous, station tech 2, green plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.49f, 0.414f, 1f),
                GroundTowns = new string[] { "Merlur Var", "Merlur Sao", "Merlur Psa", "Merlur Port", "Merlur Reach", "Merlur Market", "Merlur Landing", "Merlur Prime" },
                SkyStationName = "Merlur Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.SaoLaros,
                Name = "Sao Laros",
                Subtitle = "Talidor System — Mido Confederation, dangerous, station tech 6, green plasma — 19 stations",
                AccentColor = new Color(0.92f, 0.596f, 0.414f, 1f),
                GroundTowns = new string[] { "Sao Laros Var", "Sao Laros Sao", "Sao Laros Psa", "Sao Laros Port", "Sao Laros Reach", "Sao Laros Market", "Sao Laros Landing", "Sao Laros Prime" },
                SkyStationName = "Sao Laros Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.VarDestro,
                Name = "Var Destro",
                Subtitle = "Loma System — Mido Confederation (pirate-run), dangerous, station tech 10, jumpgate planet, green plasma — 19 stations",
                AccentColor = new Color(0.5f, 0.414f, 0.92f, 1f),
                GroundTowns = new string[] { "Jack Sparrow", "Davey Jones", "One-Eyed Willie", "Captain Hook", "Blackbeard", "Captain Kidd", "Anne Bonny", "Henry Morgan" },
                SkyStationName = "Var Destro Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Quineros,
                Name = "Quineros",
                Subtitle = "Loma System — Mido Confederation (pirate-run), dangerous, station tech 10, green plasma — 19 stations",
                AccentColor = new Color(0.606f, 0.414f, 0.92f, 1f),
                GroundTowns = new string[] { "Jack Sparrow", "Davey Jones", "One-Eyed Willie", "Captain Hook", "Blackbeard", "Captain Kidd", "Anne Bonny", "Henry Morgan" },
                SkyStationName = "Quineros Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.SaoPerula,
                Name = "Sao Perula",
                Subtitle = "Loma System — Mido Confederation (pirate-run), dangerous, station tech 10, green plasma — 19 stations",
                AccentColor = new Color(0.713f, 0.414f, 0.92f, 1f),
                GroundTowns = new string[] { "Jack Sparrow", "Davey Jones", "One-Eyed Willie", "Captain Hook", "Blackbeard", "Captain Kidd", "Anne Bonny", "Henry Morgan" },
                SkyStationName = "Sao Perula Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Merxde,
                Name = "Merxde",
                Subtitle = "Alda System — Other, dangerous, no station in GoF2 (tech 0), outpost hangar kept, Khador-only system in GoF2 — 19 stations",
                AccentColor = new Color(0.576f, 0.414f, 0.92f, 1f),
                GroundTowns = new string[] { "Merxde Port", "Merxde Landing", "Merxde Reach", "Merxde Harbor", "Merxde Prime", "Merxde Market", "Merxde Heights", "Merxde District" },
                SkyStationName = "Merxde Outpost",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Selbah,
                Name = "Selbah",
                Subtitle = "Alda System — Other, dangerous, no station in GoF2 (tech 0), outpost hangar kept, Khador-only system in GoF2 — 19 stations",
                AccentColor = new Color(0.682f, 0.414f, 0.92f, 1f),
                GroundTowns = new string[] { "Selbah Port", "Selbah Landing", "Selbah Reach", "Selbah Harbor", "Selbah Prime", "Selbah Market", "Selbah Heights", "Selbah District" },
                SkyStationName = "Selbah Outpost",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Valkyrie,
                Name = "Valkyrie",
                Subtitle = "Her Jaza System — Other, risky, station tech 8 (Valkyrie Station), no Space Lounge in GoF2, Khador-only system in GoF2 — 19 stations",
                AccentColor = new Color(0.95f, 0.48f, 0.12f, 1f), // v670 Jesse GoF2 reference: orange Valkyrie
                GroundTowns = new string[] { "Valkyrie Port", "Valkyrie Landing", "Valkyrie Reach", "Valkyrie Harbor", "Valkyrie Prime", "Valkyrie Market", "Valkyrie Heights", "Valkyrie District" },
                SkyStationName = "Valkyrie Station",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Scion,
                Name = "Scion",
                Subtitle = "Her Jaza System — Other, risky, no station in GoF2 (tech 0), outpost hangar kept, Khador-only system in GoF2 — 19 stations",
                AccentColor = new Color(0.414f, 0.571f, 0.92f, 1f),
                GroundTowns = new string[] { "Scion Port", "Scion Landing", "Scion Reach", "Scion Harbor", "Scion Prime", "Scion Market", "Scion Heights", "Scion District" },
                SkyStationName = "Scion Outpost",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Nosdron,
                Name = "Nosdron",
                Subtitle = "Skavac System — Other, dangerous, no station in GoF2 (tech 0), outpost hangar kept, Khador-only system in GoF2 — 19 stations",
                AccentColor = new Color(0.788f, 0.414f, 0.92f, 1f),
                GroundTowns = new string[] { "Nosdron Port", "Nosdron Landing", "Nosdron Reach", "Nosdron Harbor", "Nosdron Prime", "Nosdron Market", "Nosdron Heights", "Nosdron District" },
                SkyStationName = "Nosdron Outpost",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Coromesk,
                Name = "Coromesk",
                Subtitle = "Skavac System — Other, dangerous, no station in GoF2 (tech 0), outpost hangar kept, Khador-only system in GoF2 — 19 stations",
                AccentColor = new Color(0.895f, 0.414f, 0.92f, 1f),
                GroundTowns = new string[] { "Coromesk Port", "Coromesk Landing", "Coromesk Reach", "Coromesk Harbor", "Coromesk Prime", "Coromesk Market", "Coromesk Heights", "Coromesk District" },
                SkyStationName = "Coromesk Outpost",
            },
            new DuneData.PlanetInfo
            {
                World = WorldId.Bervegor,
                Name = "Bervegor",
                Subtitle = "Skor Terpa System — Other, dangerous, no station in GoF2 (tech 0), outpost hangar kept, Khador-only system in GoF2, green plasma — 19 stations",
                AccentColor = new Color(0.414f, 0.465f, 0.92f, 1f),
                GroundTowns = new string[] { "Bervegor Port", "Bervegor Landing", "Bervegor Reach", "Bervegor Harbor", "Bervegor Prime", "Bervegor Market", "Bervegor Heights", "Bervegor District" },
                SkyStationName = "Bervegor Outpost",
            },
        };

        public static readonly SystemInfo[] Systems =
            new SystemInfo[]
        {
            new SystemInfo
            {
                Name = "Aquila System",
                Faction = "Terran Federation",
                AccentColor = new Color(0.38f, 0.676f, 0.95f, 1f),
                Members = new WorldId[] { WorldId.IoOmbak, WorldId.DendraEkta, WorldId.Carme, WorldId.Nepis, WorldId.TsojDelev },
                MemberNames = new string[] { "Io Ombak", "Dendra Ekta", "Carme", "Nepis", "Tsoj Delev" },
            },
            new SystemInfo
            {
                Name = "Augmenta System",
                Faction = "Terran Federation",
                AccentColor = new Color(0.38f, 0.676f, 0.95f, 1f),
                Members = new WorldId[] { WorldId.KalunAmir, WorldId.GomeC, WorldId.Nyrand, WorldId.Alioth, WorldId.DamarqueI },
                MemberNames = new string[] { "Kalun Amir", "Gome C", "Nyrand", "Alioth", "Damarque I" },
            },
            new SystemInfo
            {
                Name = "Beidan System",
                Faction = "Terran Federation",
                AccentColor = new Color(0.38f, 0.676f, 0.95f, 1f),
                Members = new WorldId[] { WorldId.Kothar },
                MemberNames = new string[] { "Kothar" },
            },
            new SystemInfo
            {
                Name = "Buntta System",
                Faction = "Terran Federation",
                AccentColor = new Color(0.38f, 0.676f, 0.95f, 1f),
                Members = new WorldId[] { WorldId.Valadon, WorldId.KoOn, WorldId.Epigome, WorldId.Arpalys, WorldId.Isonoma },
                MemberNames = new string[] { "Valadon", "Ko-on", "Epigome", "Arpalys", "Isonoma" },
            },
            new SystemInfo
            {
                Name = "Magnetar System",
                Faction = "Terran Federation",
                AccentColor = new Color(0.38f, 0.676f, 0.95f, 1f),
                Members = new WorldId[] { WorldId.Dis, WorldId.Unotok, WorldId.Zepar, WorldId.LonNion, WorldId.Kanado },
                MemberNames = new string[] { "Dis", "Unotok", "Zepar", "Lon Nion", "Kanado" },
            },
            new SystemInfo
            {
                Name = "Pan System",
                Faction = "Terran Federation",
                AccentColor = new Color(0.38f, 0.676f, 0.95f, 1f),
                Members = new WorldId[] { WorldId.Decimus, WorldId.Emisto, WorldId.Binon, WorldId.Coppolite, WorldId.Taygete },
                MemberNames = new string[] { "Decimus", "Emisto", "Binon", "Coppolite", "Taygete" },
            },
            new SystemInfo
            {
                Name = "Pescal Inartu System",
                Faction = "Terran Federation",
                AccentColor = new Color(0.38f, 0.676f, 0.95f, 1f),
                Members = new WorldId[] { WorldId.Festus, WorldId.Dima, WorldId.Fejar, WorldId.Maissa, WorldId.Sobotnik },
                MemberNames = new string[] { "Festus", "Dima", "Fejar", "Maissa", "Sobotnik" },
            },
            new SystemInfo
            {
                Name = "Prospero System",
                Faction = "Terran Federation",
                AccentColor = new Color(0.38f, 0.676f, 0.95f, 1f),
                Members = new WorldId[] { WorldId.Kumppa, WorldId.Teres, WorldId.PluralZ, WorldId.Marktesh, WorldId.UrdaArcturius },
                MemberNames = new string[] { "Kumppa", "Teres", "Plural Z", "Marktesh", "Urda Arcturius" },
            },
            new SystemInfo
            {
                Name = "Union System",
                Faction = "Terran Federation",
                AccentColor = new Color(0.38f, 0.676f, 0.95f, 1f),
                Members = new WorldId[] { WorldId.Kappa, WorldId.Suttnar, WorldId.Tornard },
                MemberNames = new string[] { "Kappa", "Suttnar", "Tornard" },
            },
            new SystemInfo
            {
                Name = "Vulpes System",
                Faction = "Terran Federation",
                AccentColor = new Color(0.38f, 0.676f, 0.95f, 1f),
                Members = new WorldId[] { WorldId.Lopat, WorldId.InariOnu, WorldId.Orcon, WorldId.Sorox, WorldId.Oni },
                MemberNames = new string[] { "Lopat", "Inari Onu", "Orcon", "Sorox", "Oni" },
            },
            new SystemInfo
            {
                Name = "Wolf-Reiser System",
                Faction = "Terran Federation",
                AccentColor = new Color(0.38f, 0.676f, 0.95f, 1f),
                Members = new WorldId[] { WorldId.Thynome },
                MemberNames = new string[] { "Thynome" },
            },
            new SystemInfo
            {
                Name = "K'ontrr System",
                Faction = "Vossk Empire",
                AccentColor = new Color(0.95f, 0.448f, 0.38f, 1f),
                Members = new WorldId[] { WorldId.BAkrram, WorldId.EKkide, WorldId.MakkeSIk, WorldId.ARkOomk, WorldId.BakWOk },
                MemberNames = new string[] { "B'akrram", "E'kkide", "Makke S'ik", "A'rk Oomk", "Bak W'ok" },
            },
            new SystemInfo
            {
                Name = "Me'enkk System",
                Faction = "Vossk Empire",
                AccentColor = new Color(0.95f, 0.448f, 0.38f, 1f),
                Members = new WorldId[] { WorldId.VuS, WorldId.BorMOkk, WorldId.BakSOndorr, WorldId.KanTarr },
                MemberNames = new string[] { "Vu's", "Bor M'okk", "Bak S'ondorr", "Kan'Tarr" },
            },
            new SystemInfo
            {
                Name = "Ni'mrrod System",
                Faction = "Vossk Empire",
                AccentColor = new Color(0.95f, 0.448f, 0.38f, 1f),
                Members = new WorldId[] { WorldId.SPorrk, WorldId.UkkaNIma, WorldId.EkrrURra, WorldId.KAne, WorldId.Narsaxa },
                MemberNames = new string[] { "S'porrk", "Ukka N'ima", "Ekrr U'rra", "K'ane", "Narsaxa" },
            },
            new SystemInfo
            {
                Name = "Oom'bak System",
                Faction = "Vossk Empire",
                AccentColor = new Color(0.95f, 0.448f, 0.38f, 1f),
                Members = new WorldId[] { WorldId.KkitSUkk, WorldId.LIkirr },
                MemberNames = new string[] { "Kkit S'ukk", "L'ikirr" },
            },
            new SystemInfo
            {
                Name = "S'kolptorr System",
                Faction = "Vossk Empire",
                AccentColor = new Color(0.95f, 0.448f, 0.38f, 1f),
                Members = new WorldId[] { WorldId.SInokk, WorldId.FErr, WorldId.BAkka, WorldId.BErrokk, WorldId.GaKkrr },
                MemberNames = new string[] { "S'inokk", "F'err", "B'akka", "B'errokk", "Ga'kkrr" },
            },
            new SystemInfo
            {
                Name = "V'ikka System",
                Faction = "Vossk Empire",
                AccentColor = new Color(0.95f, 0.448f, 0.38f, 1f),
                Members = new WorldId[] { WorldId.TRryTRry, WorldId.NArrki, WorldId.MeTokka, WorldId.PErrka, WorldId.MaRrkka },
                MemberNames = new string[] { "T'rry T'rry", "N'arrki", "Me'tokka", "P'errka", "Ma'rrkka" },
            },
            new SystemInfo
            {
                Name = "Wah'norr System",
                Faction = "Vossk Empire",
                AccentColor = new Color(0.95f, 0.448f, 0.38f, 1f),
                Members = new WorldId[] { WorldId.MAnkk, WorldId.VaLerrm, WorldId.OMuarkk, WorldId.BraMurr },
                MemberNames = new string[] { "M'Ankk", "Va'lerrm", "O'muarkk", "Bra'Murr" },
            },
            new SystemInfo
            {
                Name = "Y'mirr System",
                Faction = "Vossk Empire",
                AccentColor = new Color(0.95f, 0.448f, 0.38f, 1f),
                Members = new WorldId[] { WorldId.PArrenkk, WorldId.RrOstam, WorldId.GUkkion, WorldId.BaRrtu, WorldId.KMirkk },
                MemberNames = new string[] { "P'arrenkk", "Rr'ostam", "G'ukkion", "Ba'rrtu", "K'mirkk" },
            },
            new SystemInfo
            {
                Name = "Behén System",
                Faction = "Nivelian Republic",
                AccentColor = new Color(0.38f, 0.95f, 0.54f, 1f),
                Members = new WorldId[] { WorldId.Nehma, WorldId.NesoAehma, WorldId.Duhnu, WorldId.NehSuhnu },
                MemberNames = new string[] { "Néhma", "Neso Aehma", "Duhnu", "Néh Suhnu" },
            },
            new SystemInfo
            {
                Name = "Paréah System",
                Faction = "Nivelian Republic",
                AccentColor = new Color(0.38f, 0.95f, 0.54f, 1f),
                Members = new WorldId[] { WorldId.LanManeh, WorldId.Katashan, WorldId.Nevan, WorldId.Okana, WorldId.Shelen },
                MemberNames = new string[] { "Lan Manéh", "Katashán", "Névan", "Okana", "Shelén" },
            },
            new SystemInfo
            {
                Name = "Nesla System",
                Faction = "Nivelian Republic",
                AccentColor = new Color(0.38f, 0.95f, 0.54f, 1f),
                Members = new WorldId[] { WorldId.Genoh, WorldId.Hamina, WorldId.Gesehn, WorldId.Aoeh, WorldId.AhmaEsoh },
                MemberNames = new string[] { "Genoh", "Hamina", "Geséhn", "Aoéh", "Ahma Ésoh" },
            },
            new SystemInfo
            {
                Name = "Suteo System",
                Faction = "Nivelian Republic",
                AccentColor = new Color(0.38f, 0.95f, 0.54f, 1f),
                Members = new WorldId[] { WorldId.Nehbru, WorldId.Mahasa, WorldId.Anesa, WorldId.Gehlon, WorldId.Poseho },
                MemberNames = new string[] { "Nehébru", "Mahasa", "Anesa", "Géhlon", "Posého" },
            },
            new SystemInfo
            {
                Name = "Weymire System",
                Faction = "Nivelian Republic",
                AccentColor = new Color(0.38f, 0.95f, 0.54f, 1f),
                Members = new WorldId[] { WorldId.Ehna, WorldId.Himo, WorldId.Bosmeh, WorldId.Sahi, WorldId.Siameh },
                MemberNames = new string[] { "Éhna", "Himo", "Bosméh", "Sahi", "Siaméh" },
            },
            new SystemInfo
            {
                Name = "Eanya System",
                Faction = "Mido Confederation",
                AccentColor = new Color(0.95f, 0.825f, 0.38f, 1f),
                Members = new WorldId[] { WorldId.KallstaOmba, WorldId.Euclades, WorldId.Dekato, WorldId.PsaTori, WorldId.SaoNoma },
                MemberNames = new string[] { "Kallsta Omba", "Euclades", "Dekato", "Psa Tori", "Sao Noma" },
            },
            new SystemInfo
            {
                Name = "Ginoya System",
                Faction = "Mido Confederation",
                AccentColor = new Color(0.95f, 0.825f, 0.38f, 1f),
                Members = new WorldId[] { WorldId.Naneroh, WorldId.Valpatro, WorldId.Luur, WorldId.VarLupra, WorldId.Tadram },
                MemberNames = new string[] { "Naneroh", "Valpatro", "Luur", "Var Lupra", "Tadram" },
            },
            new SystemInfo
            {
                Name = "Mido System",
                Faction = "Mido Confederation",
                AccentColor = new Color(0.95f, 0.825f, 0.38f, 1f),
                Members = new WorldId[] { WorldId.DeuterIV, WorldId.YrdalGedal, WorldId.Heinsten, WorldId.VarHastra, WorldId.Kernstal },
                MemberNames = new string[] { "Deuter IV", "Yrdal Gedal", "Heinsten", "Var Hastra", "Kernstal" },
            },
            new SystemInfo
            {
                Name = "Talidor System",
                Faction = "Mido Confederation",
                AccentColor = new Color(0.95f, 0.825f, 0.38f, 1f),
                Members = new WorldId[] { WorldId.Midantha, WorldId.Tergalon, WorldId.PsaLeri, WorldId.Merlur, WorldId.SaoLaros },
                MemberNames = new string[] { "Midantha", "Tergalon", "Psa Leri", "Merlur", "Sao Laros" },
            },
            new SystemInfo
            {
                Name = "Loma System",
                Faction = "Mido Confederation (pirate-run)",
                AccentColor = new Color(0.836f, 0.38f, 0.95f, 1f),
                Members = new WorldId[] { WorldId.VarDestro, WorldId.Quineros, WorldId.SaoPerula },
                MemberNames = new string[] { "Var Destro", "Quineros", "Sao Perula" },
            },
            new SystemInfo
            {
                Name = "Alda System",
                Faction = "Other",
                AccentColor = new Color(0.562f, 0.38f, 0.95f, 1f),
                Members = new WorldId[] { WorldId.Merxde, WorldId.Selbah },
                MemberNames = new string[] { "Merxde", "Selbah" },
            },
            new SystemInfo
            {
                Name = "Her Jaza System",
                Faction = "Other",
                AccentColor = new Color(0.562f, 0.38f, 0.95f, 1f),
                Members = new WorldId[] { WorldId.Valkyrie, WorldId.Scion },
                MemberNames = new string[] { "Valkyrie", "Scion" },
            },
            new SystemInfo
            {
                Name = "Shima System",
                Faction = "Other",
                AccentColor = new Color(0.562f, 0.38f, 0.95f, 1f),
                Members = new WorldId[] { WorldId.Kaamo, WorldId.Pirate2 },
                MemberNames = new string[] { "Kaamo World", "Pirate Outpost" },
            },
            new SystemInfo
            {
                Name = "Skavac System",
                Faction = "Other",
                AccentColor = new Color(0.562f, 0.38f, 0.95f, 1f),
                Members = new WorldId[] { WorldId.Nosdron, WorldId.Coromesk },
                MemberNames = new string[] { "Nosdron", "Coromesk" },
            },
            new SystemInfo
            {
                Name = "Skor Terpa System",
                Faction = "Other",
                AccentColor = new Color(0.562f, 0.38f, 0.95f, 1f),
                Members = new WorldId[] { WorldId.Bervegor },
                MemberNames = new string[] { "Bervegor" },
            },
        };

        // Build #403 / v395 (Jesse 2026-12-18): ONE jumpgate
        // per system, at the ORIGINAL Galaxy on Fire 2 gate
        // planet (wiki Systems (GOF2) table, ¤ = planet with
        // jumpgate; ø = system not in the jumpgate network,
        // Khador only). Parallel to Systems; (WorldId)(-1) =
        // no jumpgate in the original game: Beidan, Y'mirr,
        // Mido, Alda, Her Jaza, Skavac, Skor Terpa.
        public static readonly WorldId[] GateWorlds =
            new WorldId[]
        {
            WorldId.IoOmbak,      // Aquila
            WorldId.GomeC,        // Augmenta
            WorldId.Kothar,       // Beidan (sole planet; no gate in original)
            WorldId.Valadon,      // Buntta
            WorldId.Dis,          // Magnetar
            WorldId.Decimus,      // Pan
            WorldId.Festus,       // Pescal Inartu
            WorldId.Kumppa,       // Prospero
            WorldId.Kappa,        // Union
            WorldId.Lopat,        // Vulpes
            WorldId.Thynome,      // Wolf-Reiser
            WorldId.MakkeSIk,     // K'ontrr
            WorldId.BorMOkk,      // Me'enkk
            WorldId.UkkaNIma,     // Ni'mrrod
            WorldId.KkitSUkk,     // Oom'bak
            WorldId.SInokk,       // S'kolptorr
            WorldId.TRryTRry,     // V'ikka
            WorldId.OMuarkk,      // Wah'norr
            WorldId.PArrenkk,     // Y'mirr (first member; no gate in original)
            WorldId.Nehma,        // Behen
            WorldId.Katashan,     // Pareah
            WorldId.Genoh,        // Nesla
            WorldId.Nehbru,       // Suteo
            WorldId.Ehna,         // Weymire
            WorldId.KallstaOmba,  // Eanya
            WorldId.VarLupra,     // Ginoya
            WorldId.DeuterIV,     // Mido (first member; no gate in original)
            WorldId.PsaLeri,      // Talidor
            WorldId.VarDestro,    // Loma
            WorldId.Merxde,       // Alda (first member; no gate in original)
            WorldId.Valkyrie,     // Her Jaza (first member; no gate in original)
            WorldId.Kaamo,        // Shima
            WorldId.Nosdron,      // Skavac (first member; no gate in original)
            WorldId.Bervegor,     // Skor Terpa (sole planet; no gate in original)
        };

        public static WorldId GateWorldForSystem(int systemIndex)
        {
            return systemIndex >= 0 && systemIndex < GateWorlds.Length
                ? GateWorlds[systemIndex] : (WorldId)(-1);
        }

        public static bool HasJumpGate(WorldId world)
        {
            for (int i = 0; i < GateWorlds.Length; i++)
            {
                if (GateWorlds[i] == world)
                {
                    return true;
                }
            }
            return false;
        }

        public static DuneData.PlanetInfo For(WorldId world)
        {
            return Planets[WorldData.Gof2Index(world)];
        }

        public static string FactionFor(WorldId world)
        {
            for (int i = 0; i < Systems.Length; i++)
            {
                for (int j = 0; j < Systems[i].Members.Length; j++)
                {
                    if (Systems[i].Members[j] == world)
                    {
                        return Systems[i].Faction;
                    }
                }
            }
            return "Other";
        }

        // Build #403 / v395 (Jesse: every GoF2 planet has the
        // correct space station — outside mesh AND inside
        // hangar, per the original game). The original station
        // TYPE by planet, from the wiki Systems (GOF2) faction
        // table: Terran Federation stations are Terran-type,
        // Vossk Empire Vossk-type, Nivelian Republic
        // Nivelian-type, Mido Confederation Midorian-type.
        // Loma is officially Midorian but pirate-run in GoF2 —
        // its three stations are Midorian stations under
        // pirate control (the undockable pirate OUTPOSTS are
        // separate structures near Nivelian stations), so
        // Var Destro / Quineros / Sao Perula keep the
        // Midorian mesh + hangar; the pirate tribute rule on
        // them (NpcSpawner.IsPirateTributeWorld) is unchanged.
        // Same for Var Lupra / Var Hastra (Midorian stations;
        // Var Hastra is explicitly a Midorian tech-2 station).
        // "Other" systems: Valkyrie Station (Alice's station,
        // Her Jaza) and the tech-0 outposts of Alda / Her Jaza
        // / Skor Terpa take the Terran type (no original mesh
        // staged — closest faction, flagged in NOTES);
        // Skavac's outposts take Midorian (the Mido Mining
        // Plant is at Coromesk in the Supernova storyline).
        // Shima/Kaamo is not a GoF2Data world: the Kaamo Club
        // mesh/interior are never used for any planet here.
        public enum StationKind { Terran, Vossk, Nivelian, Midorian }

        public static StationKind StationKindFor(WorldId world)
        {
            if (world == WorldId.Nosdron || world == WorldId.Coromesk)
            {
                return StationKind.Midorian;
            }
            string faction = FactionFor(world);
            if (faction.StartsWith("Vossk")) return StationKind.Vossk;
            if (faction.StartsWith("Nivelian")) return StationKind.Nivelian;
            if (faction.StartsWith("Mido")) return StationKind.Midorian;
            return StationKind.Terran;
        }

        // Wiki table tech 0 = planet has NO space station in
        // GoF2 (Merxde, Selbah, Scion, Nosdron, Coromesk,
        // Bervegor). Groundfire keeps a dockable hangar on
        // every world (Jesse's every-world rule), named
        // "<Planet> Outpost" above so it never claims to be
        // the original station that does not exist.
        public static bool HasOriginalStation(WorldId world)
        {
            return world != WorldId.Merxde && world != WorldId.Selbah
                && world != WorldId.Scion && world != WorldId.Nosdron
                && world != WorldId.Coromesk && world != WorldId.Bervegor;
        }

        // Ginoya is the Supernova system (the Ginoya star goes
        // supernova in the GoF2 Supernova add-on; Naneroh /
        // Valpatro / Luur stations are destroyed in that
        // storyline, Var Lupra + Tadram survive). Jesse:
        // Ginoya space BACKGROUND like Supernova — backdrop /
        // nebula colours only (SpaceEnvironment palette),
        // planets and stations unchanged.
        public static bool IsGinoyaWorld(WorldId world)
        {
            return world == WorldId.Naneroh || world == WorldId.Valpatro
                || world == WorldId.Luur || world == WorldId.VarLupra
                || world == WorldId.Tadram;
        }

        // Same-system sibling planets (physical gate rings are
        // built to the pre-existing 52 worlds plus siblings —
        // see SpaceEnvironment.BuildDune).
        public static bool IsSibling(WorldId a, WorldId b)
        {
            if (a == b)
            {
                return false;
            }
            for (int i = 0; i < Systems.Length; i++)
            {
                bool hasA = false, hasB = false;
                for (int j = 0; j < Systems[i].Members.Length; j++)
                {
                    if (Systems[i].Members[j] == a) hasA = true;
                    if (Systems[i].Members[j] == b) hasB = true;
                }
                if (hasA && hasB)
                {
                    return true;
                }
            }
            return false;
        }
        // v665 (Jesse): audit — all 34 Gof2Data systems
        // (base game + Valkyrie + Supernova) must be
        // present. Logs an error naming any missing
        // system; returns the missing count.
        private static readonly string[] CanonicalSystems =
        {
                "Aquila System",
                "Augmenta System",
                "Beidan System",
                "Buntta System",
                "Magnetar System",
                "Pan System",
                "Pescal Inartu System",
                "Prospero System",
                "Union System",
                "Vulpes System",
                "Wolf-Reiser System",
                "K'ontrr System",
                "Me'enkk System",
                "Ni'mrrod System",
                "Oom'bak System",
                "S'kolptorr System",
                "V'ikka System",
                "Wah'norr System",
                "Y'mirr System",
                "Behén System",
                "Paréah System",
                "Nesla System",
                "Suteo System",
                "Weymire System",
                "Eanya System",
                "Ginoya System",
                "Mido System",
                "Talidor System",
                "Loma System",
                "Alda System",
                "Her Jaza System",
                "Shima System",
                "Skavac System",
                "Skor Terpa System",
        };

        public static int AuditCanonicalSystems()
        {
            int missing = 0;
            for (int i = 0; i < CanonicalSystems.Length; i++)
            {
                bool found = false;
                for (int j = 0; j < Systems.Length; j++)
                {
                    if (Systems[j].Name == CanonicalSystems[i]
                        && Systems[j].Members.Length > 0)
                    {
                        found = true;
                        break;
                    }
                }
                if (!found)
                {
                    missing++;
                    Debug.LogError("[Gof2Data] MISSING SYSTEM: "
                        + CanonicalSystems[i]);
                }
            }
            if (missing == 0)
            {
                Debug.Log("[Gof2Data] system audit OK: all "
                    + CanonicalSystems.Length
                    + " systems present.");
            }
            return missing;
        }

    }
}

using System;

namespace Groundfire
{
    /// <summary>
    /// GoF2 lounge-agent name pools (2026-12-08, build #261 — hangar
    /// lounges, Jesse). Names from the GoF2 FHD OBB (agents.bin +
    /// names_*.bin), parsed by build261/parse_lounge_names.py into
    /// LOUNGE_NAMES.json. Counts are the actual file counts (see the
    /// JSON notes for the mismatches vs BUILD261_NOTES.md §3.1).
    /// Generated — do not hand-edit; re-run gen_lounge_names_file.py.
    /// </summary>
    public static class LoungeNames
    {
        // Named agents (agents.bin, 27 records, in file order).
        public static readonly string[] NamedAgents = new string[]
        {
            "Geryan Zhamoum", "Tulant Kheont", "Leskar", "Per Magnusson",
            "Pete \"Big P\" Bizon", "Obb Porff", "Mykkba Numkk", "Fabio Neroni",
            "Tennox Ykkt", "Alan P. Tahoe", "Dr. Muktin Kobus", "Gunant Breh",
            "Ylook Pykku", "Dyloon Jakoon", "Cyphron", "In'shkkt Typpt",
            "Samuel Ballam", "John Bowens", "Miguel Parham", "Okk Lyrrt",
            "Tebar Ceroon", "Jelka Lithgow", "Nemor Kalant", "Tedanor",
            "Longwei Zhou", "Jakk Zoboon", "Umnar Zoboon"
        };

        public static readonly string[] BobolianFirst = new string[]
        {
            "Kitba", "Umar", "Gehar", "Gifba",
            "Kemar", "Uktar", "Sintrar", "Miser",
            "Enatar", "Toron", "Jokan", "Sebar",
            "Martar", "Hasan", "Matharn"
        };

        public static readonly string[] BobolianSurnames = new string[]
        {
            "Mahoon", "Kytoon", "Notuon", "Leroon",
            "Poroon", "Ektoon", "Ceroon", "Xetoon",
            "Kytoon", "Dygoon", "Woelproon", "Pletoon",
            "Brytoon", "Kristoon", "Ebloon"
        };

        public static readonly string[] GreyFirst = new string[]
        {
            "Khimor", "Oror", "Reteor", "Netor",
            "Vetador", "Waquor", "Beor", "Ykeor",
            "Amaror", "Ketenor", "Reptor", "Hydor",
            "Jindur", "Pewtor", "Zhibor", "Sytor",
            "Estyor", "Detor", "Ulor", "Tenator",
            "Mennor", "Xexor", "Syllor", "Pontor",
            "Garor", "Nenkor", "Aspor", "Yror"
        };

        public static readonly string[] MultipodFirst = new string[]
        {
            "Zysst", "Ymmt", "Gyyr", "Quoon",
            "Myrp", "Lyggt", "Orp", "Yhk Ak",
            "Okk", "Trot", "Ataar", "Hvak",
            "Wytt", "Kerr"
        };

        public static readonly string[] MultipodSurnames = new string[]
        {
            "Rond", "Tssum", "Ygt", "Essk",
            "Hyt", "Myfft", "Effk", "Myrt",
            "Tyyrt", "Ott", "Fyyt", "Kokkt",
            "Pyrr", "Mykkt"
        };

        public static readonly string[] NivelianFirst = new string[]
        {
            "Chughtai", "Ganfor", "Borsul", "Garnant",
            "Ayshh", "Keor", "Mashoum", "Sheimam",
            "Meto", "Misho", "Kamom", "Kinta",
            "Sheol"
        };

        public static readonly string[] NivelianSurnames = new string[]
        {
            "Theor", "Orquat", "Reoq", "Katoum",
            "Meton", "Tuquo", "Kisk", "Korrt",
            "Femt", "Ethor", "Redal", "Peroda",
            "Morka"
        };

        public static readonly string[] TerranMaleFirst = new string[]
        {
            "Jake", "Trevor", "Brant", "Bruce",
            "Cody", "York", "Konrad", "Nguyen",
            "Mikos", "Spike", "Max", "Stu",
            "Sahir", "Kedar", "Leon", "Eugene"
        };

        public static readonly string[] TerranFemaleFirst = new string[]
        {
            "Alyx", "Annika", "Kathy", "Leah",
            "Stacy", "Aimee", "Claire", "Sue",
            "Alima", "Ghadah", "Aurore", "Anita",
            "Coco", "Nicole", "Jane", "Heidi"
        };

        public static readonly string[] TerranSurnames = new string[]
        {
            "Hamilton", "Adlam", "Copley", "Lawrence",
            "Shephard", "York", "Faber", "Huong",
            "Dirakis", "Harrison", "Koenig", "Hollister",
            "Barad", "Ashad", "Dubois", "Benoit"
        };

        public static readonly string[] VosskFirst = new string[]
        {
            "Vomt", "Inakk", "Ukkat", "Mekant",
            "Ekval", "Nimmk", "Nimak", "Essk",
            "Friik", "Unat", "Forrax", "Burkk",
            "Mokkb", "Ugun", "Merggo", "Zukk",
            "Zrret", "Efft"
        };

        public static readonly string[] VosskSurnames = new string[]
        {
            "Aykk", "Essant", "Ikkt", "Orskk",
            "Yrrk", "Garrt", "Urkka", "Mekkt",
            "Mykkt", "Lokk", "Yennot", "Gokkt",
            "Jint", "Tasst", "Uggut", "Engg",
            "Nekkt", "Kirr"
        };

        public static readonly string[] CyborgFirst = new string[]
        {
            "Bionidas", "Decerton", "Encipho", "Mikon H8",
            "Conetro", "Deludor", "Coza", "Scurren",
            "Rebanant", "Nemekana", "Desolaton", "Cylash",
            "Evictar", "Ferocio", "Hystema", "Fierox",
            "Estacious", "Konkor", "Deceivant", "Stifler",
            "Choker", "Stranglant", "Tormuction", "Squishar",
            "Slicer", "Crimpor", "Krushken"
        };

    }
}

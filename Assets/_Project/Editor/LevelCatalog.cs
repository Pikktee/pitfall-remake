namespace Pitfall.EditorTools
{
    /// <summary>
    /// Die 10 Level als Section-Verkettung – streng monoton steigend in Länge und
    /// Schwierigkeit (Fahrplan aus dem Design-Plan). Neue Mechanik wird stets zuerst
    /// isoliert/langsam eingeführt, bevor sie kombiniert/beschleunigt wird:
    /// L1 Laufen/Springen/Löcher/Skorpion/Schlange · L2 Baumstamm+Liane ·
    /// L3 Feuer + 1. Verzweigung + Extra-Leben · L4 Fledermaus (Dämmerung) ·
    /// L5 Teergrube + Extra-Leben · L6 Krokodil + 2 Verzweigungen · L7 Nacht +
    /// 4 Fledermäuse + bewachtes Extra-Leben · L8 dichte Rhythmus-Ketten ·
    /// L9 Fledermaus-Schwarm + Extra-Leben (Dämmerung) · L10 „Best of" + 2 Extra-Leben (Nacht).
    ///
    /// Extra-Leben (Vault) in L3, L5, L7, L9, L10 – selten = wertvoll.
    /// </summary>
    internal static class LevelCatalog
    {
        public static void Define(LevelBuilder b)
        {
            switch (b.Level)
            {
                case 1: Level1(b); break;
                case 2: Level2(b); break;
                case 3: Level3(b); break;
                case 4: Level4(b); break;
                case 5: Level5(b); break;
                case 6: Level6(b); break;
                case 7: Level7(b); break;
                case 8: Level8(b); break;
                case 9: Level9(b); break;
                default: Level10(b); break;
            }
        }

        // L1 ~60u – Grundlagen: Laufen, Springen, Löcher, Skorpion, Schlange.
        private static void Level1(LevelBuilder b)
        {
            b.Intro(12, 1);
            b.Patrol(14, 1, snake: true);
            b.GapHops(2, 3.0f);
            b.Patrol(10, 1);
            b.Final(12);
        }

        // L2 ~85u – neu: rollende Baumstämme + Lianen.
        private static void Level2(LevelBuilder b)
        {
            b.Intro(12, 1);
            b.Logs(16, 1, 4f);
            b.GapHops(3, 3.2f);
            b.Vines(7f, 1);
            b.Patrol(12, 2, snake: true);
            b.Final(12);
        }

        // L3 ~108u – neu: Feuer, erste Verzweigung, erstes Extra-Leben (leicht bewacht).
        private static void Level3(LevelBuilder b)
        {
            b.Intro(12, 1);
            b.Rhythm(2, 1.0f, 1.6f);
            b.Logs(14, 1, 4.2f);
            b.GapHops(2, 3.2f);
            b.Branch(8f, 2);
            b.Vault(2, guardBats: 0, guardScorpion: false);
            b.Patrol(12, 2, snake: true);
            b.Final(14);
        }

        // L4 ~135u – neu: Fledermaus (isoliert, langsam), Dämmerung.
        private static void Level4(LevelBuilder b)
        {
            b.Intro(12, 1);
            b.Flyers(22, 1, batSpeed: 3f, batAmp: 1.2f, batFreq: 3.8f, gaps: 1);
            b.Rhythm(2, 1.0f, 1.5f);
            b.Logs(16, 2, 4.5f);
            b.Branch(8f, 2);
            b.Vines(8f, 2);
            b.GapHops(3, 3.4f);
            b.Patrol(14, 2, snake: true);
            b.Final(14);
        }

        // L5 ~160u – neu: Teergrube; zweites Extra-Leben (bewacht).
        private static void Level5(LevelBuilder b)
        {
            b.Intro(12, 1);
            b.TarCroc(1.0f, 1.4f);
            b.Rhythm(2, 1.0f, 1.4f);
            b.Logs(18, 2, 4.8f);
            b.OverUnder(24, bonusTreasures: 2);   // langer Ober-/Untergrund-Abschnitt (unterirdisch)
            b.Flyers(20, 2, batSpeed: 3.5f, batAmp: 1.4f, batFreq: 4.2f, gaps: 2);
            b.Vault(3, guardBats: 1, guardScorpion: false);
            b.GapHops(3, 3.5f);
            b.Patrol(14, 2, snake: true);
            b.Final(14);
        }

        // L6 ~185u – neu: Krokodil betont, 2 Verzweigungen, 2 Fledermäuse.
        private static void Level6(LevelBuilder b)
        {
            b.Intro(12, 1);
            b.Patrol(12, 2, snake: true);
            b.Rhythm(3, 1.0f, 1.3f, includeCroc: true);
            b.TarCroc(1.0f, 1.3f);
            b.Branch(9f, 2);
            b.Logs(20, 2, 5f);
            b.Flyers(22, 2, batSpeed: 3.8f, batAmp: 1.5f, batFreq: 4.5f, gaps: 2);
            b.GapHops(3, 3.5f);
            b.Branch(10f, 3);
            b.Vines(9f, 2);
            b.Final(16);
        }

        // L7 ~215u – Nacht: 4 Fledermäuse, Doppel-Liane, bewachtes Extra-Leben.
        private static void Level7(LevelBuilder b)
        {
            b.Intro(12, 1);
            b.Flyers(24, 4, batSpeed: 4f, batAmp: 1.5f, batFreq: 5f, gaps: 3);
            b.Rhythm(3, 1.0f, 1.2f, includeCroc: true);
            b.Branch(10f, 3);
            b.TarCroc(1.0f, 1.2f);
            b.Vines(10f, 3);
            b.Logs(20, 3, 5.2f);
            b.GapHops(4, 3.5f);
            b.Vault(3, guardBats: 2, guardScorpion: true);
            b.Branch(9f, 2);
            b.Patrol(14, 2, snake: true);
            b.Final(16);
        }

        // L8 ~250u – dichte Rhythmus-Ketten (Feuer + Krokodil verschachtelt).
        private static void Level8(LevelBuilder b)
        {
            b.Intro(12, 1);
            b.Rhythm(4, 1.0f, 1.1f, includeCroc: true);
            b.Logs(22, 3, 5.5f);
            b.Branch(10f, 3);
            b.Flyers(24, 3, batSpeed: 4f, batAmp: 1.6f, batFreq: 5f, gaps: 3);
            b.TarCroc(1.0f, 1.1f);
            b.GapHops(4, 3.6f);
            b.Vines(10f, 3);
            b.Rhythm(3, 1.0f, 1.1f, includeCroc: true);
            b.Logs(20, 3, 5.5f);
            b.OverUnder(28, bonusTreasures: 3);   // lange unterirdische Alternativroute
            b.Patrol(16, 3, snake: true);
            b.Final(16);
        }

        // L9 ~285u – Dämmerung: Fledermaus-Schwarm, Doppel-Lianen, bewachtes Extra-Leben.
        private static void Level9(LevelBuilder b)
        {
            b.Intro(12, 1);
            b.Flyers(28, 3, batSpeed: 4.3f, batAmp: 1.7f, batFreq: 5.5f, gaps: 3);
            b.Rhythm(4, 1.0f, 1.1f, includeCroc: true);
            b.Branch(10f, 3);
            b.TarCroc(1.0f, 1.1f);
            b.Vines(10f, 3);
            b.Logs(24, 3, 5.8f);
            b.Branch(10f, 3);
            b.GapHops(4, 3.6f);
            b.Vault(3, guardBats: 3, guardScorpion: true);
            b.Flyers(24, 3, batSpeed: 4.5f, batAmp: 1.7f, batFreq: 6f, gaps: 3);
            b.Patrol(16, 3, snake: true);
            b.Final(16);
        }

        // L10 ~320u – Nacht, „Best of": alle Archetypen, härteste Takte, 2 Extra-Leben.
        private static void Level10(LevelBuilder b)
        {
            b.Intro(12, 1);
            b.Rhythm(4, 1.0f, 1.0f, includeCroc: true);
            b.Vault(3, guardBats: 2, guardScorpion: true); // sichtbarer Tresor
            b.Logs(24, 3, 6f);
            b.Branch(10f, 3);
            b.Flyers(28, 4, batSpeed: 5f, batAmp: 1.8f, batFreq: 6.3f, gaps: 4);
            b.TarCroc(1.0f, 1.0f);
            b.Vines(10f, 3);
            b.GapHops(5, 3.6f);
            b.OverUnder(32, bonusTreasures: 3);   // große unterirdische Alternativroute
            b.Rhythm(4, 1.0f, 1.0f, includeCroc: true);
            b.Logs(22, 3, 6f);
            b.Vault(4, guardBats: 3, guardScorpion: true); // zweiter, härterer Tresor
            b.Patrol(18, 3, snake: true);
            b.Final(18);
        }
    }
}

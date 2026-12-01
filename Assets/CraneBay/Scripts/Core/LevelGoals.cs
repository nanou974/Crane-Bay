// -----------------------------------------------------------------------------
// Crane Bay - Objectifs des niveaux (lancés depuis l'écran d'accueil).
//
// Niveau normal : « Navires à l'heure ». Un ou plusieurs cargos arrivent l'un
// après l'autre ; chacun a une heure de départ (compte à rebours dès qu'il est
// à quai) et doit être entièrement déchargé avant. Un navire qui part encore
// chargé = niveau raté, on le rejoue. Étoiles selon le temps utilisé.
//
// Tous les 10 niveaux (10, 20, 30) : mission spéciale « Cadence ». Atteindre
// N conteneurs posés en une minute avant la fin du temps imparti. Étoiles
// selon la vitesse à laquelle on atteint la cadence demandée.
// Sans dépendance Unity (testable hors moteur).
// -----------------------------------------------------------------------------
using System;

namespace CraneBay.Core
{
    public static class LevelGoals
    {
        // --- Missions spéciales ------------------------------------------------
        public const int MissionEvery = 10;

        public static bool IsMission(int level) => level >= MissionEvery && level % MissionEvery == 0;

        /// <summary>Cadence demandée (conteneurs posés en une minute) : 8, 11, 14…</summary>
        public static int MissionTarget(int level) => 8 + 3 * (Math.Max(MissionEvery, level) / MissionEvery - 1);

        /// <summary>Temps imparti pour atteindre la cadence.</summary>
        public const double MissionSeconds = 180;

        /// <summary>Conteneurs posés dans le parc au début d'une mission (de quoi travailler tout de suite).</summary>
        public const int MissionYardStart = 10;

        /// <summary>Étoiles d'une mission réussie selon le temps mis (la cadence se mesure sur une minute).</summary>
        public static int MissionStars(double elapsed) => elapsed <= 80 ? 3 : elapsed <= 120 ? 2 : 1;

        // --- Navires à l'heure -------------------------------------------------
        /// <summary>Navires à décharger dans le niveau : 1 (niv. 1 à 6), 2 (7 à 12), puis 3.</summary>
        public static int ShipsFor(int level) => Math.Min(3, 1 + (Math.Max(1, level) - 1) / 6);

        /// <summary>Temps accordé par conteneur : 10 s au niveau 1, puis de moins en moins (5 s minimum).</summary>
        public static double SecondsPerContainer(int level) => Math.Max(5.0, 10.0 - 0.2 * (Math.Max(1, level) - 1));

        /// <summary>Marge fixe (accostage, premier geste).</summary>
        public const double DeadlineMargin = 20;

        /// <summary>Temps accordé pour décharger un navire de "cargo" conteneurs.</summary>
        public static double DeadlineFor(int cargo, int level) =>
            Math.Round(DeadlineMargin + cargo * SecondsPerContainer(level));

        /// <summary>Attente entre deux navires d'un même niveau (un tiers de l'attente normale).</summary>
        public static double NextShipDelay(int shipUpgradeLevel) => GameRules.ShipInterval(shipUpgradeLevel) / 3.0;

        /// <summary>Étoiles selon la part du temps accordé réellement utilisée.</summary>
        public static int ShipStars(double used, double allowed)
        {
            if (allowed <= 0) return 1;
            double r = used / allowed;
            return r <= 0.5 ? 3 : r <= 0.75 ? 2 : 1;
        }

        /// <summary>Texte de l'objectif (carte du niveau sur l'accueil).</summary>
        public static string Describe(int level)
        {
            if (IsMission(level))
                return "Mission spéciale : atteindre " + MissionTarget(level) + " conteneurs à la minute en moins de "
                       + ChestLogic.Format(MissionSeconds) + ".";
            int n = ShipsFor(level);
            return n == 1
                ? "Navire à l'heure : déchargez le cargo avant son départ."
                : "Navires à l'heure : déchargez les " + n + " cargos avant leur départ.";
        }

        /// <summary>Comment obtenir 3 étoiles (affiché sous l'objectif).</summary>
        public static string StarHint(int level) => IsMission(level)
            ? "3 étoiles : cadence atteinte en moins de 1:20"
            : "3 étoiles : utiliser moins de la moitié du temps";
    }
}

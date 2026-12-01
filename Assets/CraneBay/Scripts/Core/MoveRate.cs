// -----------------------------------------------------------------------------
// Crane Bay - Cadence : conteneurs déplacés à la minute.
// On garde l'heure de chaque conteneur posé (parc ou véhicule) et on compte ceux
// des 60 dernières secondes : c'est le score « / min » affiché en haut à gauche.
// Le meilleur score est sauvegardé (SaveData.bestPerMinute) : c'est l'objectif.
// Un nouveau record est annoncé une seule fois, quand la cadence redescend
// sous ce record (on annonce ainsi la valeur finale, pas chaque +1).
// Sans dépendance Unity (testable hors moteur).
// -----------------------------------------------------------------------------
using System.Collections.Generic;

namespace CraneBay.Core
{
    public class MoveRate
    {
        public const double WindowSeconds = 60;

        readonly Queue<double> moves = new Queue<double>();
        int bestAtStart;      // record avant la série en cours (0 = pas de record à battre)
        bool beating;         // la série en cours a battu l'ancien record

        /// <summary>Record sauvegardé (conteneurs en une minute).</summary>
        public int Best { get; private set; }

        public MoveRate(int best)
        {
            Best = best < 0 ? 0 : best;
            bestAtStart = Best;
        }

        /// <summary>Un conteneur vient d'être posé. Renvoie la cadence actuelle.</summary>
        public int Add(double now)
        {
            moves.Enqueue(now);
            int n = Current(now);
            if (n > Best)
            {
                Best = n;
                if (bestAtStart > 0) beating = true;
            }
            return n;
        }

        /// <summary>Conteneurs posés pendant la dernière minute.</summary>
        public int Current(double now)
        {
            while (moves.Count > 0 && moves.Peek() <= now - WindowSeconds) moves.Dequeue();
            return moves.Count;
        }

        /// <summary>La cadence actuelle égale le record (affichage doré).</summary>
        public bool AtRecord(double now) => Best > 0 && Current(now) >= Best;

        /// <summary>
        /// À appeler régulièrement. Renvoie le nouveau record une fois la série
        /// terminée (cadence retombée sous le record), sinon 0.
        /// </summary>
        public int PollRecord(double now)
        {
            if (Current(now) >= Best) return 0;
            int announced = beating ? Best : 0;
            beating = false;
            bestAtStart = Best;
            return announced;
        }

        /// <summary>Pause : décale les heures pour que la minute ne s'écoule pas.</summary>
        public void Shift(double seconds)
        {
            if (seconds <= 0 || moves.Count == 0) return;
            var copy = moves.ToArray();
            moves.Clear();
            foreach (var t in copy) moves.Enqueue(t + seconds);
        }
    }
}

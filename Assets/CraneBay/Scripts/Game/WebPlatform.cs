// -----------------------------------------------------------------------------
// Crane Bay - Différences de la version web (WebGL, jouable dans Safari sur
// iPhone et installable sur l'écran d'accueil).
//  - Pas de fil d'exécution séparé dans un navigateur : les calculs lourds
//    (musique, mini-jeu) sont faits directement sur le fil principal.
//  - La sauvegarde passe par PlayerPrefs (stockage IndexedDB du navigateur).
//  - Pas de vérification de mise à jour : la page charge toujours la dernière
//    version publiée.
// Test à l'exécution (et non #if) pour que tout le code reste compilé et
// vérifié quelle que soit la plateforme visée.
// -----------------------------------------------------------------------------
using System;
using System.Threading;
using UnityEngine;

namespace CraneBay.Game
{
    public static class WebPlatform
    {
        /// <summary>Vrai dans la version web (navigateur).</summary>
        public static bool IsWeb => Application.platform == RuntimePlatform.WebGLPlayer;

        /// <summary>
        /// Lance "work" sur un fil séparé, ou tout de suite sur le fil principal
        /// dans un navigateur (WebGL ne gère pas System.Threading).
        /// </summary>
        public static void RunInBackground(Action work, string name)
        {
            if (IsWeb) { work(); return; }
            var t = new Thread(() => work()) { IsBackground = true, Name = name };
            t.Start();
        }
    }
}

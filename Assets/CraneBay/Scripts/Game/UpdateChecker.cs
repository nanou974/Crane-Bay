// -----------------------------------------------------------------------------
// Crane Bay - Vérification de mise à jour.
// Interroge l'API publique des releases GitHub (préversions comprises). Si une
// version plus récente que Application.version existe, la fenêtre « Nouvelle
// version » s'affiche (dès que l'aide, le mini-jeu ou la pause sont fermés).
// La vérification a lieu au lancement ET quand le jeu revient au premier plan
// (au plus une fois toutes les 15 min) : Android garde souvent le jeu en mémoire,
// et le rouvrir depuis l'écran d'accueil ne le relance pas.
// Hors ligne, en cas d'erreur, dans l'éditeur ou dans la version web (la page
// charge toujours la dernière version publiée) : rien ne se passe.
// -----------------------------------------------------------------------------
using System.Collections;
using CraneBay.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace CraneBay.Game
{
    public class UpdateChecker : MonoBehaviour
    {
        const int TimeoutSeconds = 10;
        GameManager game;
        bool checking;
        double lastCheck = -1;   // Time.realtimeSinceStartup de la dernière vérification
        string offered;          // version déjà proposée pendant cette session (pas de rappel en boucle)

        public void Init(GameManager gm)
        {
            game = gm;
            if (Application.isEditor) return; // la version de l'éditeur n'est pas celle d'un APK publié
            if (WebPlatform.IsWeb) { game = null; return; } // pas d'APK à proposer dans un navigateur
            StartCheck(3f);
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused) OnForeground();
        }

        void OnApplicationFocus(bool focus)
        {
            if (focus) OnForeground();
        }

        void OnForeground()
        {
            if (game == null || Application.isEditor || checking) return;
            if (!UpdateRules.ShouldRecheck(lastCheck, Time.realtimeSinceStartup)) return;
            StartCheck(1f);
        }

        void StartCheck(float delay)
        {
            checking = true;
            lastCheck = Time.realtimeSinceStartup;
            StartCoroutine(Check(delay));
        }

        IEnumerator Check(float delay)
        {
            try
            {
                // Laisse le jeu démarrer (ou reprendre) tranquillement avant d'aller sur le réseau.
                yield return new WaitForSecondsRealtime(delay);
                if (Application.internetReachability == NetworkReachability.NotReachable)
                {
                    Debug.Log("[CraneBay] Mise à jour : pas de réseau");
                    yield break;
                }

                ReleaseInfo newer = null;
                using (var req = UnityWebRequest.Get(UpdateRules.ApiUrl))
                {
                    req.timeout = TimeoutSeconds;
                    req.SetRequestHeader("Accept", "application/vnd.github+json");
                    // L'API GitHub refuse les requêtes sans User-Agent.
                    req.SetRequestHeader("User-Agent", "CraneBay/" + Application.version);
                    yield return req.SendWebRequest();
                    if (req.result != UnityWebRequest.Result.Success)
                    {
                        Debug.LogWarning("[CraneBay] Mise à jour : requête en échec (" + req.responseCode + ") " + req.error);
                        yield break;
                    }
                    try
                    {
                        var list = JsonUtility.FromJson<ReleaseList>("{\"items\":" + req.downloadHandler.text + "}");
                        if (list != null && list.items != null) newer = UpdateRules.NewerThan(list.items, Application.version);
                        Debug.Log("[CraneBay] Mise à jour : version installée " + Application.version + ", "
                                  + (list != null && list.items != null ? list.items.Length : 0) + " releases lues, "
                                  + (newer != null ? "nouvelle version " + newer.Version : "à jour"));
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogWarning("[CraneBay] Lecture des releases impossible : " + e.Message);
                    }
                }
                if (newer == null || newer.Version == offered) yield break;

                // Attend que le joueur ne soit pas occupé (aide, mini-jeu, pause).
                while (game != null && !game.CanShowUpdate) yield return new WaitForSecondsRealtime(1f);
                if (game != null)
                {
                    offered = newer.Version;
                    game.OpenUpdate(newer);
                }
            }
            finally
            {
                checking = false;
            }
        }
    }
}

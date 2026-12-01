// -----------------------------------------------------------------------------
// Crane Bay - Écran d'accueil.
//
// On y arrive au lancement et après chaque niveau (réussi ou raté) ; le port
// est en pause tant qu'il est affiché. De haut en bas :
//  - argent, total d'étoiles, bouton Son ;
//  - au centre, la carte du niveau en cours : objectif, meilleures étoiles,
//    gros bouton « Jouer » (ou « Continuer » si le niveau est déjà lancé) ;
//  - une rangée : les deux coffres, Détente, Contrats & records, Aide ;
//  - en bas, les améliorations.
// L'écran de jeu ne garde que l'argent, la cadence, l'objectif, « À venir » et Pause.
// -----------------------------------------------------------------------------
using System.Collections.Generic;
using CraneBay.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CraneBay.Game
{
    public partial class Hud
    {
        static readonly Color HomeBack = new Color(0.07f, 0.12f, 0.2f, 1f);
        static readonly Color HomeCard = new Color(0.14f, 0.2f, 0.31f, 1f);
        static readonly Color StarOff = new Color(0.3f, 0.32f, 0.38f, 1f);

        GameObject homeRoot;
        RectTransform homeRow;
        Text homeMoney, homeStars, homeLevel, homeTheme, homeGoal, homeHint, homePlayText, homeBadge;
        Image homePlayImage;
        Button homePlayButton, homeHelpButton;
        readonly List<Image[]> homeLevelStars = new List<Image[]>();
        RectTransform homeStarIcon;

        public bool HomeOpen => homeRoot != null && homeRoot.activeSelf;

        const float HomeTileW = 186f, HomeTileH = 210f, HomeTileGap = 12f;

        /// <summary>Position x de la tuile n° i (sur 5) dans la rangée de l'accueil.</summary>
        static float HomeTileX(int i) => (i - 2) * (HomeTileW + HomeTileGap);

        void BuildHome()
        {
            homeRoot = new GameObject("Accueil", typeof(RectTransform));
            var root = (RectTransform)homeRoot.transform;
            root.SetParent(safeRoot, false);
            Stretch(root);
            // Fond opaque : il cache le port et bloque les touches derrière.
            var back = AddImage(root.gameObject, SpriteFactory.UiRounded, HomeBack);
            back.type = Image.Type.Simple;

            // --- En-tête : argent, étoiles, son ---------------------------------
            homeMoney = AddText(root, "Argent", "0 $", 64, Palette.UiGold, TextAnchor.MiddleLeft,
                new Vector2(0, 1), new Vector2(30, -30), new Vector2(360, 90));
            SingleLine(homeMoney, 30);

            homeStarIcon = MakeStar(root, new Vector2(0.5f, 1), new Vector2(-70, -76), 70, out var starParts);
            foreach (var p in starParts) p.color = Palette.UiGold;
            homeStars = AddText(root, "Etoiles", "0", 72, Palette.UiGold, TextAnchor.MiddleLeft,
                new Vector2(0.5f, 1), new Vector2(100, -30), new Vector2(240, 96));
            SingleLine(homeStars, 36);

            var sound = soundButton = MakeButton(root, "Son", new Vector2(1, 1), new Vector2(-24, -30), new Vector2(150, 90), Palette.UiButton, out _);
            soundText = AddText((RectTransform)sound.transform, "Texte", "Son", 26, Palette.UiText, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150, 90), true);
            sound.onClick.AddListener(() => { game.ToggleSound(); RefreshSound(); });
            RefreshSound();

            // --- Carte du niveau en cours ----------------------------------------
            var card = NewRect("CarteNiveau", root);
            SetRect(card, new Vector2(0.5f, 1), new Vector2(0, -160), new Vector2(980, 660), true);
            AddImage(card.gameObject, SpriteFactory.UiRounded, HomeCard).raycastTarget = false;
            var cardOutline = card.gameObject.AddComponent<Outline>();
            cardOutline.effectColor = new Color(1f, 0.82f, 0.25f, 0.6f);
            cardOutline.effectDistance = new Vector2(4, -4);

            homeBadge = AddText(card, "Badge", "", 32, new Color(1f, 0.55f, 0.2f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(900, 44), true);
            homeLevel = AddText(card, "Niveau", "NIVEAU 1", 110, Palette.UiGold, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1), new Vector2(0, -62), new Vector2(940, 130), true);
            homeLevel.GetComponent<Outline>().effectDistance = new Vector2(4, -4);
            SingleLine(homeLevel, 60);
            homeTheme = AddText(card, "Decor", "", 30, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1), new Vector2(0, -192), new Vector2(900, 40), true);

            // Meilleures étoiles de ce niveau (grises tant qu'il n'est pas réussi).
            for (int i = 0; i < 3; i++)
            {
                MakeStar(card, new Vector2(0.5f, 1), new Vector2((i - 1) * 96f, -270), 64, out var parts);
                homeLevelStars.Add(parts);
            }

            homeGoal = AddText(card, "Objectif", "", 38, Palette.UiText, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1), new Vector2(0, -320), new Vector2(900, 110), true);
            homeHint = AddText(card, "Astuce", "", 28, new Color(1, 1, 1, 0.65f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1), new Vector2(0, -432), new Vector2(900, 40), true);

            homePlayButton = MakeButton(card, "Jouer", new Vector2(0.5f, 0), new Vector2(0, 36), new Vector2(560, 150), Palette.UiGreen, out homePlayImage, pivotBottom: true);
            var playOutline = homePlayImage.gameObject.AddComponent<Outline>();
            playOutline.effectColor = Color.white;
            playOutline.effectDistance = new Vector2(4, -4);
            homePlayText = AddText((RectTransform)homePlayButton.transform, "Texte", "JOUER", 64, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540, 150), true);
            SingleLine(homePlayText, 32);
            homePlayButton.onClick.AddListener(() => game.Play());

            // --- Rangée : coffres, Détente, Contrats & records, Aide ---------------
            homeRow = NewRect("Rangee", root);
            SetRect(homeRow, new Vector2(0.5f, 1), new Vector2(0, -850), new Vector2(5 * HomeTileW + 4 * HomeTileGap, HomeTileH), true);

            chests[(int)ChestKind.Quotidien] = BuildChest(homeRow, "Coffre\ndu jour", new Vector2(HomeTileX(0), 0), ChestKind.Quotidien);
            chests[(int)ChestKind.VingtMinutes] = BuildChest(homeRow, "Coffre\n20 min", new Vector2(HomeTileX(1), 0), ChestKind.VingtMinutes);

            BuildRelaxButton(homeRow, new Vector2(HomeTileX(2), -(HomeTileH - RelaxSize) * 0.5f));

            var contracts = contractsButton = MakeButton(homeRow, "Contrats", new Vector2(0.5f, 1), new Vector2(HomeTileX(3), 0), new Vector2(HomeTileW, HomeTileH), Palette.UiButton, out _);
            ((RectTransform)contracts.transform).pivot = new Vector2(0.5f, 1);
            // Pictogramme : une feuille de contrat (cadre clair et trois lignes).
            var sheet = NewRect("Icone", (RectTransform)contracts.transform);
            SetRect(sheet, new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(70, 90), true);
            AddImage(sheet.gameObject, SpriteFactory.UiRounded, new Color(0.92f, 0.94f, 0.98f)).raycastTarget = false;
            for (int l = 0; l < 3; l++)
            {
                var line = NewRect("Ligne" + l, sheet);
                SetRect(line, new Vector2(0.5f, 1), new Vector2(0, -18 - l * 22), new Vector2(46, 9), true);
                AddImage(line.gameObject, SpriteFactory.UiRounded, l == 0 ? Palette.UiGreen : new Color(0.35f, 0.4f, 0.5f)).raycastTarget = false;
            }
            AddText((RectTransform)contracts.transform, "Texte", "Contrats\n& records", 28, Palette.UiText, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(HomeTileW - 8, 80), true);
            contracts.onClick.AddListener(TogglePanel);

            var help = homeHelpButton = MakeButton(homeRow, "Aide", new Vector2(0.5f, 1), new Vector2(HomeTileX(4), 0), new Vector2(HomeTileW, HomeTileH), Palette.UiButton, out _);
            ((RectTransform)help.transform).pivot = new Vector2(0.5f, 1);
            AddText((RectTransform)help.transform, "Icone", "?", 80, Palette.UiGold, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(HomeTileW, 100), true);
            AddText((RectTransform)help.transform, "Texte", "Aide", 30, Palette.UiText, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(HomeTileW - 8, 60), true);
            help.onClick.AddListener(() => game.OpenHelp());

            // --- En bas : les améliorations ----------------------------------------
            BuildBottomBar(root);

            homeRoot.SetActive(false);
        }

        /// <summary>Étoile dessinée avec deux carrés superposés (l'un tourné de 45°).</summary>
        static RectTransform MakeStar(RectTransform parent, Vector2 anchor, Vector2 pos, float size, out Image[] parts)
        {
            var star = NewRect("Etoile", parent);
            SetRect(star, anchor, pos, new Vector2(size, size), true);
            star.pivot = new Vector2(0.5f, 0.5f);
            parts = new Image[2];
            for (int k = 0; k < 2; k++)
            {
                var sq = NewRect("Branche" + k, star);
                SetRect(sq, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.74f, size * 0.74f), true);
                sq.pivot = new Vector2(0.5f, 0.5f);
                sq.localRotation = Quaternion.Euler(0, 0, k * 45f);
                parts[k] = AddImage(sq.gameObject, SpriteFactory.UiRounded, StarOff);
                parts[k].raycastTarget = false;
                var ol = parts[k].gameObject.AddComponent<Outline>();
                ol.effectColor = new Color(0.07f, 0.08f, 0.12f, 0.9f);
                ol.effectDistance = new Vector2(3, -3);
            }
            return star;
        }

        public void ShowHome()
        {
            ClosePanel();
            homeRoot.SetActive(true);
            homeRoot.transform.SetAsLastSibling();
            RefreshHome();
        }

        public void HideHome()
        {
            if (homeRoot != null) homeRoot.SetActive(false);
        }

        /// <summary>Textes de l'accueil (appelé avec Refresh, quelques fois par seconde).</summary>
        void RefreshHome()
        {
            if (!HomeOpen) return;
            var m = game.Model;
            int level = m.PlayerLevel;
            bool mission = LevelGoals.IsMission(level);
            homeStars.text = m.TotalStars.ToString();
            homeBadge.text = mission ? "MISSION SPÉCIALE" : "";
            homeLevel.text = "NIVEAU " + level;
            homeTheme.text = LevelRules.ThemeNames[(int)m.Theme];
            homeGoal.text = LevelGoals.Describe(level);
            homeHint.text = LevelGoals.StarHint(level);
            int best = m.StarsOf(level);
            for (int i = 0; i < homeLevelStars.Count; i++)
                foreach (var img in homeLevelStars[i]) img.color = i < best ? Palette.UiGold : StarOff;
            homePlayText.text = m.LevelStarted ? "CONTINUER" : best > 0 ? "REJOUER" : "JOUER";
            homePlayImage.color = mission ? new Color(1f, 0.55f, 0.15f) : Palette.UiGreen;
        }
    }
}

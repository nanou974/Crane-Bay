// Tests de la logique de Crane Bay, sans Unity.
// Lancer : dotnet run --project Tests/CoreTests
using System;
using System.Collections.Generic;
using CraneBay.Core;

static class Program
{
    static int failures, checks;

    static void Check(bool cond, string what)
    {
        checks++;
        if (!cond) { failures++; Console.WriteLine("ECHEC : " + what); }
    }

    static int Main()
    {
        StackRules();
        ChestTimers();
        UpgradeCosts();
        SanitizeSave();
        FullGameLoop();
        VehiclePatienceAndNoDeadlock();
        PlayerLevels();
        ShipsOnTime();
        SpecialMissions();
        NewStackingRules();
        ReefersAndBonus();
        UpcomingAndContracts();
        AmbienceThemesRecords();
        ArrivingVehicleTarget();
        Puzzle();
        Updates();
        Music();
        PauseAndIncome();
        StarsAndStreak();
        LevelCards();
        PaceScore();
        Console.WriteLine(failures == 0 ? $"OK : {checks} vérifications réussies" : $"{failures}/{checks} vérifications en échec");
        return failures == 0 ? 0 : 1;
    }

    static void StackRules()
    {
        var g = new StackGrid(2, 1, 3);
        Check(!g.CanPick(0), "pile vide : rien à saisir");
        Check(g.Place(0, new ContainerInfo(1, ContainerColor.Bleu)), "pose 1");
        Check(g.Place(0, new ContainerInfo(2, ContainerColor.Rouge)), "pose 2");
        Check(g.Place(0, new ContainerInfo(3, ContainerColor.Vert)), "pose 3");
        Check(!g.Place(0, new ContainerInfo(4, ContainerColor.Vert)), "hauteur max respectée");
        Check(g.Top(0).id == 3, "le dessus est le dernier posé");
        Check(g.BlockersAbove(0, ContainerColor.Bleu) == 2, "2 conteneurs bloquent le bleu");
        Check(g.Pick(0).id == 3 && g.Pick(0).id == 2, "on ne prend que par le dessus");
        Check(g.TotalCount() == 1, "comptage");
        Check(!g.IsValidSlot(5) && g.Pick(5) == null, "emplacement invalide");
    }

    static void ChestTimers()
    {
        double t0 = 1_700_000_000;
        Check(ChestLogic.IsReady(ChestKind.VingtMinutes, 0, t0), "jamais ouvert = prêt");
        Check(!ChestLogic.IsReady(ChestKind.VingtMinutes, t0, t0 + 60), "pas prêt après 1 min");
        Check(Math.Abs(ChestLogic.Remaining(ChestKind.VingtMinutes, t0, t0 + 60) - 1140) < 1e-6, "19 min restantes");
        // Jeu fermé pendant 3 heures : le coffre s'est régénéré hors ligne.
        Check(ChestLogic.IsReady(ChestKind.VingtMinutes, t0, t0 + 3 * 3600), "régénéré hors ligne");
        Check(!ChestLogic.IsReady(ChestKind.Quotidien, t0, t0 + 23 * 3600), "quotidien : pas avant 24 h");
        Check(ChestLogic.IsReady(ChestKind.Quotidien, t0, t0 + 24 * 3600), "quotidien : prêt après 24 h");
        // Horloge reculée d'un an : on n'attend jamais plus que la durée normale.
        Check(ChestLogic.Remaining(ChestKind.VingtMinutes, t0, t0 - 365 * 86400) <= 20 * 60, "horloge reculée bornée");
        Check(ChestLogic.Format(0) == "Prêt !" && ChestLogic.Format(65) == "1:05" && ChestLogic.Format(3 * 3600 + 120) == "3 h 02", "formatage");

        var rng = new Random(1);
        for (int i = 0; i < 200; i++)
        {
            var r = ChestLogic.Roll(ChestKind.VingtMinutes, 3, rng);
            Check(r.money > 0 || r.turboSeconds > 0, "un coffre contient toujours quelque chose");
        }
    }

    static void UpgradeCosts()
    {
        foreach (UpgradeType t in Enum.GetValues(typeof(UpgradeType)))
            for (int l = 0; l < GameRules.MaxLevelOf(t) - 1; l++)
                Check(GameRules.UpgradeCost(t, l + 1) > GameRules.UpgradeCost(t, l), $"coût croissant {t} {l}");
        foreach (UpgradeType t in Enum.GetValues(typeof(UpgradeType)))
            for (int pl = 1; pl < LevelRules.MaxLevel; pl++)
                Check(GameRules.UpgradeCost(t, 0, pl + 1) > GameRules.UpgradeCost(t, 0, pl), $"prix croissant avec le niveau joueur {t} {pl}");
        var mm = new PortModel(null, 1_700_000_000);
        int c1 = mm.NextUpgradeCost(UpgradeType.VitesseGrue);
        WinLevel(mm, 1_700_000_000, new Random(2));
        Check(mm.PlayerLevel == 2 && mm.NextUpgradeCost(UpgradeType.VitesseGrue) > c1, "le passage de niveau renchérit les améliorations");
        Check(GameRules.ShipInterval(5) < GameRules.ShipInterval(0), "attente navires réduite");
        Check(GameRules.VehicleInterval(5) < GameRules.VehicleInterval(0), "attente véhicules réduite");
        Check(GameRules.CraneSpeedMultiplier(5) > 1.9f, "grue plus rapide");
        Check(GameRules.Payout(ContainerColor.Dore, false) == 250 && GameRules.Payout(ContainerColor.Blanc, true) == 15, "paiements");
    }

    static void SanitizeSave()
    {
        double now = 1_700_000_000;
        var d = new SaveData { upgrades = new[] { 99 }, money = -5, yard = new StackGrid(2, 2, 2), ship = null, shipDocked = true, nextShipUnix = now + 1e9 };
        d.yard.Place(0, new ContainerInfo(42, ContainerColor.Rouge));
        d.Sanitize(now);
        Check(d.upgrades.Length == GameRules.UpgradeCount && d.upgrades[0] == GameRules.UpgradeMaxLevel, "niveaux réparés");
        Check(d.money == 0, "argent négatif corrigé");
        Check(d.yard.HasShape(GameRules.YardColumns, GameRules.YardRows, GameRules.YardMaxHeight) && d.yard.TotalCount() == 1, "parc redimensionné sans perte");
        Check(!d.shipDocked, "navire vide renvoyé");
        Check(d.nextContainerId > 42, "identifiants uniques");
        Check(d.nextShipUnix <= now + GameRules.ShipInterval(0), "attente navire bornée");
    }

    /// <summary>
    /// Critère de réussite : une partie complète, de l'arrivée du navire à
    /// l'achat d'une amélioration, en jouant comme un joueur (grue = Pick/Drop).
    /// </summary>
    static void FullGameLoop()
    {
        var rng = new Random(7);
        double now = 1_700_000_000;
        var m = new PortModel(null, now);
        m.StartLevel(now, rng);
        int ships = 0, deliveries = 0;
        bool bought = false;

        for (int step = 0; step < 20000 && !(bought && deliveries > 0); step++)
        {
            now += 0.5;
            if (m.UpdateShip(now, rng)) ships++;
            var v = m.UpdateVehicles(now, rng);
            if (v != null) m.MarkArrived(v, now); // l'animation d'arrivée est instantanée ici
            foreach (var veh in m.vehicles.ToArray())
                if (veh.state == VehicleState.Depart) m.RemoveVehicle(veh);

            // 1) Servir un véhicule si un conteneur demandé est accessible.
            bool acted = TryServe(m, now);
            // 2) Sinon décharger le navire vers le parc.
            if (!acted && m.Data.shipDocked)
            {
                for (int s = 0; s < m.Data.ship.SlotCount && !acted; s++)
                {
                    var from = new Location(LocationKind.Ship, s);
                    if (!m.CanPickFrom(from)) continue;
                    for (int y = 0; y < m.Data.yard.SlotCount && !acted; y++)
                    {
                        var to = new Location(LocationKind.Yard, y);
                        if (m.CanMove(from, to)) { Move(m, from, to, now); acted = true; }
                    }
                }
            }
            if (m.ShipNeedsDeparture) m.DepartShip(now);
            m.UpdateLevel(now);
            if (!m.LevelStarted) m.StartLevel(now, rng); // niveau fini (ou raté) : on enchaîne
            if (!bought && m.CanBuy(UpgradeType.VitesseGrue)) bought = m.TryBuy(UpgradeType.VitesseGrue);
            deliveries = m.Data.delivered;
        }
        Check(ships >= 1, "au moins un navire est arrivé");
        Check(deliveries > 0, "des conteneurs ont été livrés");
        Check(bought && m.Level(UpgradeType.VitesseGrue) == 1, "une amélioration a été achetée");
        Check(m.PlayerLevel > 1, "des niveaux ont été réussis");
        Check(m.Data.bestPerMinute > 0 && m.Data.bestPerMinute == m.Rate.Best, "les conteneurs posés comptent dans la cadence / min");
        Console.WriteLine($"  Partie simulée : {ships} navire(s), {deliveries} livraison(s), argent restant {m.Data.money} $");
    }

    static bool TryServe(PortModel m, double now)
    {
        foreach (var v in m.vehicles)
        {
            if (v.state != VehicleState.EnAttente) continue;
            for (int i = 0; i < v.demands.Count; i++)
            {
                var to = v.kind == VehicleKind.Train ? new Location(LocationKind.Wagon, i) : new Location(LocationKind.Truck, v.bay);
                foreach (var kind in new[] { LocationKind.Yard, LocationKind.Ship })
                {
                    var g = m.GridOf(kind);
                    for (int s = 0; s < g.SlotCount; s++)
                    {
                        var from = new Location(kind, s);
                        if (m.CanMove(from, to)) { Move(m, from, to, now); return true; }
                    }
                }
            }
        }
        return false;
    }

    static void Move(PortModel m, Location from, Location to, double now)
    {
        var c = m.Pick(from);
        var r = m.Drop(to, c, now);
        Check(r.ok, "dépose valide " + from + " -> " + to);
    }

    static void VehiclePatienceAndNoDeadlock()
    {
        var rng = new Random(3);
        double now = 1_700_000_000;
        var m = new PortModel(null, now);
        m.StartLevel(now, rng);
        // Parc plein à ras bord : les demandes ne doivent viser que des conteneurs accessibles.
        int id = 1000;
        for (int s = 0; s < m.Data.yard.SlotCount; s++)
            for (int h = 0; h < GameRules.YardMaxHeight; h++)
                m.Data.yard.Place(s, new ContainerInfo(id++, (ContainerColor)(h == GameRules.YardMaxHeight - 1 ? 1 : 4)));
        m.Data.nextShipUnix = now + 1e6;
        var counts = m.AvailableColorCounts();
        Check(counts[(int)ContainerColor.Dore] == 0 && counts[(int)ContainerColor.Bleu] == m.Data.yard.SlotCount, "parc plein : seulement les dessus");

        m.nextVehicleUnix = now;
        var v = m.UpdateVehicles(now, rng);
        Check(v != null, "un véhicule arrive");
        m.MarkArrived(v, now);
        foreach (var d in v.demands) Check(d.color == ContainerColor.Bleu, "demande accessible");
        m.UpdateVehicles(now + v.patienceSeconds + 1, rng);
        Check(v.state == VehicleState.Depart, "le véhicule impatient repart");

        // Dépose refusée : mauvaise couleur, et pas de rechargement du navire.
        var m2 = new PortModel(null, now);
        m2.StartLevel(now, rng);
        m2.UpdateShip(now + 10, rng);
        var top = m2.PeekTop(FirstNonEmpty(m2));
        Check(!m2.CanDropAt(new Location(LocationKind.Ship, 0), top, new Location(LocationKind.Yard, 0)), "pas de dépose sur le navire");
    }

    static Location FirstNonEmpty(PortModel m)
    {
        for (int s = 0; s < m.Data.ship.SlotCount; s++) if (m.Data.ship.CanPick(s)) return new Location(LocationKind.Ship, s);
        return Location.None;
    }

    static void PlayerLevels()
    {
        double now = 1_700_000_000;
        var m = new PortModel(null, now);
        Check(m.PlayerLevel == 1 && m.Data.xp == 0, "nouvelle partie au niveau 1");
        for (int l = 1; l < LevelRules.MaxLevel - 1; l++)
            Check(LevelRules.XpToNext(l + 1) > LevelRules.XpToNext(l), $"seuil d'XP croissant {l}");
        Check(LevelRules.XpFor(ContainerColor.Dore, true) > LevelRules.XpFor(ContainerColor.Dore, false), "bonus XP du train");
        Check(Math.Abs(LevelRules.XpMultiplier(1) - 1) < 1e-9 && Math.Abs(LevelRules.XpMultiplier(2) - 1.1) < 1e-9
              && Math.Abs(LevelRules.XpMultiplier(3) - 1.21) < 1e-9, "multiplicateur d'XP x1,1 par niveau gagné (cumulé)");
        Check(LevelRules.XpFor(ContainerColor.Blanc, false, 1) == 1 && LevelRules.XpFor(ContainerColor.Dore, false, 1) == 12, "XP de base au niveau 1");
        Check(LevelRules.XpFor(ContainerColor.Dore, false, 16) == (int)Math.Ceiling(12 * Math.Pow(1.1, 15)), "XP multipliée au niveau 16");
        for (int lv = 2; lv < LevelRules.MaxLevel; lv++)
            Check(LevelRules.XpFor(ContainerColor.Bleu, false, lv) >= LevelRules.XpFor(ContainerColor.Bleu, false, lv - 1), "XP croissante avec le niveau " + lv);

        var ups = new List<LevelUpInfo>();
        m.LevelUp += ups.Add;
        long money0 = m.Data.money;
        WinLevel(m, now, new Random(5));
        Check(m.PlayerLevel == 2 && ups.Count == 1, "navire déchargé à temps : niveau 2");
        Check(ups[0].baseReward == LevelRules.LevelUpReward(2) && m.Data.money >= money0 + ups[0].reward, "prime de niveau versée");
        Check(ups[0].unlockedColor == (int)ContainerColor.Vert, "le vert se débloque au niveau 2");
        m.Data.level = LevelRules.MaxLevel;
        WinLevel(m, now, new Random(6));
        Check(m.PlayerLevel == LevelRules.MaxLevel && m.StarsOf(LevelRules.MaxLevel) >= 1, "dernier niveau : on reste au max, étoiles notées");

        var rng = new Random(9);
        bool locked = true;
        for (int i = 0; i < 2000; i++) if (LevelRules.RollColor(rng, 1) > ContainerColor.Bleu) locked = false;
        Check(locked, "niveau 1 : seulement blanc et bleu");
        bool gold = false;
        for (int i = 0; i < 2000; i++) if (LevelRules.RollColor(rng, 6) == ContainerColor.Dore) gold = true;
        Check(gold, "niveau 6 : le doré apparaît");

        var d = SaveData.NewGame(now);
        d.level = 0; d.xp = -3;
        d.Sanitize(now);
        Check(d.level == 1 && d.xp == 0, "niveau réparé à la sanitisation");
    }

    /// <summary>
    /// Termine le niveau en cours en jouant « parfaitement » : navires vidés dans
    /// le parc dès leur arrivée (ou cadence atteinte pour une mission).
    /// </summary>
    static void WinLevel(PortModel m, double now, Random rng)
    {
        int level = m.PlayerLevel;
        int stars = m.StarsOf(level);
        if (!m.LevelStarted) m.StartLevel(now, rng);
        for (int step = 0; step < 2000 && m.LevelStarted; step++)
        {
            now += 0.5;
            m.UpdateShip(now, rng);
            if (m.IsMission) YardShuffle(m, now);
            else if (m.Data.shipDocked)
            {
                var from = FirstNonEmpty(m);
                if (!from.IsNone)
                    for (int y = 0; y < m.Data.yard.SlotCount; y++)
                        if (m.CanMove(from, Y(y))) { Move(m, from, Y(y), now); break; }
            }
            if (m.ShipNeedsDeparture) m.DepartShip(now);
            m.UpdateLevel(now);
        }
        Check(m.PlayerLevel > level || m.StarsOf(level) >= Math.Max(1, stars), "niveau " + level + " réussi");
    }

    /// <summary>Déplace un conteneur du parc vers une autre pile (compte dans la cadence).</summary>
    static void YardShuffle(PortModel m, double now)
    {
        for (int a = 0; a < m.Data.yard.SlotCount; a++)
            for (int b = 0; b < m.Data.yard.SlotCount; b++)
                if (a != b && m.CanMove(Y(a), Y(b))) { Move(m, Y(a), Y(b), now); return; }
    }

    /// <summary>Navires à l'heure : compte à rebours, départ raté, étoiles, accueil.</summary>
    static void ShipsOnTime()
    {
        var rng = new Random(11);
        double now = 1_700_000_000;
        var m = new PortModel(null, now);
        Check(!m.LevelStarted, "nouvelle partie : on attend « Jouer » sur l'accueil");
        Check(!m.UpdateShip(now + 100, rng) && m.UpdateVehicles(now + 100, rng) == null, "rien n'arrive avant le lancement");

        m.StartLevel(now, rng);
        Check(m.UpdateShip(now + 2, rng), "le cargo arrive au lancement");
        int cargo = m.Data.ship.TotalCount();
        double allowed = LevelGoals.DeadlineFor(cargo, 1);
        Check(Math.Abs(m.Data.shipDeadlineUnix - (now + 2 + allowed)) < 1e-6, "heure de départ = accostage + temps accordé");
        var g = m.Goal(now + 12);
        Check(g.label.Contains("Départ dans") && g.ratio > 0.5f && !g.urgent, "barre d'objectif : compte à rebours");

        // La pause (accueil, détente) décale l'heure de départ.
        double before = m.Data.shipDeadlineUnix;
        m.ShiftTimers(30);
        Check(Math.Abs(m.Data.shipDeadlineUnix - before - 30) < 1e-6, "la pause décale le départ");

        // Départ raté : le niveau est à rejouer, terminal vidé.
        string failed = null;
        m.LevelFailed += msg => failed = msg;
        Move(m, FirstNonEmpty(m), Y(0), now + 3);
        m.UpdateLevel(m.Data.shipDeadlineUnix + 0.1);
        Check(failed != null && !m.LevelStarted && m.PlayerLevel == 1, "navire parti chargé : niveau raté");
        Check(m.Data.yard.TotalCount() == 0 && !m.Data.shipDocked && m.Data.levelsFailed == 1, "niveau raté : terminal vidé");

        // Rejoué et réussi vite : 3 étoiles, total d'étoiles.
        var ups = new List<LevelUpInfo>();
        m.LevelUp += ups.Add;
        WinLevel(m, now + 500, rng);
        Check(ups.Count == 1 && ups[0].stars == 3 && m.StarsOf(1) == 3 && m.TotalStars == 3, "déchargé vite : 3 étoiles");
        Check(!m.LevelStarted && m.HasPendingCard, "retour à l'accueil avec une carte à choisir");

        // Plusieurs navires à partir du niveau 7.
        Check(LevelGoals.ShipsFor(1) == 1 && LevelGoals.ShipsFor(7) == 2 && LevelGoals.ShipsFor(13) == 3 && LevelGoals.ShipsFor(29) == 3, "nombre de navires par niveau");
        Check(LevelGoals.SecondsPerContainer(30) >= 5 && LevelGoals.SecondsPerContainer(2) < LevelGoals.SecondsPerContainer(1), "temps par conteneur décroissant, 5 s mini");
        Check(LevelGoals.ShipStars(40, 100) == 3 && LevelGoals.ShipStars(70, 100) == 2 && LevelGoals.ShipStars(90, 100) == 1, "étoiles selon le temps utilisé");
        var m7 = new PortModel(null, now);
        m7.Data.level = 7;
        int shipsSeen = 0;
        m7.ShipArrived += () => shipsSeen++;
        WinLevel(m7, now, rng);
        Check(shipsSeen == 2 && m7.PlayerLevel == 8, "niveau 7 : deux navires à décharger");
    }

    /// <summary>Mission spéciale tous les 10 niveaux : cadence à atteindre.</summary>
    static void SpecialMissions()
    {
        Check(LevelGoals.IsMission(10) && LevelGoals.IsMission(20) && !LevelGoals.IsMission(9) && !LevelGoals.IsMission(1), "missions aux niveaux 10, 20, 30");
        Check(LevelGoals.MissionTarget(10) == 8 && LevelGoals.MissionTarget(20) == 11, "cadence demandée croissante");
        var rng = new Random(13);
        double now = 1_700_000_000;
        var m = new PortModel(null, now);
        m.Data.level = 10;
        m.StartLevel(now, rng);
        Check(m.IsMission && m.Data.yard.TotalCount() > 0, "mission : le parc commence garni");
        Check(m.Goal(now).label.Contains("par min"), "barre de mission : cadence");
        // Temps écoulé sans rien faire : raté.
        string failed = null;
        m.LevelFailed += msg => failed = msg;
        m.UpdateLevel(now + LevelGoals.MissionSeconds + 1);
        Check(failed != null && m.PlayerLevel == 10 && !m.LevelStarted, "mission hors délai : ratée");
        // Rejouée en déplaçant des conteneurs : réussie.
        var ups = new List<LevelUpInfo>();
        m.LevelUp += ups.Add;
        WinLevel(m, now + 1000, rng);
        Check(ups.Count == 1 && ups[0].mission && m.PlayerLevel == 11, "cadence atteinte : mission réussie");
        Check(LevelGoals.MissionStars(70) == 3 && LevelGoals.MissionStars(100) == 2 && LevelGoals.MissionStars(170) == 1, "étoiles de mission");
        // Anciennes sauvegardes : les niveaux déjà franchis valent 1 étoile.
        var d = SaveData.NewGame(now);
        d.level = 5; d.levelStars = null;
        d.Sanitize(now);
        Check(d.levelStars.Count == 4 && new PortModel(d, now).TotalStars == 4, "ancienne partie : 1 étoile par niveau franchi");
    }

    /// <summary>Véhicule en approche : ciblable (ordre mémorisé), mais dépôt seulement une fois à quai.</summary>
    static void ArrivingVehicleTarget()
    {
        var rng = new Random(5);
        double now = 1_700_000_000;
        var m = new PortModel(null, now);
        m.StartLevel(now, new Random(0));
        m.UpdateShip(now + 2, rng);
        Vehicle v = null;
        for (int t = 0; t < 200 && v == null; t++) { m.nextVehicleUnix = now; v = m.UpdateVehicles(now, rng); }
        Check(v != null && v.state == VehicleState.Arrivee, "véhicule annoncé, en approche");
        var to = v.kind == VehicleKind.Train ? new Location(LocationKind.Wagon, 0) : new Location(LocationKind.Truck, v.bay);
        var c = new ContainerInfo(999999, v.demands[0].color);
        var other = new ContainerInfo(999998, (ContainerColor)(((int)v.demands[0].color + 1) % 5));
        var from = new Location(LocationKind.Yard, 0);
        Check(!m.CanDropAt(to, c, from), "pas de dépôt tant qu'il n'est pas à quai");
        Check(m.CanDropAt(to, c, from, allowArriving: true), "mais l'ordre peut déjà le viser");
        Check(!m.CanDropAt(to, other, from, allowArriving: true), "mauvaise couleur refusée même en approche");
        m.MarkArrived(v, now + 2.2);
        Check(m.CanDropAt(to, c, from), "dépôt possible une fois à quai");
    }

    /// <summary>Mini-jeu « sortez le conteneur rouge » : puzzles résolubles, déterministes, progressifs.</summary>
    static void Puzzle()
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        int prevMin = 0, harder = 0;
        long slowest = 0;
        for (int i = 0; i < 40; i++)
        {
            long t0 = sw.ElapsedMilliseconds;
            var p = SlidePuzzle.Generate(i);
            slowest = Math.Max(slowest, sw.ElapsedMilliseconds - t0);
            Check(p.pieces.Count >= 4 && !p.IsSolved, "puzzle " + i + " : plateau valide, pas déjà résolu");
            Check(p.Solve() == p.MinMoves, "puzzle " + i + " : coups minimaux exacts (" + p.MinMoves + ")");
            Check(p.MinMoves >= Math.Min(3, SlidePuzzle.TargetMoves(i)), "puzzle " + i + " : pas trivial");
            // Pas de chevauchement, tout dans la grille.
            var cells = new bool[36]; bool ok = true;
            for (int k = 0; k < p.pieces.Count; k++)
                for (int c = 0; c < p.pieces[k].len; c++)
                {
                    int x = p.Col(k) + (p.pieces[k].horizontal ? c : 0), y = p.Row(k) + (p.pieces[k].horizontal ? 0 : c);
                    if (x < 0 || y < 0 || x >= 6 || y >= 6 || cells[y * 6 + x]) ok = false; else cells[y * 6 + x] = true;
                }
            Check(ok, "puzzle " + i + " : conteneurs sans chevauchement");
            var again = SlidePuzzle.Generate(i);
            Check(string.Join(",", again.offsets) == string.Join(",", p.offsets) && again.MinMoves == p.MinMoves, "puzzle " + i + " : déterministe");
            if (p.MinMoves >= prevMin) harder++;
            prevMin = p.MinMoves;
        }
        Check(harder >= 25, "difficulté globalement croissante");
        Check(slowest < 1500, "génération rapide (" + slowest + " ms max)");
        Console.WriteLine("  Puzzles : génération la plus lente " + slowest + " ms, n°0 = " + SlidePuzzle.Generate(0).MinMoves
            + " coups, n°10 = " + SlidePuzzle.Generate(10).MinMoves + ", n°30 = " + SlidePuzzle.Generate(30).MinMoves);

        // Jouer : suivre une solution optimale coup par coup jusqu'à la sortie.
        var q = SlidePuzzle.Generate(3);
        int guard = 0;
        while (!q.IsSolved && guard++ < 100)
        {
            int cur = q.Solve();
            bool moved = false;
            for (int k = 0; k < q.pieces.Count && !moved; k++)
            {
                q.Range(k, out int lo, out int hi);
                for (int to = lo; to <= hi && !moved; to++)
                {
                    if (to == q.offsets[k]) continue;
                    int back = q.offsets[k];
                    q.offsets[k] = to;
                    bool good = q.Solve() == cur - 1;
                    q.offsets[k] = back;
                    if (good) moved = q.Move(k, to);
                }
            }
            if (!moved) break;
        }
        Check(q.IsSolved && q.Moves == q.MinMoves, "solution optimale jouable jusqu'à la sortie");
        Check(!q.Move(1, 0), "plus de coup après la sortie");
        q.Restart();
        Check(q.Moves == 0 && !q.IsSolved, "recommencer remet le plateau de départ");
        q.Range(0, out int a, out int b);
        Check(!q.Move(0, b + 1), "un conteneur ne traverse pas les autres");

        // Récompense et progression sauvegardée.
        var m = new PortModel(null, 1_700_000_000);
        m.StartLevel(1_700_000_000, new Random(0));
        long before = m.Data.money;
        long r1 = m.CompletePuzzle(false), r2 = m.CompletePuzzle(true);
        Check(r1 == PuzzleRules.Reward(1, false) && r2 == 2 * r1 && m.Data.money == before + r1 + r2, "prime du puzzle (x2 si parfait)");
        Check(m.Data.puzzlesSolved == 2 && m.Data.puzzlesPerfect == 1, "progression des puzzles");
        // Coups conseillés : un peu au-dessus du minimum, pour laisser l'espoir de faire mieux.
        for (int mm = 1; mm <= 30; mm++)
        {
            int rec = PuzzleRules.RecommendedMoves(mm);
            Check(rec > mm && rec <= mm + Math.Max(1, mm / 4) + 1, "coups conseillés pour un minimum de " + mm);
        }
        Check(q.RecommendedMoves == PuzzleRules.RecommendedMoves(q.MinMoves), "conseillé du puzzle");
        // Rejouer un puzzle réussi et le faire enfin au minimum : complément jusqu'à la prime « parfait ».
        long before2 = m.Data.money;
        long bonus = m.UpgradePuzzleToPerfect();
        Check(bonus == PuzzleRules.Reward(1, true) - r1 && m.Data.money == before2 + bonus, "complément de prime en rejouant");
        Check(m.Data.puzzlesSolved == 2 && m.Data.puzzlesPerfect == 2, "rejouer ne passe pas au puzzle suivant");
        m.UpgradePuzzleToPerfect();
        Check(m.Data.puzzlesPerfect <= m.Data.puzzlesSolved, "parfaits jamais plus nombreux que les résolus");
        var d = new SaveData { puzzlesSolved = -3, puzzlesPerfect = 9 };
        d.Sanitize(1_700_000_000);
        Check(d.puzzlesSolved == 0 && d.puzzlesPerfect == 0, "sauvegarde des puzzles assainie");
    }

    /// <summary>Mise à jour : comparaison de versions et choix de la release à proposer.</summary>
    static void Updates()
    {
        Check(UpdateRules.Compare("0.1.10", "0.1.9") > 0, "0.1.10 > 0.1.9 (numérique, pas alphabétique)");
        Check(UpdateRules.Compare("v0.2", "0.1.99") > 0 && UpdateRules.Compare("0.1.5", "0.1.5") == 0 && UpdateRules.Compare("0.1", "0.1.0") == 0, "comparaisons diverses");
        Check(!UpdateRules.IsVersion("") && !UpdateRules.IsVersion("beta") && UpdateRules.IsVersion("v1.0"), "versions valides");
        ReleaseInfo R(string tag, bool draft = false, string apk = null) => new ReleaseInfo
        {
            tag_name = tag, draft = draft, prerelease = true, html_url = "https://example.invalid/" + tag,
            assets = apk == null ? new ReleaseAsset[0] : new[] { new ReleaseAsset { name = "notes.txt", browser_download_url = "x" }, new ReleaseAsset { name = apk, browser_download_url = "dl/" + apk } },
        };
        var list = new List<ReleaseInfo> { R("0.1.9"), R("0.1.12", draft: true), R("0.1.10", apk: "CraneBay_v0.1.10.apk"), R("0.1.8"), R("nightly") };
        var n = UpdateRules.NewerThan(list, "0.1.8");
        Check(n != null && n.tag_name == "0.1.10", "propose la plus récente publiée (brouillon ignoré)");
        Check(n.DownloadUrl == "dl/CraneBay_v0.1.10.apk", "lien direct vers l'APK");
        Check(R("0.1.9").DownloadUrl.EndsWith("0.1.9"), "sans APK : page de la release");
        Check(UpdateRules.NewerThan(list, "0.1.10") == null, "à jour : rien à proposer");
        Check(UpdateRules.NewerThan(list, "") == null && UpdateRules.NewerThan(null, "0.1.0") == null, "version inconnue : rien à proposer");
        Check(UpdateRules.ShouldRecheck(-1, 0), "jamais vérifié : on vérifie");
        Check(!UpdateRules.ShouldRecheck(1000, 1000 + 60), "retour au jeu après 1 min : pas de nouvelle requête");
        Check(UpdateRules.ShouldRecheck(1000, 1000 + 16 * 60), "retour au jeu après 16 min : on revérifie");
        Check(UpdateRules.ShouldRecheck(1000, 500), "horloge revenue en arrière : on revérifie");
        var notes = UpdateRules.ShortNotes("## Nouveautés\r\n- **Mini-jeu** Détente\n\n* `XP` x1,1", 600);
        Check(notes == "Nouveautés\n• Mini-jeu Détente\n• XP x1,1", "notes nettoyées : " + notes);
        Check(UpdateRules.ShortNotes(new string('a', 900), 100).Length == 100, "notes raccourcies");
    }

    /// <summary>Musique : boucle déterministe, sans saturation, avec un raccord sans claquement.</summary>
    static void Music()
    {
        const int rate = 22050;
        foreach (MusicStyle style in Enum.GetValues(typeof(MusicStyle)))
        {
            string n = MusicSynth.StyleNames[(int)style];
            var a = MusicSynth.Render(rate, style);
            var b = MusicSynth.Render(rate, style);
            Check(a.Length == MusicSynth.SampleCount(rate, style) && a.Length > rate * 12, n + " : durée de la boucle");
            bool same = true, finite = true;
            float max = 0f, sumSq = 0f;
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i]) same = false;
                if (float.IsNaN(a[i]) || float.IsInfinity(a[i])) finite = false;
                max = Math.Max(max, Math.Abs(a[i]));
                sumSq += a[i] * a[i];
            }
            Check(same, n + " : identique à chaque lancement");
            Check(finite && max <= 0.81f && max > 0.5f, n + " : niveau maîtrisé, pas de saturation");
            Check(Math.Sqrt(sumSq / a.Length) > 0.05, n + " : pas silencieuse");
            // Raccord de boucle : le saut entre la fin et le début reste de l'ordre d'un pas normal.
            float jump = Math.Abs(a[0] - a[a.Length - 1]);
            float typical = 0f;
            for (int i = 1; i < a.Length; i++) typical = Math.Max(typical, Math.Abs(a[i] - a[i - 1]));
            Check(jump <= typical, n + " : raccord de boucle sans claquement");
        }
    }

    /// <summary>Pause (décalage des échéances) et amélioration "Revenus".</summary>
    static void PauseAndIncome()
    {
        var rng = new Random(5);
        double now = 1_700_000_000;
        var m = new PortModel(null, now);
        m.StartLevel(now, new Random(0));
        m.Data.nextShipUnix = now + 30;
        m.Data.turboEndUnix = now + 60;
        m.nextVehicleUnix = now + 10;
        double lastDaily = m.Data.lastDailyChestUnix;
        m.ShiftTimers(100);
        Check(m.Data.nextShipUnix == now + 130 && m.Data.turboEndUnix == now + 160 && m.nextVehicleUnix == now + 110, "pause : échéances décalées");
        Check(m.Data.lastDailyChestUnix == lastDaily, "pause : les coffres suivent l'heure réelle");
        Check(!m.UpdateShip(now + 100, rng), "pause : le navire n'est pas arrivé pendant la pause");

        // Revenus : +10 % par niveau sur les livraisons.
        Check(Math.Abs(GameRules.IncomeMultiplier(0) - 1.0) < 1e-9 && Math.Abs(GameRules.IncomeMultiplier(10) - 2.0) < 1e-9, "revenus : x1 à x2");
        Check(GameRules.EffectLabel(UpgradeType.Revenus, 3) == "+30 %", "revenus : libellé");
        Check(GameRules.UpgradeCost(UpgradeType.Revenus, 1) > GameRules.UpgradeCost(UpgradeType.Revenus, 0), "revenus : coût croissant");

        double t = now;
        var a = new PortModel(null, t);
        a.StartLevel(t, new Random(0));
        var b = new PortModel(null, t);
        b.StartLevel(t, new Random(0));
        b.Data.upgrades[(int)UpgradeType.Revenus] = 5;
        var ra = new Random(3); var rb = new Random(3);
        a.UpdateShip(t + 2, ra); b.UpdateShip(t + 2, rb);
        a.nextVehicleUnix = t; b.nextVehicleUnix = t;
        Vehicle va = null, vb = null;
        for (int i = 0; i < 50 && va == null; i++) { va = a.UpdateVehicles(t, ra); vb = b.UpdateVehicles(t, rb); }
        Check(va != null && vb != null, "revenus : véhicules présents");
        a.MarkArrived(va, t); b.MarkArrived(vb, t);
        long ga = DeliverAny(a, va, t + 20), gb = DeliverAny(b, vb, t + 20);
        Check(ga > 0 && Math.Abs(gb - ga * 1.5) <= 1, "revenus : +50 % au niveau 5 (" + ga + " -> " + gb + ")");
    }

    /// <summary>Livre au véhicule le premier conteneur possible ; renvoie le gain.</summary>
    static long DeliverAny(PortModel m, Vehicle v, double now)
    {
        for (int i = 0; i < v.demands.Count; i++)
        {
            var to = v.kind == VehicleKind.Train ? new Location(LocationKind.Wagon, i) : new Location(LocationKind.Truck, v.bay);
            for (int s = 0; s < m.Data.ship.SlotCount; s++)
            {
                var f = new Location(LocationKind.Ship, s);
                if (!m.CanMove(f, to)) continue;
                var c = m.Pick(f);
                var r = m.Drop(to, c, now);
                return r.ok ? r.earned : 0;
            }
        }
        return 0;
    }

    /// <summary>Étoiles de fin de niveau et série de jours du coffre du jour.</summary>
    static void StarsAndStreak()
    {
        Check(LevelRules.StarFactor(1) == 1.0 && LevelRules.StarFactor(2) == 1.5 && LevelRules.StarFactor(3) == 2.0, "prime x1 / x1,5 / x2");

        // Passage de niveau avec 3 étoiles : prime doublée + turbo, bilan remis à zéro.
        double now = 1_700_000_000;
        var m = new PortModel(null, now);
        m.StartLevel(now, new Random(0));
        var ups = new List<LevelUpInfo>();
        m.LevelUp += ups.Add;
        long money0 = m.Data.money;
        WinLevel(m, now, new Random(8));
        Check(ups.Count == 1 && ups[0].stars == 3 && ups[0].reward == ups[0].baseReward * 2, "3 étoiles : prime doublée");
        Check(m.Data.money >= money0 + ups[0].reward && m.TurboActive(now + 60), "3 étoiles : argent versé et turbo offert");

        // Série de jours.
        double day = 24 * 3600;
        Check(ChestLogic.NextStreak(0, 0, now) == 1, "série : première ouverture = jour 1");
        Check(ChestLogic.NextStreak(3, now - day, now) == 4, "série : lendemain = jour suivant");
        Check(ChestLogic.NextStreak(3, now - 47 * 3600, now) == 4, "série : marge jusqu'à 48 h");
        Check(ChestLogic.NextStreak(3, now - 49 * 3600, now) == 1, "série : plus de 48 h = on repart à 1");
        Check(ChestLogic.StreakDay(7) == 7 && ChestLogic.StreakDay(8) == 1, "série : boucle sur 7 jours");
        Check(Math.Abs(ChestLogic.StreakFactor(7) - 2.5) < 1e-9 && ChestLogic.StreakFactor(1) == 1.0, "série : x1 à x2,5");

        var c = new PortModel(null, now);
        c.StartLevel(now, new Random(0));
        var rng = new Random(4);
        double t = now;
        int lastMoney = 0;
        for (int d = 1; d <= 7; d++)
        {
            Check(c.NextStreakDay(t) == d, "série : jour " + d + " annoncé");
            Check(c.TryOpenChest(ChestKind.Quotidien, t, rng, out var r), "série : coffre ouvert jour " + d);
            Check(r.streakDay == d, "série : jour " + d + " appliqué");
            if (d == 7) Check(r.turboSeconds >= GameRules.TurboDurationDaily * 2, "série : gros turbo au 7e jour");
            lastMoney = r.money;
            t += day + 600;
        }
        Check(c.NextStreakDay(t) == 1, "série : après le 7e jour, retour au jour 1");
        Check(c.NextStreakDay(t + 3 * day) == 1, "série : rompue après une longue absence");
    }

    /// <summary>Carte au choix de fin de niveau.</summary>
    static void LevelCards()
    {
        double now = 1_700_000_000;
        var m = new PortModel(null, now);
        m.StartLevel(now, new Random(0));
        Check(!m.HasPendingCard && !m.ChooseCard(LevelCard.Argent, now), "pas de carte avant un niveau");
        WinLevel(m, now, new Random(1));
        Check(m.HasPendingCard, "une carte à choisir après le niveau");
        long money0 = m.Data.money;
        Check(m.ChooseCard(LevelCard.Argent, now) && m.Data.money == money0 + LevelRules.CardMoney(2), "carte argent");
        Check(!m.HasPendingCard, "une seule carte par niveau");

        WinLevel(m, now, new Random(1));
        m.Data.turboEndUnix = 0;
        Check(m.ChooseCard(LevelCard.Turbo, now) && m.TurboActive(now + 170) && !m.TurboActive(now + 190), "carte turbo : 3 min");

        WinLevel(m, now, new Random(1));
        int up = m.FreeUpgradeOption();
        int before = m.Data.upgrades[up];
        Check(up >= 0 && m.ChooseCard(LevelCard.Amelioration, now) && m.Data.upgrades[up] == before + 1, "carte amélioration : +1 niveau gratuit");

        // Tout au maximum : la carte amélioration donne de l'argent.
        for (int i = 0; i < GameRules.UpgradeCount; i++) m.Data.upgrades[i] = GameRules.MaxLevelOf((UpgradeType)i);
        WinLevel(m, now, new Random(1));
        money0 = m.Data.money;
        Check(m.FreeUpgradeOption() == -1 && m.ChooseCard(LevelCard.Amelioration, now) && m.Data.money > money0, "tout au max : argent à la place");
    }

    static Location Y(int slot) => new Location(LocationKind.Yard, slot);

    static void NewStackingRules()
    {
        double now = 1_700_000_000;
        var m = new PortModel(null, now);
        m.StartLevel(now, new Random(0));
        var small = new ContainerInfo(1, ContainerColor.Bleu, 20);
        var big = new ContainerInfo(2, ContainerColor.Bleu, 40);
        Check(m.Drop(Y(0), small, now).ok, "20 pieds au sol");
        Check(m.CheckYardPlace(0, big) == PlaceError.QuaranteSurVingt, "40 pieds interdit sur un 20 pieds");
        Check(m.Drop(Y(1), big, now).ok && m.CheckYardPlace(1, new ContainerInfo(3, ContainerColor.Blanc, 20)) == PlaceError.Aucune, "20 pieds autorisé sur un 40 pieds");

        var hz = new ContainerInfo(4, ContainerColor.Rouge, 40, hazard: true);
        Check(m.Drop(Y(7), hz, now).ok, "dangereux posé");
        var hz2 = new ContainerInfo(5, ContainerColor.Rouge, 40, hazard: true);
        Check(m.CheckYardPlace(8, hz2) == PlaceError.Dangereux, "dangereux interdit à côté (droite)");
        Check(m.CheckYardPlace(2, hz2) == PlaceError.Dangereux, "dangereux interdit à côté (dessus)");
        Check(m.CheckYardPlace(7, hz2) == PlaceError.Dangereux, "dangereux interdit sur un dangereux");
        Check(m.CheckYardPlace(13, hz2) == PlaceError.Aucune, "dangereux autorisé en diagonale");
        Check(m.CheckYardPlace(8, new ContainerInfo(6, ContainerColor.Blanc)) == PlaceError.Aucune, "conteneur normal à côté d'un dangereux");

        int lockedSlot = GameRules.YardColumns * 3; // 4e rangée
        Check(m.CheckYardPlace(lockedSlot, big) == PlaceError.Verrouille, "4e rangée verrouillée au départ");
        for (int i = 0; i < 3; i++) m.Data.yard.Place(10, new ContainerInfo(100 + i, ContainerColor.Blanc));
        Check(m.CheckYardPlace(10, big) == PlaceError.PilePleine, "hauteur 3 au départ");
        m.Data.money = 1_000_000;
        Check(m.TryBuy(UpgradeType.AgrandirParc) && m.CheckYardPlace(lockedSlot, big) == PlaceError.Aucune, "agrandissement : 4e rangée");
        Check(m.TryBuy(UpgradeType.AgrandirParc) && m.CheckYardPlace(10, big) == PlaceError.Aucune, "agrandissement : hauteur 4");
        Check(!m.CanBuy(UpgradeType.AgrandirParc), "parc au maximum");
        Check(!m.HasSecondCrane && m.TryBuy(UpgradeType.DeuxiemeGrue) && m.HasSecondCrane && !m.CanBuy(UpgradeType.DeuxiemeGrue), "2e grue achetée une seule fois");

        // Navires : jamais de 40 pieds posé sur un 20 pieds dans les cales.
        var rng = new Random(5);
        var m2 = new PortModel(null, now);
        m2.StartLevel(now, new Random(0));
        m2.Data.level = 12;
        for (int k = 0; k < 50; k++)
        {
            m2.Data.shipDocked = false; m2.Data.nextShipUnix = 0;
            m2.UpdateShip(now, rng);
            var g = m2.Data.ship;
            for (int sl = 0; sl < g.SlotCount; sl++)
                for (int t = 1; t < g.Height(sl); t++)
                    Check(!(g.At(sl, t - 1).IsSmall && !g.At(sl, t).IsSmall), "cale : pas de 40 sur 20");
        }
    }

    static void ReefersAndBonus()
    {
        double now = 1_700_000_000;
        var m = new PortModel(null, now);
        m.StartLevel(now, new Random(0));
        var cold = new ContainerInfo(1, ContainerColor.Vert, 40, reefer: true);
        var plugged = new ContainerInfo(2, ContainerColor.Vert, 40, reefer: true);
        m.Drop(Y(GameRules.YardColumns + 1), cold, now);   // 2e rangée : pas de prise
        m.Drop(Y(1), plugged, now);                          // 1re rangée : électrifiée
        int v0 = GameRules.ValueOf(cold);
        for (int i = 0; i < 30; i++) m.UpdateReefers(1f);
        Check(GameRules.ValueOf(cold) < v0, "frigorifique débranché : valeur en baisse");
        Check(GameRules.ValueOf(plugged) == v0, "frigorifique branché : valeur intacte");
        for (int i = 0; i < 500; i++) m.UpdateReefers(1f);
        Check(GameRules.Freshness(cold) >= GameRules.ReeferMinFactor - 1e-6, "valeur minimale garantie");
        Check(GameRules.ValueOf(new ContainerInfo(3, ContainerColor.Dore, 20)) < GameRules.ValueOf(new ContainerInfo(4, ContainerColor.Dore, 40)), "20 pieds vaut moins");
        var basic = new ContainerInfo(5, ContainerColor.Rouge);
        Check(GameRules.Payout(basic, false, true) == (int)Math.Round(100 * GameRules.FastBonus), "bonus rapidité +20 %");
    }

    static void UpcomingAndContracts()
    {
        var rng = new Random(21);
        double now = 1_700_000_000;
        var m = new PortModel(null, now);
        m.StartLevel(now, new Random(0));
        m.UpdateShip(now + 2, rng);
        m.nextVehicleUnix = now + 1000;
        m.UpdateVehicles(now, rng);
        Check(m.upcoming.Count == GameRules.UpcomingCount, "3 véhicules annoncés");
        var firstColors = new List<ContainerColor>(m.upcoming[0].colors);
        var kind = m.upcoming[0].kind;
        m.nextVehicleUnix = now;
        var v = m.UpdateVehicles(now, rng);
        Check(v != null && v.kind == kind, "le véhicule annoncé arrive");
        if (v != null && v.demands.Count == firstColors.Count)
            for (int i = 0; i < firstColors.Count; i++) Check(v.demands[i].color == firstColors[i], "couleur annoncée respectée");
        Check(m.upcoming.Count == GameRules.UpcomingCount - 1, "annonce consommée");
        m.UpdateVehicles(now, rng);
        Check(m.upcoming.Count == GameRules.UpcomingCount, "annonces complétées");

        Check(m.EnsureContracts(now, rng) && m.Data.contracts.Count == ContractRules.Count, "3 contrats du jour");
        Check(!m.EnsureContracts(now + 60, rng), "même jour : mêmes contrats");
        Check(m.EnsureContracts(now + 86400, rng), "jour suivant : nouveaux contrats");
        // Contrat sur mesure : 2 conteneurs bleus.
        m.Data.contracts[0] = new Contract { color = (int)ContainerColor.Bleu, target = 2, rewardMoney = 500, rewardXp = 1 };
        var done = new List<Contract>();
        m.ContractCompleted += done.Add;
        Check(ContractRules.Matches(m.Data.contracts[0], new ContainerInfo(1, ContainerColor.Bleu), false, false), "contrat : bonne couleur");
        Check(!ContractRules.Matches(m.Data.contracts[0], new ContainerInfo(1, ContainerColor.Rouge), false, false), "contrat : mauvaise couleur");
        Check(!ContractRules.Matches(new Contract { vehicle = 1, target = 1 }, new ContainerInfo(1, ContainerColor.Bleu), false, false), "contrat train : camion refusé");
        foreach (var c in m.Data.contracts) Check(c.Describe().StartsWith("Livrer "), "description lisible");

        // Livraison réelle de deux bleus via des camions.
        int delivered = 0;
        for (int step = 0; step < 4000 && delivered < 2; step++)
        {
            now += 1;
            m.UpdateShip(now, rng);
            var nv = m.UpdateVehicles(now, rng);
            if (nv != null) m.MarkArrived(nv, now);
            foreach (var veh in m.vehicles.ToArray()) if (veh.state == VehicleState.Depart) m.RemoveVehicle(veh);
            foreach (var veh in m.vehicles)
            {
                if (veh.state != VehicleState.EnAttente) continue;
                for (int i = 0; i < veh.demands.Count; i++)
                {
                    if (veh.demands[i].color != ContainerColor.Bleu) continue;
                    var to = veh.kind == VehicleKind.Train ? new Location(LocationKind.Wagon, i) : new Location(LocationKind.Truck, veh.bay);
                    for (int sl = 0; sl < m.Data.ship.SlotCount; sl++)
                    {
                        var from = new Location(LocationKind.Ship, sl);
                        if (m.CanMove(from, to)) { m.Drop(to, m.Pick(from), now); delivered++; goto next; }
                    }
                }
            }
            if (m.ShipNeedsDeparture) m.DepartShip(now);
            if (!m.Data.shipDocked) m.Data.nextShipUnix = Math.Min(m.Data.nextShipUnix, now);
            next:;
        }
        Check(delivered >= 2 && done.Count >= 1 && m.Data.contracts[0].done, "contrat rempli après 2 bleus");
    }

    static void AmbienceThemesRecords()
    {
        double t0 = 1_700_000_000;
        bool day = false, night = false;
        for (int i = 0; i < 600; i++)
        {
            float n = Ambience.NightAmount(t0 + i);
            Check(n >= 0 && n <= 1, "nuit entre 0 et 1");
            if (n < 0.01f) day = true;
            if (n > 0.99f) night = true;
        }
        Check(day && night, "le cycle contient un jour et une nuit");
        Check(Ambience.WeatherAt(t0) == Ambience.WeatherAt(t0 + 1), "météo stable sur un bloc");
        var seen = new HashSet<Weather>();
        for (int i = 0; i < 300; i++) seen.Add(Ambience.WeatherAt(t0 + i * Ambience.WeatherBlockSeconds));
        Check(seen.Count == 3, "les trois météos existent");
        Check(Ambience.CraneFactor(Weather.Vent) < 1f, "le vent ralentit la grue");

        Check(LevelRules.ThemeFor(1) == PortTheme.Tempere && LevelRules.ThemeFor(10) == PortTheme.Tropical && LevelRules.ThemeFor(25) == PortTheme.Polaire, "ports à thème");
        Check(LevelRules.UnlocksAt(3).Contains("frigorifiques") && LevelRules.UnlocksAt(10).Contains("tropical"), "nouveautés annoncées");

        var rng = new Random(2);
        var m = new PortModel(null, t0);
        m.StartLevel(t0, new Random(0));
        m.UpdateShip(t0 + 2, rng);
        while (!m.Data.ship.IsEmpty)
            for (int sl = 0; sl < m.Data.ship.SlotCount; sl++) m.Data.ship.Pick(sl);
        m.DepartShip(t0 + 62);
        Check(Math.Abs(m.Data.bestUnloadSeconds - 60) < 1e-6 && m.Data.shipsUnloaded == 1, "record de déchargement");
    }

    static void PaceScore()
    {
        double t = 1000;
        var r = new MoveRate(0);
        Check(r.Current(t) == 0 && r.Best == 0, "cadence : 0 au départ");
        for (int i = 0; i < 5; i++) r.Add(t + i * 10);              // 5 conteneurs en 40 s
        Check(r.Current(t + 40) == 5 && r.Best == 5, "cadence : 5 conteneurs dans la minute");
        Check(r.Current(t + 61) == 4, "cadence : un conteneur de plus d'une minute ne compte plus");
        Check(r.PollRecord(t + 61) == 0, "cadence : pas d'annonce pour le tout premier record");
        Check(r.Current(t + 200) == 0 && r.Best == 5, "cadence : retombe à 0, record conservé");

        // Série qui bat le record : annoncé une seule fois, quand la cadence redescend.
        double s = t + 300;
        for (int i = 0; i < 7; i++) r.Add(s + i * 5);
        Check(r.Best == 7 && r.AtRecord(s + 30), "cadence : nouveau record 7, affiché comme record");
        Check(r.PollRecord(s + 30) == 0, "cadence : pas d'annonce tant que la série continue");
        Check(r.PollRecord(s + 61) == 7, "cadence : record annoncé à la fin de la série");
        Check(r.PollRecord(s + 62) == 0, "cadence : record annoncé une seule fois");

        // Égaler le record ne l'annonce pas.
        double e = s + 500;
        for (int i = 0; i < 7; i++) r.Add(e + i);
        Check(r.PollRecord(e + 100) == 0 && r.Best == 7, "cadence : égaler le record ne l'annonce pas");

        // La pause fige la minute.
        var p = new MoveRate(3);
        p.Add(t); p.Add(t + 1);
        p.Shift(300);
        Check(p.Current(t + 320) == 2, "cadence : la pause ne fait pas expirer les conteneurs");

        // Record sauvegardé et rechargé ; valeur négative réparée.
        var data = SaveData.NewGame(t);
        data.bestPerMinute = 12;
        var m = new PortModel(data, t);
        m.StartLevel(t, new Random(0));
        Check(m.Rate.Best == 12, "cadence : record rechargé depuis la sauvegarde");
        var bad = SaveData.NewGame(t);
        bad.bestPerMinute = -4;
        bad.Sanitize(t);
        Check(bad.bestPerMinute == 0, "cadence : record négatif remis à 0");
    }
}

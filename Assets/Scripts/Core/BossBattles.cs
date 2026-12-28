using UnityEngine;

namespace CartoonRacer
{
    // A world champion keeps their driving style across road, water, air and tank events.
    internal sealed class Boss
    {
        internal readonly string Name;
        internal readonly TrackTheme Theme;
        internal readonly int Paint;
        internal readonly float ChargeAt;
        readonly float _attack, _corner, _drift;

        internal Boss(TrackTheme theme, string name, int paint, float chargeAt, float attack, float corner, float drift)
        {
            Theme = theme;
            Name = name;
            Paint = paint;
            ChargeAt = chargeAt;
            _attack = attack;
            _corner = corner;
            _drift = drift;
        }

        internal RivalProfile Profile(string riderId, int paint) =>
            new RivalProfile(riderId, Name, paint, Palette.BodyColor(paint), "One boost per lap",
                _attack, _corner, _drift, ChargeAt, .56f - .35f*_attack, .96f, .94f);
    }

    internal static class BossBattles
    {
        static readonly Boss[] Champions = {
            new Boss(TrackTheme.SunnyMeadow,  "Jet Vale",    2, .26f, .63f, .44f, .46f),
            new Boss(TrackTheme.CandyCanyon,  "Cherry Rush", 4, .54f, .75f, .37f, .69f),
            new Boss(TrackTheme.RobotFactory, "Axle Nine",   5, .64f, .45f, .72f, .26f),
            new Boss(TrackTheme.Volcano,     "Cinder",      5, .38f, .88f, .27f, .58f),
            new Boss(TrackTheme.Forest,      "Briar",       3, .52f, .56f, .51f, .35f),
            new Boss(TrackTheme.Dunes,       "Sirocco",     1, .32f, .76f, .46f, .74f),
            new Boss(TrackTheme.Beach,       "Marina",      2, .59f, .58f, .48f, .55f),
            new Boss(TrackTheme.Glacier,     "Rime",        2, .66f, .39f, .77f, .17f),
            new Boss(TrackTheme.Swamp,       "Reed",        3, .25f, .73f, .52f, .44f),
            new Boss(TrackTheme.NeonCity,    "Violet",      4, .62f, .89f, .32f, .72f),
            new Boss(TrackTheme.Mine,        "Slate",       1, .45f, .50f, .69f, .33f),
            new Boss(TrackTheme.Farm,        "Copper",      5, .40f, .72f, .35f, .66f),
            new Boss(TrackTheme.Mesa,        "Flint",       5, .29f, .80f, .41f, .61f),
            new Boss(TrackTheme.Riverside,   "Dijla",       3, .60f, .59f, .61f, .42f)
        };

        internal const int FirstWinPoints = 150;
        static readonly Boss[] ByLevel = new Boss[Levels.All.Length];

        internal static Boss For(int level)
        {
            return ByLevel[level] ?? (ByLevel[level] = For(Levels.All[level].MakeDef().Theme));
        }

        internal static Boss For(TrackTheme theme)
        {
            foreach (var boss in Champions)
                if (boss.Theme == theme) return boss;
            throw new System.InvalidOperationException("Missing champion for " + theme);
        }

        // Use garage machines with real handling and abilities. A win never spends coins
        // or changes the player's pick. Each course awards its own first-win bonus.
        internal static MachineId Prize(int level)
        {
            var course = Levels.All[level];
            switch (course.Vehicle)
            {
                case VehicleType.Plane: return For(level).Theme == TrackTheme.SunnyMeadow ? MachineId.SportJet : MachineId.Helicopter;
                case VehicleType.Tank: return MachineId.RaceTank;
                case VehicleType.Bike:
                    return For(level).Theme == TrackTheme.SunnyMeadow || For(level).Theme == TrackTheme.Swamp
                        ? MachineId.Snowmobile : MachineId.Superbike;
                case VehicleType.Speedboat: return MachineId.Hydrofoil;
                case VehicleType.Boat: return course.Name == "Candy Bay" ? MachineId.Airboat : MachineId.Quffa;
            }
            switch (For(level).Theme)
            {
                case TrackTheme.SunnyMeadow: return course.Name == "Sunny Meadow" ? MachineId.Kart : MachineId.Hypercar;
                case TrackTheme.CandyCanyon: return course.Name == "Candy Canyon" ? MachineId.IceVan : MachineId.Kart;
                case TrackTheme.RobotFactory: return course.Name == "Robot Factory" ? MachineId.MonsterTruck : MachineId.Hypercar;
                case TrackTheme.Volcano:
                case TrackTheme.Dunes:
                case TrackTheme.Mine: return MachineId.MonsterTruck;
                case TrackTheme.Farm:
                case TrackTheme.Riverside: return MachineId.TukTuk;
                case TrackTheme.Glacier: return MachineId.IceVan;
                case TrackTheme.Forest: return MachineId.Kart;
                default: return MachineId.Hypercar;
            }
        }

        static string Key(int level) => "cr_boss_win_" + level;
        internal static bool Cleared(int level) => PlayerPrefs.GetInt(Key(level),0) != 0;

        // Keep reward eligibility independent of storage so the test player can check both
        // outcomes without touching an existing garage, wallet or campaign.
        internal static void Score(RaceReport report, bool cleared, bool owned)
        {
            bool win = report.Mode == RaceMode.Boss && report.PlayerFinished && report.PlayerPlace == 1;
            report.BossVehicleWon = win && !owned;
            report.Points.Boss = win && !cleared ? FirstWinPoints : 0;
        }

        internal static void Settle(RaceReport report, bool automated)
        {
            var id = Prize(report.LevelIndex);
            Score(report, !automated && Cleared(report.LevelIndex), !automated && Machines.Owns(id));
            if (automated || AutoShot.SuppressSaves) return;
            if (report.BossVehicleWon) Machines.Award(id);
            if (report.Points.Boss > 0) PlayerPrefs.SetInt(Key(report.LevelIndex),1);
            // Wallet.Add saves the bonus, ownership and clear flag in one flush.
            Wallet.Add(report.Points.Total);
        }
    }
}

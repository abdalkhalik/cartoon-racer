using System;
using UnityEngine;

namespace CartoonRacer
{
    // Read the existing trophies directly. Opening a 1.5 profile never writes back old awards.
    internal static class Career
    {
        const string WeekKey = "cr_week_medal";
        const string WinsKey = "cr_week_count";
        internal static int WeekAt(DateTime utc) => (int)((utc - new DateTime(2024,1,1,0,0,0,DateTimeKind.Utc)).TotalDays / 7);
        internal static int Week => WeekAt(DateTime.UtcNow);
        internal static int Course(int week)
        {
            int index = (week * 11) % Levels.All.Length;
            while (index > 0 && (Levels.All[index].Battle || !Levels.IsUnlocked(index))) --index;
            return index;
        }

        static int startWeek = -1, startLevel = -1;
        internal static void Begin()
        {
            startWeek = Week;
            startLevel = Course(startWeek);
        }
        internal static bool Medal => PlayerPrefs.GetInt(WeekKey,-1) >= Week;
        internal static int Medals => PlayerPrefs.GetInt(WinsKey);
        internal static bool Gold => Medals > 0 || Stars.Total >= 12;
        internal static string Target => Week % 3 == 0 ? "Win the race" : Week % 3 == 1 ?
            "Finish in the top two" : "Finish with at least 3 coins";
        internal static bool Meets(RaceReport r, int week) => r.Mode == RaceMode.Single && r.PlayerFinished &&
            week == startWeek && r.LevelIndex == startLevel && r.PlayerPlace > 0 &&
            (week % 3 == 0 ? r.PlayerPlace == 1 : week % 3 == 1 ? r.PlayerPlace <= 2 : r.CoinsCollected >= 3);

        internal static bool Award(RaceReport report)
        {
            int week = Week;
            if (Medal || !Meets(report,week)) return false;
            PlayerPrefs.SetInt(WeekKey,week);
            PlayerPrefs.SetInt(WinsKey,Medals+1);
            PlayerPrefs.Save();
            return true;
        }
        internal static (int wins,int bosses,int cups) Counts()
        {
            int wins=0, bosses=0, cups=0;
            for (int i=0; i<Levels.All.Length; i++)
            {
                if (Stars.HasWin(i)) wins++;
                if (BossBattles.Cleared(i)) bosses++;
            }
            for (int i=0; i<Cups.All.Length; i++) if (Cups.BestPlace(i)==1) cups++;
            return (wins,bosses,cups);
        }

        internal static string Collection()
        {
            var (wins,bosses,cups)=Counts();
            string Count(int n,string singular,string plural) => n+" "+(n==1 ? singular : plural);
            return Count(wins,"win","wins")+"     /     "+Count(bosses,"boss","bosses")+"     /     "+
                   Count(cups,"cup","cups")+"     /     "+Count(Medals,"medal","medals");
        }
    }
}

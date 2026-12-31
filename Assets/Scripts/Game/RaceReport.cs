using System.Collections.Generic;

namespace CartoonRacer
{
    /// <summary>Which gameplay mode launched the current or last race.</summary>
    public enum RaceMode
    {
        Single = 0,
        Cup = 1,
        Daily = 2,
        Knockout = 3,
        Relay = 4,
        Boss = 5,
        Event = 6
    }

    /// <summary>One row in the finishing order of a completed race or battle.</summary>
    public struct RaceFinishEntry
    {
        public int Place;       // 1-based finishing position
        public string RiderId;
        public string Name;
        public float Time;      // finish time in seconds
        public bool IsPlayer;
        public int PaintIndex;
    }

    /// <summary>Points earned from one race or battle, broken down by source.</summary>
    public struct RacePointsBreakdown
    {
        public int Place;       // position bonus (120 / 80 / 50 / 25)
        public int Coins;       // collected coins * 5
        public int Unlock;      // first-time campaign level unlock bonus (100 or 0)
        public int Stars;       // bonus points for stars (0 unless star rewards pay points)
        public int Duel;        // rival duel victory bonus (40 or 0)
        public int Daily;       // daily challenge reward when newly claimed
        public int Cup;         // cup finish reward paid after the final race of a cup

        public int Boss;         // first win on this boss course

        public int Total
        {
            get { return Place + Coins + Unlock + Stars + Duel + Daily + Cup + Boss; }
        }
    }

    /// <summary>
    /// Plain summary filled once at the end of every race and battle, stored on
    /// <see cref="GameDirector.LastReport"/> and broadcast via <see cref="GameDirector.OnReport"/>
    /// immediately before the results screen opens.
    /// </summary>
    public class RaceReport
    {
        public RaceMode Mode;
        public string CourseName;
        public int LevelIndex;
        public bool IsBattle;

        public readonly List<RaceFinishEntry> Order = new List<RaceFinishEntry>(8);

        public int PlayerPlace;
        public bool PlayerFinished;
        public bool BossVehicleWon;
        public bool BossRunnerUpFinished;
        public float PlayerTime;
        public float BestLap;
        public int CoinsCollected;
        public bool UnlockedNextLevel;
        public bool CanAdvanceLevel;

        public LevelGoal Goal;
        public int StarsBeforeMask;
        public int StarsEarnedMask;
        public int StarsNewMask;
        public int StarsAfterMask;
        public int StarsEarnedCount;
        public int StarsNewCount;
        public int TotalStars;
        public int MaxStars;

        public int StuntScore;

        public RacePointsBreakdown Points;

        // Rival duel result
        public bool HasDuel;
        public string DuelRivalId = "";
        public string DuelRivalName = "";
        public int DuelRivalPlace;
        public bool DuelWon;
        public int DuelRewardPoints;
        public int DuelTotalWins;
        public int DuelTotalLosses;

        // Daily challenge evaluation
        public bool HasDailyEvaluation;
        public DailyChallengeInfo DailyChallenge;
        public DailyEvaluation DailyEvaluation;

        // Cup progress and completion
        public bool IsCupRace;
        public int CupIndex = -1;
        public string CupName = "";
        public int CupRaceIndex = -1;
        public int CupRaceCount;
        public readonly List<CupStanding> CupStandingsBefore = new List<CupStanding>(8);
        public readonly List<CupStanding> CupStandingsAfter = new List<CupStanding>(8);
        public bool CupFinished;
        public CupFinishResult CupResult;
    }
}

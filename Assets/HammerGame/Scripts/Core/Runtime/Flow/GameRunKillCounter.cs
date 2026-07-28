using System;

namespace HammerGame.Core.Flow
{
    public static class GameRunKillCounter
    {
        public static event Action EnemyDefeated;
        public static event Action KillCountsChanged;

        public static int ConfirmedKills { get; private set; }
        public static int CurrentStageKills { get; private set; }

        public static void BeginRun()
        {
            ConfirmedKills = 0;
            CurrentStageKills = 0;
            KillCountsChanged?.Invoke();
        }

        public static void RecordEnemyDefeated()
        {
            CurrentStageKills++;
            KillCountsChanged?.Invoke();
            EnemyDefeated?.Invoke();
        }

        public static void CommitStageClear()
        {
            ConfirmedKills += CurrentStageKills;
            CurrentStageKills = 0;
            KillCountsChanged?.Invoke();
        }

        public static void ResetCurrentStage()
        {
            CurrentStageKills = 0;
            KillCountsChanged?.Invoke();
        }
    }
}

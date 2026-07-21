namespace HammerGame.Core.Flow
{
    public static class GameRunKillCounter
    {
        public static int ConfirmedKills { get; private set; }
        public static int CurrentStageKills { get; private set; }

        public static void BeginRun()
        {
            ConfirmedKills = 0;
            CurrentStageKills = 0;
        }

        public static void RecordEnemyDefeated()
        {
            CurrentStageKills++;
        }

        public static void CommitStageClear()
        {
            ConfirmedKills += CurrentStageKills;
            CurrentStageKills = 0;
        }

        public static void ResetCurrentStage()
        {
            CurrentStageKills = 0;
        }
    }
}

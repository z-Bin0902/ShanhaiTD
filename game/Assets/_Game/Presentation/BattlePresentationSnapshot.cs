using System;
using ShanhaiTD.Battle;

namespace ShanhaiTD.Presentation
{
    public readonly struct BattlePresentationSnapshot
    {
        public BattlePresentationSnapshot(long tick, bool isPaused, int speedMultiplier)
        {
            Tick = tick;
            IsPaused = isPaused;
            SpeedMultiplier = speedMultiplier;
        }

        public long Tick { get; }

        public bool IsPaused { get; }

        public int SpeedMultiplier { get; }

        public static BattlePresentationSnapshot Capture(BattleSession session)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            return new BattlePresentationSnapshot(
                session.CurrentTick,
                session.Clock.IsPaused,
                (int)session.Clock.Speed);
        }
    }
}

using System;
using ShanhaiTD.Battle;
using ShanhaiTD.Content;
using UnityEngine;

namespace ShanhaiTD.Presentation
{
    public enum BattlefieldPopupStyle
    {
        BountyGold = 0,
        EarlyWaveBonus = 1,
        ArmorBreak = 2,
        SkillBanner = 3,
        GateLeak = 4
    }

    /// <summary>
    /// Lightweight zero-allocation floating text cue emitted by <see cref="FirstBattleController"/>
    /// and rendered by <c>BattlefieldCanvasView</c> above the battlefield viewport.
    /// </summary>
    public readonly struct BattlefieldPopupCue
    {
        private BattlefieldPopupCue(
            Vector2 viewportPoint,
            string text,
            BattlefieldPopupStyle style)
        {
            ViewportPoint = viewportPoint;
            Text = text ?? string.Empty;
            Style = style;
        }

        /// <summary>Viewport anchor in normalized uGUI space (X: 0..1 left-to-right, Y: 0..1 bottom-to-top).</summary>
        public Vector2 ViewportPoint { get; }

        public string Text { get; }

        public BattlefieldPopupStyle Style { get; }

        public static BattlefieldPopupCue AtViewport(Vector2 viewportPoint, string text, BattlefieldPopupStyle style) =>
            new BattlefieldPopupCue(viewportPoint, text, style);

        public static BattlefieldPopupCue AtMap(NormalizedPoint mapPoint, string text, BattlefieldPopupStyle style) =>
            new BattlefieldPopupCue(new Vector2(mapPoint.X, 1f - mapPoint.Y), text, style);
    }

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

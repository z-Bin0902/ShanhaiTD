using System.Collections.Generic;
using NUnit.Framework;
using ShanhaiTD.Battle;
using ShanhaiTD.Core;

namespace ShanhaiTD.Tests.EditMode
{
    public sealed class FoundationTests
    {
        [Test]
        public void Clock_SixtyFramesAtSixtyHertz_ProducesThirtyTicks()
        {
            var clock = new BattleClock();
            var produced = 0;

            for (var frame = 0; frame < 60; frame++)
            {
                produced += clock.Advance(1d / 60d);
            }

            Assert.That(produced, Is.EqualTo(30));
            Assert.That(clock.TickCount, Is.EqualTo(30));
        }

        [Test]
        public void Clock_Pause_DoesNotAccumulateTime()
        {
            var clock = new BattleClock();
            clock.SetPaused(true);

            Assert.That(clock.Advance(10d), Is.Zero);
            Assert.That(clock.TickCount, Is.Zero);

            clock.SetPaused(false);
            Assert.That(clock.Advance(BattleClock.SecondsPerTick), Is.EqualTo(1));
        }

        [Test]
        public void Clock_TwoX_ProducesTwiceTheTicks()
        {
            var clock = new BattleClock();
            clock.SetSpeed(BattleSpeed.TwoX);
            var produced = 0;

            for (var frame = 0; frame < 30; frame++)
            {
                produced += clock.Advance(1d / 60d);
            }

            Assert.That(produced, Is.EqualTo(30));
        }

        [Test]
        public void Clock_CatchUpCap_DropsExcessWholeTicks()
        {
            var clock = new BattleClock(maxCatchUpSteps: 4);

            Assert.That(clock.Advance(1d), Is.EqualTo(4));
            Assert.That(clock.DroppedTickCount, Is.EqualTo(26));
            Assert.That(clock.Advance(0d), Is.Zero);
        }

        [Test]
        public void SeededRandom_SameSeed_HasSameSequence()
        {
            var first = new SeededRandom(0xC0FFEEu);
            var second = new SeededRandom(0xC0FFEEu);

            for (var index = 0; index < 256; index++)
            {
                Assert.That(first.NextUInt(), Is.EqualTo(second.NextUInt()));
            }
        }

        [Test]
        public void CommandQueue_IsFifo()
        {
            var order = new List<int>();
            var session = new BattleSession(seed: 1u);
            session.Enqueue(new RecordingCommand(1, order));
            session.Enqueue(new RecordingCommand(2, order));
            session.Enqueue(new RecordingCommand(3, order));

            session.Advance(BattleClock.SecondsPerTick);

            Assert.That(order, Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(session.Commands.Count, Is.Zero);
        }

        [Test]
        public void CommandsEnqueuedDuringATick_WaitUntilTheNextTick()
        {
            var order = new List<int>();
            var session = new BattleSession(seed: 1u);
            session.Enqueue(new EnqueueingCommand(order));

            session.Advance(BattleClock.SecondsPerTick);

            Assert.That(order, Is.EqualTo(new[] { 1 }));
            Assert.That(session.Commands.Count, Is.EqualTo(1));

            session.Advance(BattleClock.SecondsPerTick);

            Assert.That(order, Is.EqualTo(new[] { 1, 2 }));
            Assert.That(session.Commands.Count, Is.Zero);
        }

        [Test]
        public void Sessions_WithTheSameSeedAndCommands_ProduceTheSameRandomEvents()
        {
            var first = new BattleSession(seed: 0x51A7u);
            var second = new BattleSession(seed: 0x51A7u);

            for (var index = 0; index < 32; index++)
            {
                first.Enqueue(new PublishRandomCommand());
                second.Enqueue(new PublishRandomCommand());
            }

            first.Advance(BattleClock.SecondsPerTick);
            second.Advance(BattleClock.SecondsPerTick);

            var firstEvents = first.Events.Drain();
            var secondEvents = second.Events.Drain();
            Assert.That(firstEvents.Length, Is.EqualTo(secondEvents.Length));

            for (var index = 0; index < firstEvents.Length; index++)
            {
                Assert.That(firstEvents[index].Sequence, Is.EqualTo(secondEvents[index].Sequence));
                Assert.That(firstEvents[index].Tick, Is.EqualTo(secondEvents[index].Tick));
                Assert.That(firstEvents[index].Payload.GetType(), Is.EqualTo(secondEvents[index].Payload.GetType()));

                if (firstEvents[index].Payload is RandomValueEvent firstRandom)
                {
                    var secondRandom = (RandomValueEvent)secondEvents[index].Payload;
                    Assert.That(firstRandom.Value, Is.EqualTo(secondRandom.Value));
                }
            }
        }

        [Test]
        public void EventBuffers_PreserveOrder_ClearAndStaySessionLocal()
        {
            var first = new BattleSession(seed: 1u);
            var second = new BattleSession(seed: 1u);
            first.Publish(new TaggedEvent("first"));
            first.Publish(new TaggedEvent("second"));
            second.Publish(new TaggedEvent("other-session"));

            var drained = first.Events.Drain();

            Assert.That(((TaggedEvent)drained[0].Payload).Tag, Is.EqualTo("first"));
            Assert.That(((TaggedEvent)drained[1].Payload).Tag, Is.EqualTo("second"));
            Assert.That(drained[0].Sequence, Is.LessThan(drained[1].Sequence));
            Assert.That(first.Events.Count, Is.Zero);
            Assert.That(second.Events.Count, Is.EqualTo(1));

            second.Events.Clear();
            Assert.That(second.Events.Count, Is.Zero);
        }

        [Test]
        public void Session_RunsSixHundredTicksWithoutException()
        {
            var session = new BattleSession(seed: 42u);

            Assert.DoesNotThrow(() =>
            {
                for (var tick = 0; tick < 600; tick++)
                {
                    Assert.That(session.Advance(BattleClock.SecondsPerTick), Is.EqualTo(1));
                }
            });

            Assert.That(session.CurrentTick, Is.EqualTo(600));
            Assert.That(session.Clock.TickCount, Is.EqualTo(600));
        }

        private sealed class RecordingCommand : IBattleCommand
        {
            private readonly int _value;
            private readonly List<int> _order;

            public RecordingCommand(int value, List<int> order)
            {
                _value = value;
                _order = order;
            }

            public CommandResult Execute(BattleSession session)
            {
                _order.Add(_value);
                return CommandResult.Success;
            }
        }

        private sealed class EnqueueingCommand : IBattleCommand
        {
            private readonly List<int> _order;

            public EnqueueingCommand(List<int> order)
            {
                _order = order;
            }

            public CommandResult Execute(BattleSession session)
            {
                _order.Add(1);
                session.Enqueue(new RecordingCommand(2, _order));
                return CommandResult.Success;
            }
        }

        private sealed class PublishRandomCommand : IBattleCommand
        {
            public CommandResult Execute(BattleSession session)
            {
                session.Publish(new RandomValueEvent(session.Random.NextUInt()));
                return CommandResult.Success;
            }
        }

        private sealed class RandomValueEvent : IBattleEvent
        {
            public RandomValueEvent(uint value)
            {
                Value = value;
            }

            public uint Value { get; }
        }

        private sealed class TaggedEvent : IBattleEvent
        {
            public TaggedEvent(string tag)
            {
                Tag = tag;
            }

            public string Tag { get; }
        }
    }
}

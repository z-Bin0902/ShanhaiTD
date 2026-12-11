using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using ShanhaiTD.Core;

namespace ShanhaiTD.Battle
{
    public enum BattleSpeed
    {
        OneX = 1,
        TwoX = 2
    }

    /// <summary>Converts wall-clock deltas into deterministic 30 Hz simulation steps.</summary>
    public sealed class BattleClock
    {
        public const int TicksPerSecond = 30;
        public const double SecondsPerTick = 1d / TicksPerSecond;
        private const double StepEpsilon = 1e-10;

        private double _accumulatedSeconds;

        public BattleClock(int maxCatchUpSteps = 8)
        {
            if (maxCatchUpSteps <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxCatchUpSteps));
            }

            MaxCatchUpSteps = maxCatchUpSteps;
            Speed = BattleSpeed.OneX;
        }

        public int MaxCatchUpSteps { get; }

        public BattleSpeed Speed { get; private set; }

        public bool IsPaused { get; private set; }

        public long TickCount { get; private set; }

        public long DroppedTickCount { get; private set; }

        /// <summary>Sub-tick fractional progress in [0, 1) for smooth 60/120 Hz presentation interpolation.</summary>
        public float InterpolationAlpha => IsPaused
            ? 0f
            : (float)Math.Max(0d, Math.Min(1d, _accumulatedSeconds / SecondsPerTick));

        public int Advance(double elapsedSeconds)
        {
            if (double.IsNaN(elapsedSeconds) || double.IsInfinity(elapsedSeconds) || elapsedSeconds < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));
            }

            if (IsPaused || elapsedSeconds == 0d)
            {
                return 0;
            }

            _accumulatedSeconds += elapsedSeconds * (int)Speed;
            var dueTicks = (long)Math.Floor((_accumulatedSeconds + StepEpsilon) / SecondsPerTick);
            if (dueTicks <= 0)
            {
                return 0;
            }

            // Consume every whole interval. Work above the cap is deliberately dropped so a
            // stalled frame cannot create an unbounded catch-up spiral on a mobile device.
            _accumulatedSeconds -= dueTicks * SecondsPerTick;
            if (_accumulatedSeconds < 0d && _accumulatedSeconds > -StepEpsilon)
            {
                _accumulatedSeconds = 0d;
            }

            var executedTicks = (int)Math.Min(dueTicks, MaxCatchUpSteps);
            TickCount += executedTicks;
            DroppedTickCount += dueTicks - executedTicks;
            return executedTicks;
        }

        public void SetPaused(bool paused) => IsPaused = paused;

        public void DiscardAccumulatedStep() => _accumulatedSeconds = 0d;

        public void Reset()
        {
            _accumulatedSeconds = 0d;
            TickCount = 0;
            DroppedTickCount = 0;
            IsPaused = false;
            Speed = BattleSpeed.OneX;
        }

        public void SetSpeed(BattleSpeed speed)
        {
            if (speed != BattleSpeed.OneX && speed != BattleSpeed.TwoX)
            {
                throw new ArgumentOutOfRangeException(nameof(speed));
            }

            Speed = speed;
        }
    }

    public readonly struct CommandResult : IEquatable<CommandResult>
    {
        private CommandResult(bool isSuccess, string errorCode, string message)
        {
            IsSuccess = isSuccess;
            ErrorCode = errorCode ?? string.Empty;
            Message = message ?? string.Empty;
        }

        public static CommandResult Success => new CommandResult(true, string.Empty, string.Empty);

        public bool IsSuccess { get; }

        public string ErrorCode { get; }

        public string Message { get; }

        public static CommandResult Failure(string errorCode, string message = "")
        {
            if (string.IsNullOrWhiteSpace(errorCode))
            {
                throw new ArgumentException("A failed command requires an error code.", nameof(errorCode));
            }

            return new CommandResult(false, errorCode, message);
        }

        public bool Equals(CommandResult other) => IsSuccess == other.IsSuccess
            && string.Equals(ErrorCode, other.ErrorCode, StringComparison.Ordinal)
            && string.Equals(Message, other.Message, StringComparison.Ordinal);

        public override bool Equals(object obj) => obj is CommandResult other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = IsSuccess ? 1 : 0;
                hash = (hash * 397) ^ (ErrorCode == null ? 0 : ErrorCode.GetHashCode());
                hash = (hash * 397) ^ (Message == null ? 0 : Message.GetHashCode());
                return hash;
            }
        }
    }

    public interface IBattleCommand
    {
        CommandResult Execute(BattleSession session);
    }

    public sealed class BattleCommandQueue
    {
        private readonly Queue<IBattleCommand> _commands = new Queue<IBattleCommand>();

        public int Count => _commands.Count;

        public void Enqueue(IBattleCommand command)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            _commands.Enqueue(command);
        }

        public bool TryDequeue(out IBattleCommand command)
        {
            if (_commands.Count == 0)
            {
                command = null;
                return false;
            }

            command = _commands.Dequeue();
            return true;
        }

        public void Clear() => _commands.Clear();
    }

    public interface IBattleEvent
    {
    }

    public readonly struct BattleEventEnvelope
    {
        public BattleEventEnvelope(long sequence, long tick, IBattleEvent payload)
        {
            Sequence = sequence;
            Tick = tick;
            Payload = payload ?? throw new ArgumentNullException(nameof(payload));
        }

        public long Sequence { get; }

        public long Tick { get; }

        public IBattleEvent Payload { get; }
    }

    public sealed class BattleEventBuffer
    {
        private readonly List<BattleEventEnvelope> _events = new List<BattleEventEnvelope>();
        private readonly ReadOnlyCollection<BattleEventEnvelope> _readOnlyEvents;
        private long _nextSequence = 1;

        public BattleEventBuffer()
        {
            _readOnlyEvents = _events.AsReadOnly();
        }

        public int Count => _events.Count;

        public IReadOnlyList<BattleEventEnvelope> Events => _readOnlyEvents;

        public BattleEventEnvelope Publish(long tick, IBattleEvent payload)
        {
            if (tick < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(tick));
            }

            var envelope = new BattleEventEnvelope(_nextSequence++, tick, payload);
            _events.Add(envelope);
            return envelope;
        }

        public BattleEventEnvelope[] Drain()
        {
            if (_events.Count == 0)
            {
                return Array.Empty<BattleEventEnvelope>();
            }

            var drained = _events.ToArray();
            _events.Clear();
            return drained;
        }

        public void Clear() => _events.Clear();
    }

    public sealed class CommandProcessedEvent : IBattleEvent
    {
        public CommandProcessedEvent(IBattleCommand command, CommandResult result)
        {
            Command = command ?? throw new ArgumentNullException(nameof(command));
            Result = result;
        }

        public IBattleCommand Command { get; }

        public CommandResult Result { get; }
    }

    /// <summary>Owns all mutable state for one isolated battle simulation.</summary>
    public sealed class BattleSession
    {
        private ulong _nextEntityValue = 1;

        public BattleSession(uint seed, int maxCatchUpSteps = 8)
        {
            Clock = new BattleClock(maxCatchUpSteps);
            Random = new SeededRandom(seed);
            Commands = new BattleCommandQueue();
            Events = new BattleEventBuffer();
        }

        public BattleClock Clock { get; }

        public SeededRandom Random { get; }

        public BattleCommandQueue Commands { get; }

        public BattleEventBuffer Events { get; }

        public long CurrentTick { get; private set; }

        public EntityId CreateEntityId()
        {
            if (_nextEntityValue == 0)
            {
                throw new InvalidOperationException("The session exhausted its entity id space.");
            }

            return new EntityId(_nextEntityValue++);
        }

        public void Enqueue(IBattleCommand command) => Commands.Enqueue(command);

        public BattleEventEnvelope Publish(IBattleEvent payload) => Events.Publish(CurrentTick, payload);

        public int Advance(double elapsedSeconds)
        {
            var steps = Clock.Advance(elapsedSeconds);
            var firstTick = Clock.TickCount - steps + 1;
            for (var offset = 0; offset < steps; offset++)
            {
                CurrentTick = firstTick + offset;
                ExecuteCommandsQueuedForTick();
            }

            return steps;
        }

        private void ExecuteCommandsQueuedForTick()
        {
            // Snapshot the count: commands produced by a command execute on the next tick.
            var commandCount = Commands.Count;
            for (var index = 0; index < commandCount; index++)
            {
                if (!Commands.TryDequeue(out var command))
                {
                    throw new InvalidOperationException("Command queue changed during deterministic processing.");
                }

                var result = command.Execute(this);
                Events.Publish(CurrentTick, new CommandProcessedEvent(command, result));
            }
        }
    }
}

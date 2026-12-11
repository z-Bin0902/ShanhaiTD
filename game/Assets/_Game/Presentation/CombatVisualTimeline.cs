using System;
using System.Collections.Generic;
using ShanhaiTD.Battle;
using ShanhaiTD.Content;
using ShanhaiTD.Core;

namespace ShanhaiTD.Presentation
{
    /// <summary>Presentation-only clock. Rules remain deterministic and apply damage on their tick.</summary>
    public sealed class CombatVisualTimeline
    {
        private sealed class Shot
        {
            public PrototypeCombatEvent Fired;
            public double ReleaseAt;
            public double ImpactAt = double.PositiveInfinity;
            public bool Released;
        }

        private sealed class Contact
        {
            public PrototypeCombatEvent Event;
            public Shot Shot;
            public double ReadyAt;
        }

        private readonly List<Shot> _shots = new List<Shot>();
        private readonly List<Contact> _contacts = new List<Contact>();
        private readonly HashSet<EntityId> _waitingTargets = new HashSet<EntityId>();

        public int PendingCount => _shots.Count + _contacts.Count;

        // Also used by the authored enemy swipe: one shared contact boundary.
        public const double EnemyContactDelay = 0.12d;

        public static float AttackDuration(TowerArchetype kind) =>
            kind == TowerArchetype.JiNu ? 0.30f : kind == TowerArchetype.SheBing ? 0.28f : 0.60f;

        public static float ReleasePhase(TowerArchetype kind) =>
            kind == TowerArchetype.JiNu ? 0.46f : kind == TowerArchetype.SuiHuo ? 0.52f :
            kind == TowerArchetype.SiLing ? 0.54f : 0.42f;

        public static float FlightDuration(TowerArchetype kind) =>
            kind == TowerArchetype.JiNu ? 0.18f : kind == TowerArchetype.SuiHuo ? 0.24f :
            kind == TowerArchetype.SiLing ? 0.22f : 0f;

        public void Enqueue(PrototypeCombatEvent combatEvent, double now)
        {
            if (combatEvent.Kind == PrototypeCombatEventKind.TowerFired && combatEvent.TowerKind.HasValue)
            {
                var kind = combatEvent.TowerKind.Value;
                _shots.Add(new Shot { Fired = combatEvent,
                    ReleaseAt = now + AttackDuration(kind) * ReleasePhase(kind) });
                return;
            }
            var guardContact = combatEvent.Kind == PrototypeCombatEventKind.SoldierHit ||
                               combatEvent.Kind == PrototypeCombatEventKind.SoldierDied;
            if (!guardContact && combatEvent.Kind != PrototypeCombatEventKind.EnemyHit &&
                combatEvent.Kind != PrototypeCombatEventKind.EnemyDied)
            {
                return;
            }

            Shot shot = null;
            if (!guardContact && combatEvent.TowerKind.HasValue)
            {
                // Every splash contact shares the actual release/arrival of its one shot.
                for (var i = _shots.Count - 1; i >= 0; i--)
                {
                    var candidate = _shots[i];
                    if (candidate.Fired.TickNumber == combatEvent.TickNumber &&
                        candidate.Fired.TowerSiteIndex == combatEvent.TowerSiteIndex)
                    {
                        shot = candidate;
                        break;
                    }
                }
            }
            var guardThrust = !combatEvent.TowerKind.HasValue &&
                              !combatEvent.SourceEntityId.Equals(EntityId.None);
            var skyfireStrike = !combatEvent.TowerKind.HasValue &&
                                combatEvent.TowerSiteIndex == PrototypeBattle.SkyfireEventSiteTag;
            _contacts.Add(new Contact { Event = combatEvent, Shot = shot,
                ReadyAt = now + (guardContact ? EnemyContactDelay : skyfireStrike ? 0.14d : guardThrust ? 0.10d : 0d) });
        }

        /// <summary>
        /// Rules apply damage immediately; the HUD adds back contacts that have not yet
        /// been presented. This also retains a lethal target's bar until the impact,
        /// without copying or changing authoritative health or introducing another clock.
        /// </summary>
        public int GetDisplayedHealth(PrototypeEnemyState enemy)
        {
            if (enemy == null) throw new ArgumentNullException(nameof(enemy));
            // Leaked enemies leave the field alive in health terms and have no death cue.
            if (!enemy.IsAlive && enemy.Health > 0) return 0;

            var health = enemy.Health;
            foreach (var pending in _contacts)
            {
                if (pending.Event.Kind == PrototypeCombatEventKind.EnemyHit &&
                    pending.Event.TargetEntityId.Equals(enemy.Id))
                {
                    health = Math.Min(enemy.MaxHealth, health + Math.Max(0, pending.Event.Damage));
                }
            }
            return health;
        }

        public bool HasPendingTarget(EntityId id)
        {
            foreach (var contact in _contacts)
                if (contact.Event.TargetEntityId.Equals(id)) return true;
            foreach (var shot in _shots)
                if (shot.Fired.TargetEntityId.Equals(id)) return true;
            return false;
        }

        public int GetDisplayedHealth(PrototypeGuardState guard)
        {
            if (guard == null) throw new ArgumentNullException(nameof(guard));
            var health = guard.Health;
            foreach (var pending in _contacts)
                if (pending.Event.Kind == PrototypeCombatEventKind.SoldierHit &&
                    pending.Event.TargetEntityId.Equals(guard.Id))
                    health = Math.Min(guard.MaxHealth, health + Math.Max(0, pending.Event.Damage));
            return health;
        }

        public void Advance(double now, Action<PrototypeCombatEvent> release,
            Action<PrototypeCombatEvent> impact, Action<PrototypeCombatEvent> contact)
        {
            for (var i = 0; i < _shots.Count;)
            {
                var shot = _shots[i];
                if (!shot.Released && now >= shot.ReleaseAt)
                {
                    shot.Released = true;
                    // Start flight at the rendered release, including after a slow frame.
                    shot.ImpactAt = now + FlightDuration(shot.Fired.TowerKind.Value);
                    release(shot.Fired);
                }
                if (now >= shot.ImpactAt)
                {
                    impact(shot.Fired);
                    _shots.RemoveAt(i);
                }
                else i++;
            }

            _waitingTargets.Clear();
            for (var i = 0; i < _contacts.Count;)
            {
                var pending = _contacts[i];
                var id = pending.Event.TargetEntityId;
                if (_waitingTargets.Contains(id) ||
                    now < pending.ReadyAt ||
                    (pending.Shot != null && now < pending.Shot.ImpactAt))
                {
                    // Preserve logical Hit -> Death order even when a later shot is faster,
                    // or a guard deals the last blow while a projectile is still in flight.
                    _waitingTargets.Add(id);
                    i++;
                    continue;
                }
                _contacts.RemoveAt(i);
                contact(pending.Event);
            }
        }

        public void Clear()
        {
            _shots.Clear();
            _contacts.Clear();
            _waitingTargets.Clear();
        }
    }
}

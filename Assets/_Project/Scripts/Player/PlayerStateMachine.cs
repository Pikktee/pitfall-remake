using System;
using System.Collections.Generic;
using Pitfall.Player.States;

namespace Pitfall.Player
{
    /// <summary>
    /// Hält die Spieler-States, den aktuellen State und steuert Übergänge.
    /// Reine C#-Klasse (kein MonoBehaviour) – dadurch in Tests instanziierbar.
    /// </summary>
    public class PlayerStateMachine
    {
        private readonly Dictionary<PlayerStateId, PlayerState> _states = new();

        public IPlayerContext Context { get; }
        public PlayerState Current { get; private set; }
        public PlayerStateId CurrentId => Current.Id;

        /// <summary>Feuert bei jedem Wechsel mit (vorher, nachher).</summary>
        public event Action<PlayerStateId, PlayerStateId> StateChanged;

        public PlayerStateMachine(IPlayerContext context)
        {
            Context = context;
        }

        public void Register(PlayerState state)
        {
            _states[state.Id] = state;
        }

        public void Start(PlayerStateId id)
        {
            Current = _states[id];
            Current.Enter();
        }

        public void Change(PlayerStateId id)
        {
            if (Current != null && Current.Id == id)
                return;

            PlayerStateId previous = Current?.Id ?? id;
            Current?.Exit();
            Current = _states[id];
            Current.Enter();
            StateChanged?.Invoke(previous, id);
        }

        public void Tick(float dt) => Current?.Tick(dt);
        public void FixedTick(float dt) => Current?.FixedTick(dt);

        /// <summary>Baut die Standard-State-Maschine für die aktuell implementierten Mechaniken (M1).</summary>
        public static PlayerStateMachine CreateDefault(IPlayerContext context)
        {
            var machine = new PlayerStateMachine(context);
            machine.Register(new IdleState(machine));
            machine.Register(new RunState(machine));
            machine.Register(new JumpState(machine));
            machine.Register(new FallState(machine));
            machine.Register(new SwingState(machine));
            machine.Register(new ClimbState(machine));
            machine.Register(new DeadState(machine));
            return machine;
        }
    }
}

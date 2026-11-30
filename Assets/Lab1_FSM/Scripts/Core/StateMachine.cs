using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lab1.FSM
{
    /// <summary>
    /// Универсальный конечный автомат состояний (FSM) с приоритетной таблицей переходов.
    /// Переходы проверяются в порядке добавления: при одновременном выполнении нескольких условий
    /// срабатывает первый зарегистрированный переход.
    /// </summary>
    public class StateMachine
    {
        public class Transition
        {
            public IState From;
            public IState To;
            public Func<bool> Condition;
            public string Reason;
        }

        readonly Dictionary<IState, List<Transition>> transitions = new Dictionary<IState, List<Transition>>();
        readonly List<Transition> anyTransitions = new List<Transition>();
        readonly List<Transition> allTransitions = new List<Transition>();
        float enteredAt;

        public IState Current { get; private set; }
        public IState Previous { get; private set; }
        public float TimeInState => Time.time - enteredAt;
        public IReadOnlyList<Transition> AllTransitions => allTransitions;

        /// <summary>Вызывается при смене состояния: (from, to, reason).</summary>
        public event Action<IState, IState, string> StateChanged;

        public void AddTransition(IState from, IState to, Func<bool> condition, string reason)
        {
            if (!transitions.TryGetValue(from, out var list))
            {
                list = new List<Transition>();
                transitions[from] = list;
            }
            var t = new Transition { From = from, To = to, Condition = condition, Reason = reason };
            list.Add(t);
            allTransitions.Add(t);
        }

        public void AddAnyTransition(IState to, Func<bool> condition, string reason)
        {
            var t = new Transition { From = null, To = to, Condition = condition, Reason = reason };
            anyTransitions.Add(t);
            allTransitions.Add(t);
        }

        public void SetInitialState(IState state)
        {
            Current = state;
            enteredAt = Time.time;
            state.Enter();
            StateChanged?.Invoke(null, state, "начальное состояние");
        }

        public void Tick(float deltaTime)
        {
            if (Current == null) return;

            var transition = FindTransition();
            if (transition != null)
                ChangeState(transition.To, transition.Reason);

            Current.Tick(deltaTime);
        }

        Transition FindTransition()
        {
            for (int i = 0; i < anyTransitions.Count; i++)
            {
                var t = anyTransitions[i];
                if (t.To != Current && t.Condition()) return t;
            }

            if (transitions.TryGetValue(Current, out var list))
            {
                for (int i = 0; i < list.Count; i++)
                    if (list[i].Condition()) return list[i];
            }
            return null;
        }

        public void ChangeState(IState next, string reason)
        {
            if (next == null || next == Current) return;
            Previous = Current;
            Current?.Exit();
            Current = next;
            enteredAt = Time.time;
            Current.Enter();
            StateChanged?.Invoke(Previous, Current, reason);
        }
    }
}

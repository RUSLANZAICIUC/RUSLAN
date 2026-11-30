namespace Lab1.FSM
{
    /// <summary>
    /// Базовый интерфейс состояния конечного автомата.
    /// </summary>
    public interface IState
    {
        string Name { get; }
        void Enter();
        void Tick(float deltaTime);
        void Exit();
    }
}

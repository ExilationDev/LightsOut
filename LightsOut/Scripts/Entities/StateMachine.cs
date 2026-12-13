using Microsoft.Xna.Framework;

namespace LightsOut.Scripts.Entities;

public class StateMachine
{
    private readonly Enemy owner;
    public IEnemyState CurrentState { get; private set; }

    public StateMachine(Enemy owner)
    {
        this.owner = owner;
    }

    public void Initialize(IEnemyState startingState)
    {
        CurrentState = startingState;
        CurrentState?.Enter(owner);
    }

    public void ChangeState(IEnemyState newState)
    {
        if (CurrentState == newState) return;

        CurrentState?.Exit(owner);
        CurrentState = newState;
        CurrentState?.Enter(owner);
    }

    public void Update(GameTime gameTime)
    {
        CurrentState?.Update(owner, gameTime);
    }
}

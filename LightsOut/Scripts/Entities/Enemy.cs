using System.Collections.Generic;
using LightsOut.Scripts.Effects;
using LightsOut.Scripts.Pathfinding;
using LightsOut.Scripts.Physics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.Animations;
using MonoGame.Extended.Graphics;
using nkast.Aether.Physics2D.Dynamics;

namespace LightsOut.Scripts.Entities;

public class Enemy : Entity
{
    private readonly PathfindingGrid pathfindingGrid;
    private Vector2 inputMovement;
    private Vector2 prevMovement;
    private List<Vector2> currentPath = new();
    private float repathTimer;

    public Vector2 Position { get => entityPosition; set => entityPosition = value; }
    public Vector2 InputMovement { get => inputMovement; set => inputMovement = value; }
    public Entity Target { get; set; }
    public StateMachine StateMachine { get; set; }
    public AnimatedSprite AnimatedSprite { get => animatedSprite; }

    public EnemyPhysicsController enemyPhysicsController;

    public Enemy(World world, PathfindingGrid pathfindingGrid, Entity target)
    {
        Target = target;
        this.pathfindingGrid = pathfindingGrid;
        enemyPhysicsController = new EnemyPhysicsController(world, entityPosition, radius: 0.2f, colliderOffsetPixels: new Vector2(0f, -2f));
        entityPosition = enemyPhysicsController.PixelPosition;

        StateMachine = new StateMachine(this);
        StateMachine.Initialize(new IdleState());
    }

    public override void LoadContent(ContentManager content, (EntityData entityData, AnimatedSprite animatedSprite) data)
    {
        entityData = data.entityData;
        entityHealth = data.entityData.Health;
        entitySpeed = data.entityData.Speed;
        animatedSprite = data.animatedSprite;

        prevMovement = new Vector2(0, 1);
    }

    public override void Update(GameTime gameTime)
    {
        enemyPhysicsController.ApplyVelocity(NormalizeSafe(inputMovement), entitySpeed * 16 * (StateMachine.CurrentState is JumpAttackState ? 2f : 1f));
        if (inputMovement.LengthSquared() > 0) prevMovement = inputMovement;
    }

    public override void PostPhysicsUpdate(GameTime gameTime)
    {
        entityPosition = enemyPhysicsController.PixelPosition;

        StateMachine.Update(gameTime);
        UpdateAnimation();
        animatedSprite.Update(gameTime);
    }

    public override void Draw(SpriteBatch spriteBatch)
    {
        float entityFeetY = entityPosition.Y + animatedSprite.TextureRegion.Height;
        animatedSprite.Depth = DepthHelper.GetYSortDepth(entityFeetY);
        spriteBatch.Draw(animatedSprite, entityPosition);
    }

    public override void SetProgress(EntityProgress progress)
    {
        base.SetProgress(progress);
        enemyPhysicsController.Teleport(entityPosition / PixelsPerTile);
    }

    public void SetDestination(Vector2 targetWorldPos)
    {
        currentPath = pathfindingGrid.FindPath(Position, targetWorldPos);
    }

    public Vector2 FollowTarget(GameTime gameTime, float repathInterval = 0.2f, float arrivalRadius = 4f)
    {
        if (Target == null)
            return Vector2.Zero;

        repathTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (repathTimer <= 0f)
        {
            repathTimer = repathInterval;
            currentPath = pathfindingGrid.FindPath(Position, Target.entityPosition);
        }

        if (currentPath.Count == 0)
            return Vector2.Zero;

        Vector2 toWaypoint = currentPath[0] - Position;

        if (toWaypoint.LengthSquared() < arrivalRadius * arrivalRadius)
        {
            currentPath.RemoveAt(0);
            if (currentPath.Count == 0)
                return Vector2.Zero;

            toWaypoint = currentPath[0] - Position;
        }

        return toWaypoint.LengthSquared() > 1f
            ? Vector2.Normalize(toWaypoint)
            : Vector2.Zero;
    }

    public void ResetRepathTimer() => repathTimer = 0f;
    public void ClearPath() => currentPath.Clear();

    private void UpdateAnimation()
    {
        if (StateMachine.CurrentState is AttackState) return;
        if (StateMachine.CurrentState is JumpAttackState jumpAttackState && jumpAttackState.isAttacking) return;

        bool isMoving = inputMovement.LengthSquared() > 0;
        Vector2 dir = isMoving ? inputMovement : prevMovement;

        animatedSprite.Effect = dir.X < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

        string action = isMoving ? "walk" : "idle";
        string facing = dir.Y switch
        {
            > 0.5f => "back",
            < -0.5f => "front",
            _ => "side"
        };

        string nextAnimation = $"{action}_{facing}";
        if (currentAnimation != nextAnimation)
        {
            currentAnimation = nextAnimation;
            animatedSprite.SetAnimation(nextAnimation);
        }
    }

    public IEnemyState CreateAttackState()
    {
        return entityData.AttackType switch
        {
            AttackType.Jump => new JumpAttackState(),
            _ => new AttackState()
        };
    }

    Vector2 NormalizeSafe(Vector2 pos)
    {
        // this is to prevent NaN values
        if (pos == Vector2.Zero) return Vector2.Zero;
        pos.Normalize();
        return pos;
    }
}

public class IdleState : IEnemyState
{
    public void Enter(Enemy enemy)
    {
        enemy.InputMovement = Vector2.Zero;
    }

    public void Update(Enemy enemy, GameTime gameTime)
    {
        if (enemy.Target != null && Vector2.Distance(enemy.Position, enemy.Target.entityPosition) <= 200f)
        {
            enemy.StateMachine.ChangeState(new ChaseState());
        }
    }

    public void Exit(Enemy enemy) { }
}

public class ChaseState : IEnemyState
{
    public void Enter(Enemy enemy) => enemy.ResetRepathTimer();

    public void Update(Enemy enemy, GameTime gameTime)
    {
        if (enemy.Target == null)
        {
            enemy.StateMachine.ChangeState(new IdleState());
            return;
        }

        float dist = Vector2.Distance(enemy.Position, enemy.Target.entityPosition);

        if (dist > 150f)
        {
            enemy.StateMachine.ChangeState(new IdleState());
            return;
        }

        if (dist <= 32f)
        {
            enemy.StateMachine.ChangeState(enemy.CreateAttackState());
            return;
        }

        enemy.InputMovement = enemy.FollowTarget(gameTime);
    }

    public void Exit(Enemy enemy)
    {
        enemy.ClearPath();
    }
}

public class AttackState : IEnemyState
{
    private Enemy enemy;
    private float cooldownTimer;
    private bool hasDealtDamage;
    public bool isAttacking;
    private IAnimationController activeController;

    private const int HitFrameIndex = 3;

    public void Enter(Enemy enemy)
    {
        this.enemy = enemy;
        enemy.InputMovement = Vector2.Zero;
        cooldownTimer = 0f;
        isAttacking = false;
    }

    public void Update(Enemy enemy, GameTime gameTime)
    {
        if (enemy.Target == null)
        {
            enemy.StateMachine.ChangeState(new IdleState());
            return;
        }

        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        if (isAttacking)
        {
            IAnimationController controller = enemy.AnimatedSprite.Controller;

            if (!hasDealtDamage && activeController != null && controller.CurrentFrame == HitFrameIndex)
            {
                hasDealtDamage = true;
                // deal damage
            }

            return;
        }

        if (Vector2.Distance(enemy.Position, enemy.Target.entityPosition) > enemy.entityData.AttackRange)
        {
            enemy.StateMachine.ChangeState(new ChaseState());
            return;
        }

        cooldownTimer -= dt;
        if (cooldownTimer <= 0f)
        {
            StartAttack(enemy);
        }
    }

    public void StartAttack(Enemy enemy)
    {
        isAttacking = true;
        hasDealtDamage = false;

        activeController = enemy.AnimatedSprite.SetAnimation("attack");
        activeController.OnAnimationEvent += OnAttackAnimationEvent;
    }

    private void OnAttackAnimationEvent(IAnimationController sender, AnimationEventTrigger trigger)
    {
        if (trigger == AnimationEventTrigger.AnimationCompleted)
        {
            sender.OnAnimationEvent -= OnAttackAnimationEvent;
            isAttacking = false;
            cooldownTimer = enemy.entityData.AttackCooldown;
        }
    }

    public void Exit(Enemy enemy)
    {
        if (activeController != null)
        {
            activeController.OnAnimationEvent -= OnAttackAnimationEvent;
            activeController = null;
        }
        isAttacking = false;
    }
}

public class JumpAttackState : IEnemyState
{
    private enum JumpPhase
    {
        Cooldown,
        Telegraph,
        Jumping
    }

    private Enemy enemy;
    private JumpPhase jumpPhase;
    private float cooldownTimer;
    private Vector2 jumpDirection;
    private IAnimationController activeController;

    public bool isAttacking => jumpPhase == JumpPhase.Jumping;

    public void Enter(Enemy enemy)
    {
        this.enemy = enemy;
        enemy.InputMovement = Vector2.Zero;
    }

    public void Update(Enemy enemy, GameTime gameTime)
    {
        if (enemy.Target == null)
        {
            enemy.StateMachine.ChangeState(new IdleState());
            return;
        }

        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        switch (jumpPhase)
        {
            case JumpPhase.Cooldown:
                float dist = Vector2.Distance(enemy.Position, enemy.Target.entityPosition);
                if (dist > enemy.entityData.AttackRange + 16f)
                {
                    enemy.StateMachine.ChangeState(new ChaseState());
                    return;
                }

                // enemy.FaceTarget(enemy.Target.entityPosition);
                cooldownTimer -= dt;

                if (cooldownTimer <= 0f)
                {
                    StartTelegraph(enemy);
                }
                break;

            case JumpPhase.Telegraph:
                // enemy.FaceTarget(enemy.Target.entityPosition);

                cooldownTimer -= dt;
                if (cooldownTimer <= 0f)
                {
                    StartJump(enemy);
                }
                break;

            case JumpPhase.Jumping:
                enemy.InputMovement = jumpDirection;
                break;
        }
    }

    private void StartTelegraph(Enemy enemy)
    {
        jumpPhase = JumpPhase.Telegraph;
        cooldownTimer = enemy.entityData.TelegraphDuration;
        enemy.InputMovement = Vector2.Zero;

        // enemy.FaceTarget(enemy.Target.entityPosition);
        enemy.AnimatedSprite.SetAnimation("telegraph");
    }

    private void StartJump(Enemy enemy)
    {
        jumpPhase = JumpPhase.Jumping;

        Vector2 toTarget = enemy.Target.entityPosition - enemy.Position;
        jumpDirection = toTarget != Vector2.Zero ? Vector2.Normalize(toTarget) : Vector2.Zero;

        activeController = enemy.AnimatedSprite.SetAnimation("attack");
        activeController.OnAnimationEvent += OnJumpAnimationEvent;
    }

    private void OnJumpAnimationEvent(IAnimationController sender, AnimationEventTrigger trigger)
    {
        if (trigger == AnimationEventTrigger.AnimationCompleted)
        {
            sender.OnAnimationEvent -= OnJumpAnimationEvent;
            enemy.InputMovement = Vector2.Zero;

            // damage here

            jumpPhase = JumpPhase.Cooldown;
            cooldownTimer = enemy.entityData.AttackCooldown;
            enemy.AnimatedSprite.SetAnimation("idle_back");
        }
    }

    public void Exit(Enemy enemy)
    {
        if (activeController != null)
        {
            activeController.OnAnimationEvent -= OnJumpAnimationEvent;
            activeController = null;
        }
        enemy.InputMovement = Vector2.Zero;
    }
}

public interface IEnemyState
{
    public void Enter(Enemy enemy);
    public void Update(Enemy enemy, GameTime gameTime);
    public void Exit(Enemy enemy);
}
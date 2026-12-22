using System;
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
    public event Action? IsKilled;
    private readonly EnemyPathAgent enemyPathAgent;
    private Vector2 inputMovement;
    private Vector2 prevMovement;

    public bool IsStunned { get { return stunTimer > 0f; } }
    public bool IsDead { get; private set; }
    private float stunTimer;
    private float hitFlashTimer;
    private bool destroyed;
    private int worldLevel;

    public Vector2 Position { get { return entityPosition; } set { entityPosition = value; } }
    public Vector2 InputMovement { get { return inputMovement; } set { inputMovement = value; } }
    public Entity Target { get; set; }
    public StateMachine StateMachine { get; set; }
    public AnimatedSprite AnimatedSprite { get { return animatedSprite; } }

    public EnemyPhysicsController enemyPhysicsController;

    public Enemy(World world, PathfindingGrid pathfindingGrid, Entity target, int worldLevel)
    {
        Target = target;
        enemyPathAgent = new EnemyPathAgent(pathfindingGrid);
        enemyPhysicsController = new EnemyPhysicsController(world, entityPosition, radius: 0.2f, colliderOffsetPixels: new Vector2(0f, -2f));
        entityPosition = enemyPhysicsController.PixelPosition;

        StateMachine = new StateMachine(this);
        StateMachine.Initialize(new IdleState());
        this.worldLevel = worldLevel;
    }

    public override void LoadContent(ContentManager content, (EntityData entityData, AnimatedSprite animatedSprite) data)
    {
        entityData = data.entityData;
        enemyPhysicsController.SetEntityData(entityData);

        entityHealth = data.entityData.Health + (1 * (worldLevel - 1));
        entitySpeed = data.entityData.Speed;
        entityDamage = data.entityData.AttackDamage + (5 * (worldLevel - 1));
        animatedSprite = data.animatedSprite;

        prevMovement = new Vector2(0, 1);
    }

    public override void Update(GameTime gameTime)
    {
        if (IsDead) return;

        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        if (hitFlashTimer > 0f)
            hitFlashTimer = MathF.Max(0f, hitFlashTimer - dt);

        if (stunTimer > 0f)
        {
            stunTimer = MathF.Max(0f, stunTimer - dt);
            enemyPhysicsController.ApplyVelocity(Vector2.Zero, 0f);
            return;
        }

        enemyPhysicsController.ApplyVelocity(NormalizeSafe(inputMovement), entitySpeed * 16 * (StateMachine.CurrentState is JumpAttackState ? 2f : 1f));
        if (inputMovement.LengthSquared() > 0) prevMovement = inputMovement;
    }

    public override void PostPhysicsUpdate(GameTime gameTime)
    {
        if (IsDead) return;

        entityPosition = enemyPhysicsController.PixelPosition;
        enemyPhysicsController.UpdatePush(gameTime);

        StateMachine.Update(gameTime);
        UpdateAnimation();
        animatedSprite.Update(gameTime);
    }

    public override void Draw(SpriteBatch spriteBatch)
    {
        float entityFeetY = entityPosition.Y + animatedSprite.TextureRegion.Height;
        animatedSprite.Depth = DepthHelper.GetYSortDepth(entityFeetY);
        animatedSprite.Color = hitFlashTimer > 0f ? Color.OrangeRed : Color.White;
        spriteBatch.Draw(animatedSprite, entityPosition);
    }

    public override void SetProgress(EntityProgress progress)
    {
        base.SetProgress(progress);
        enemyPhysicsController.Teleport(entityPosition / PixelsPerTile);
    }

    public Vector2 FollowTarget(GameTime gameTime)
    {
        if (Target == null) return Vector2.Zero;

        Vector2? nextWaypoint = enemyPathAgent.GetNextWaypoint(
            entityPosition,
            Target.entityPosition,
            gameTime
        );

        if (!nextWaypoint.HasValue) return Vector2.Zero;

        Vector2 toWaypoint = nextWaypoint.Value - entityPosition;
        if (toWaypoint.LengthSquared() <= 0.0001f) return Vector2.Zero;

        return Vector2.Normalize(toWaypoint);
    }

    private void UpdateAnimation()
    {
        if (StateMachine.CurrentState is AttackState) return;
        if (StateMachine.CurrentState is JumpAttackState jumpAttackState && jumpAttackState.isAttacking) return;

        bool isMoving = inputMovement.LengthSquared() > 0;
        Vector2 dir = isMoving ? inputMovement : prevMovement;

        animatedSprite.Effect = dir.X < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

        string action = isMoving ? "walk" : "idle";
        string facing = "side";
        if (dir.Y > 0.5f) facing = "back";
        if (dir.Y < -0.5f) facing = "front";

        string nextAnimation = $"{action}_{facing}";
        if (currentAnimation != nextAnimation)
        {
            currentAnimation = nextAnimation;
            animatedSprite.SetAnimation(nextAnimation);
        }
    }

    public IEnemyState CreateAttackState()
    {
        if (entityData.AttackType == AttackType.Jump) return new JumpAttackState();
        return new AttackState();
    }

    public void TakeDamage(float amount, float stunDuration = 0.25f)
    {
        if (IsDead) return; // the kill reward is given only once

        StateMachine.ChangeState(new IdleState());
        entityHealth -= amount;
        stunTimer = MathF.Max(stunTimer, stunDuration);
        hitFlashTimer = 0.1f;

        if (entityHealth <= 0)
        { // is dead
            IsDead = true;
            enemyPhysicsController.Body.Enabled = false;
            if (IsKilled != null) IsKilled();
        }
    }

    public void Destroy(World world)
    {
        if (destroyed) return;

        destroyed = true;

        if (enemyPhysicsController?.Body != null) world.Remove(enemyPhysicsController.Body);
        IsKilled = null;
    }

    Vector2 NormalizeSafe(Vector2 pos)
    {
        // this is to prevent NaN values
        if (pos == Vector2.Zero) return Vector2.Zero;
        pos.Normalize();
        return pos;
    }
}

public interface IEnemyState
{
    public void Enter(Enemy enemy);
    public void Update(Enemy enemy, GameTime gameTime);
    public void Exit(Enemy enemy);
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
    public void Enter(Enemy enemy) { }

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

    public void Exit(Enemy enemy) { }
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

    public bool isAttacking { get { return jumpPhase == JumpPhase.Jumping; } }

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
        enemy = null;
    }
}
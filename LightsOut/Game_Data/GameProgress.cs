using System.Collections.Generic;
using System.Linq;
using LightsOut.Scripts.Entities;
using LightsOut.Scripts.Physics;
using Microsoft.Xna.Framework;

namespace LightsOut.Game_Data;

// a point saved in the json, in physics units (the same units Teleport uses)
public record Spot(float X, float Y)
{
    public static Spot FromPixels(Vector2 pixels)
    {
        Vector2 sim = PhysicsScale.ToSim(pixels);
        return new Spot(sim.X, sim.Y);
    }

    public Vector2 ToSim() => new Vector2(X, Y);
}

// everything saved about the run itself. Lives inside the save file
public class GameProgress
{
    public int Level { get; set; } = 1;
    public Spot PlayerSpot { get; set; }          // null = start at the room spawn
    public List<Spot> EnemySpots { get; set; }    // null = use the generated enemies

    // takes a picture of the game right now
    public static GameProgress Capture(int level, Player player, IEnumerable<Entity> entities)
    {
        return new GameProgress
        {
            Level = level,
            PlayerSpot = Spot.FromPixels(player.PlayerPosition),
            EnemySpots = entities.OfType<Enemy>().Select(enemy => Spot.FromPixels(enemy.Position)).ToList()
        };
    }
}
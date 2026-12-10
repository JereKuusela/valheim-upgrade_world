using System;
using System.Collections.Generic;
namespace UpgradeWorld;

[Flags]
public enum Direction { None, North, East, South = 4, West = 8, NorthEast = 16, SouthEast = 32, SouthWest = 64, NorthWest = 128 }

/// <summary>Destroys everything in a zone so that the world generator can regenerate it.</summary>
public class ResetBorder : EntityOperation
{
  public ResetBorder(Terminal context, Dictionary<Vector2s, Direction> zones) : base(context, null)
  {
    Execute(zones);
  }
  private void Execute(Dictionary<Vector2s, Direction> zones)
  {
    var zdos = GetZDOs(Settings.TerrainCompilerHash);
    var reseted = 0;
    foreach (var zdo in zdos)
    {
      var zone = ZoneSystem.GetZone(zdo.GetPosition());
      if (!zones.TryGetValue(zone, out var direction)) continue;
      ResetTerrain.Rewrite(zdo, (index, width, paint) => !paint && IsBorderVertex(direction, index, width));
      reseted += 1;
    }
    Print($"{reseted} border zones reseted");
  }

  private static bool IsBorderVertex(Direction direction, int index, int width)
  {
    var j = index / width;
    var i = index % width;
    var last = width - 1;
    return direction.HasFlag(Direction.North) && j == last ||
      direction.HasFlag(Direction.East) && i == last ||
      direction.HasFlag(Direction.South) && j == 0 ||
      direction.HasFlag(Direction.West) && i == 0 ||
      direction.HasFlag(Direction.NorthEast) && j == last && i == last ||
      direction.HasFlag(Direction.NorthWest) && j == last && i == 0 ||
      direction.HasFlag(Direction.SouthWest) && j == 0 && i == 0 ||
      direction.HasFlag(Direction.SouthEast) && j == 0 && i == last;
  }
}


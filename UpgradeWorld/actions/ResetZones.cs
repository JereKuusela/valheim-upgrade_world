using System;
using System.Collections.Generic;
using System.Linq;
namespace UpgradeWorld;

/// <summary>Destroys everything in a zone so that the world generator can regenerate it.</summary>
public class ResetZones : ZoneOperation
{
  private readonly Dictionary<Vector2s, Direction> BorderZones = [];
  private readonly HashSet<Vector2s> resetZones = [];
  public ResetZones(Terminal context, FiltererParameters args) : base(context, args)
  {
    Operation = "Reset";
    args.TargetZones = TargetZones.Generated;
    InitString = args.Print("Reset");
    Filterers = FiltererFactory.Create(args);
  }
  private bool IsProtected(Vector2s zone) => PlayerBaseFilterer.HasBase(zone, Args.SafeZones);

  protected override bool ExecuteZone(Vector2s zone)
  {
    if (IsProtected(zone)) return true;
    var zs = ZoneSystem.instance;
    var pending = PendingRemovals;
    Func<Vector2s, bool>? protectLinked = Args.SafeZones > 0 ? other => other != zone && IsProtected(other) : null;
    foreach (var zdo in Helper.GetZDOs(zone) ?? [])
      Helper.RemoveZDO(zdo, removeLinkedLocationProxies: false, pending: pending, isProtected: protectLinked);

    if (zs.m_locationInstances.TryGetValue(zone, out var location))
    {
      var position = location.m_position;
      position.y = WorldGenerator.instance.GetHeight(position.x, position.z);
      Helper.SetLocation(zone, location.m_location, position, false);
    }
    zs.m_generatedZones.Remove(zone);
    if (zs.m_zones.TryGetValue(zone, out var z))
    {
      UnityEngine.Object.Destroy(z.m_root);
      zs.m_zones.Remove(zone);
    }
    resetZones.Add(zone);
    AddBorder(zone, Direction.North);
    AddBorder(zone, Direction.East);
    AddBorder(zone, Direction.South);
    AddBorder(zone, Direction.West);
    AddBorder(zone, Direction.NorthWest);
    AddBorder(zone, Direction.NorthEast);
    AddBorder(zone, Direction.SouthWest);
    AddBorder(zone, Direction.SouthEast);
    return true;
  }
  private void AddBorder(Vector2s zone, Direction direction)
  {
    if (direction == Direction.North) zone.y -= 1;
    if (direction == Direction.East) zone.x -= 1;
    if (direction == Direction.South) zone.y += 1;
    if (direction == Direction.West) zone.x += 1;
    if (direction == Direction.NorthWest)
    {
      zone.y -= 1;
      zone.x += 1;
    }
    if (direction == Direction.NorthEast)
    {
      zone.y -= 1;
      zone.x -= 1;
    }
    if (direction == Direction.SouthWest)
    {
      zone.y += 1;
      zone.x += 1;
    }
    if (direction == Direction.SouthEast)
    {
      zone.y += 1;
      zone.x -= 1;
    }
    if (BorderZones.ContainsKey(zone)) direction |= BorderZones[zone];
    BorderZones[zone] = direction;
  }

  protected override void OnEnd()
  {
    var text = $"{Operation} completed. {resetZones.Count} zones reseted.";
    // Removed after the zones so that possible locations would be correctly unplaced.
    var events = PersistentEvents.Active().FindAll(e =>
      PersistentEvents.Touches(e, resetZones) && !IsProtected(ZoneSystem.GetZone(e.position)));
    if (events.Count > 0)
    {
      PersistentEvents.Remove(events, PendingRemovals, IsProtected);
      text += $" {events.Count} persistent event{(events.Count > 1 ? "s" : "")} removed.";
    }
    if (Failed > 0) text += " " + Failed + " errors.";
    Print(text);
    if (resetZones.Count == 0) return;
    new ResetBorder(Context, BorderZones.Where(kvp => ZoneSystem.instance.IsZoneGenerated(kvp.Key) && !IsProtected(kvp.Key))
      .ToDictionary(kvp => kvp.Key, kvp => kvp.Value));
    ClutterSystem.instance?.ClearAll();
    Helper.RecalculateTerrain();
    Minimap.instance?.UpdateLocationPins(1000);
  }
}


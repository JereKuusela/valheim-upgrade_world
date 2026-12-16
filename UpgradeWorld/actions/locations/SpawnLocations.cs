using System.Collections.Generic;

namespace UpgradeWorld;
///<summary>Spawns locations in explored areas.</summary>
public class SpawnLocations : LocationOperation
{
  private readonly HashSet<string> Id;
  internal IReadOnlyDictionary<Vector2s, ZoneSystem.LocationInstance>? SelectedLocations;
  public SpawnLocations(Terminal context, HashSet<string> ids, FiltererParameters args) : base(context, args)
  {
    Operation = "Spawn missing locations";
    InitString = args.Print("Spawn missing locations to");
    Verb = "spawned to already generated areas";
    Id = ids;
  }
  protected override string OnInit() => SelectedLocations == null ? base.OnInit() : InitString + ".";
  protected override void OnStart()
  {
    base.OnStart();
    if (SelectedLocations != null)
    {
      ZonesToUpgrade = [.. SelectedLocations.Keys];
      return;
    }
    // This must be done right before execution to get the latest location data.
    // Doing it on the contructor would result in wrong zones if location distribute was executed before.
    var filterer = new LocationFilterer(Id, true);
    List<string> messages = [];
    ZonesToUpgrade = filterer.FilterZones(ZonesToUpgrade, ref messages);
  }
  protected override bool ExecuteLocation(Vector2s zone, ZoneSystem.LocationInstance location)
  {
    if (location.m_placed) return false;
    if (SelectedLocations != null && (!SelectedLocations.TryGetValue(zone, out var selected) ||
      selected.m_location != location.m_location || !selected.m_position.Equals(location.m_position))) return false;
    if (!CheckLocation(zone, location.m_location)) return false;
    var clearRadius = location.m_location.m_clearArea ? location.m_location.m_exteriorRadius : 0f;
    if (Args.ObjectReset.HasValue) clearRadius = Args.ObjectReset.Value;
    if (!SpawnLocation(zone, location, clearRadius)) return false;
    AddPin(location.m_position);
    if (Settings.Verbose)
      Print("Location " + location.m_location.m_prefab.name + " spawned at " + zone.ToString());
    return true;
  }
}


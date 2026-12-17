using System;
using System.Linq;
using UnityEngine;

namespace UpgradeWorld;
///<summary>Registers locations without placing them to the world.</summary>
public class RegisterLocation : BaseOperation
{
  public RegisterLocation(Terminal context, string id, Vector3 position) : base(context)
  {
    Register(id, position);
  }
  private void Register(string id, Vector3 position)
  {
    var hash = id.GetStableHashCode();
    var location = Helper.GetLocation(hash) ?? throw new InvalidOperationException($"Location {id} not found.");
    var zs = ZoneSystem.instance;
    var zone = ZoneSystem.GetZone(position);
    var existing = LocationProxies.In(zone).FirstOrDefault(zdo => LocationProxies.GetHash(zdo) == hash);
    if (existing != null)
    {
      position = existing.GetPosition();
      Print($"Using position {Helper.PrintVectorXZY(position)} of already existing location.");
    }
    Helper.SetLocation(zone, location, position, zs.IsZoneGenerated(zone));
    AddPin(position);
    Print($"Location {id} registered to {Helper.PrintVectorXZY(position)}.");
    Print("To actually spawn the registered locations, reset the zone or spawn them manually.");
  }
}

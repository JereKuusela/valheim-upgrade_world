using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace UpgradeWorld;
///<summary>Base class for all operations. Only provides basic utilities.</summary>
public abstract class BaseOperation(Terminal context, Minimap.PinType? pin = null)
{
  protected Terminal Context = context ?? Console.instance;
  public ZRpc? User = ServerExecution.User;
  protected readonly List<Vector3> Pins = [];
  // Set while a wrapper operation runs nested operations, so their pins are printed by the wrapper.
  protected static List<Vector3>? SharedPins;
  // Zones around player bases, set by operations that respect safe zones.
  protected HashSet<Vector2s> ProtectedZones = [];

  protected void ClearLocation(Vector2s zone, ZoneSystem.LocationInstance location, float radius) =>
    Helper.ClearZDOsWithinDistance(zone, location.m_position, radius, location.m_location.m_interiorRadius > 0f,
      proxy => LocationProxies.Matches(proxy, location), ProtectedZones);

  /// <summary>Clears the objects and terrain of a location. Returns false if the location was replaced meanwhile.</summary>
  protected bool ClearLocationArea(Vector2s zone, ZoneSystem.LocationInstance location, float objectRadius, float terrainRadius)
  {
    ClearLocation(zone, location, objectRadius);
    if (!Helper.IsCurrentLocation(zone, location)) return false;
    ResetTerrain.Execute(location.m_position, terrainRadius, ProtectedZones);
    return Helper.IsCurrentLocation(zone, location);
  }

  public void Print(string value, bool addDot = true)
  {
    if (addDot && !value.EndsWith(".")) value += ".";
    Helper.Print(Context, User, value);
  }
  protected void PrintLocation(string verb, ZoneSystem.ZoneLocation? location, Vector2s zone)
  {
    if (Settings.Verbose) Print($"Location {Helper.LocationDisplayName(location)} {verb} at {zone}.");
  }
  protected void Log(IEnumerable<string> values)
  {
    ZLog.Log("\n" + string.Join("\n", values));
  }
  protected void LogResult(IEnumerable<string> values)
  {
    Log(values);
    Print("Output written to the log file instead of the console");
  }
  protected void Print(IEnumerable<string> values, bool addDot = true)
  {
    foreach (var s in values) Print(s, addDot);
  }
  protected void PrintOnce(string value, bool addDot = true, float limiter = 10f)
  {
    if (addDot && !value.EndsWith(".")) value += ".";
    Helper.PrintOnce(Context, User, value, limiter);
  }
  protected void AddPin(Vector3 pos)
  {
    if (pin.HasValue) (SharedPins ?? Pins).Add(pos);
  }
  protected void PrintPins()
  {
    if (!pin.HasValue) return;
    var type = pin.Value;
    if (User != null)
    {
      User.Invoke(ServerExecution.RPC_Pins, string.Join("|", Pins.Select(pos => Helper.PrintPin(pos) + ", " + type)));
    }
    else
    {
      var findPins = Console.instance.m_findPins;
      foreach (var pin in findPins)
        Minimap.instance?.RemovePin(pin);
      findPins.Clear();
      foreach (var pos in Pins)
      {
        var pin = Minimap.instance?.AddPin(pos, type, "", false, false, Player.m_localPlayer.GetPlayerID());
        if (pin != null)
          findPins.Add(pin);
      }
    }
  }
}

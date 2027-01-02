using System;
using System.Collections.Generic;
using System.Linq;
using Common;
using Service;
using UnityEngine;
namespace UpgradeWorld;

public static class Helper
{
  internal static readonly int LocationProxyHash = "LocationProxy".GetStableHashCode();

  public static string GetStartMessage() => "Use command <color=yellow>start</color> to execute.";
  internal static bool IsLocationAvailable(ZoneSystem.ZoneLocation? loc) => loc != null && ServerIds.IsValid(loc) &&
    (loc.m_prefab.m_assetID.IsValid ? loc.m_prefab.IsValid : ZoneSystem.instance.GetLocation(loc.Hash) != null);
  internal static string LocationName(ZoneSystem.ZoneLocation? location) => location?.m_prefab.name ?? "";
  internal static string LocationDisplayName(ZoneSystem.ZoneLocation? location) => LocationName(location) is { Length: > 0 } name ? name : "???";
  public static IEnumerable<ZoneSystem.ZoneLocation> GetLocations() => ZoneSystem.instance.m_locations.Where(ServerIds.IsValid);
  public static bool LocationExists(string name) => GetLocation(name) != null;
  public static ZoneSystem.ZoneLocation? GetLocation(string name) => GetLocation(name.GetStableHashCode());
  public static ZoneSystem.ZoneLocation? GetLocation(int hash) => ZoneSystem.instance.m_locationsByHash.TryGetValue(hash, out var loc) && ServerIds.IsValid(loc) ? loc : null;
  public static string Normalize(string value) => value.Trim().ToLower();
  public static string JoinRows(IEnumerable<string> values) => string.Join(", ", values);

  internal static void SetLocation(Vector2s zone, ZoneSystem.ZoneLocation? location, Vector3 position, bool placed)
  {
    UnregisterLocation(zone, out _);
    if (location != null) ZoneSystem.instance.RegisterLocation(location, position, placed);
  }

  internal static bool IsCurrentLocation(Vector2s zone, ZoneSystem.LocationInstance location) =>
    ZoneSystem.instance.m_locationInstances.TryGetValue(zone, out var current) && current.Equals(location);

  internal static bool UnregisterLocation(Vector2s zone, out ZoneSystem.LocationInstance instance)
  {
    var zs = ZoneSystem.instance;
    if (!zs.m_locationInstances.TryGetValue(zone, out instance)) return false;
    zs.m_locationInstances.Remove(zone);
    if (instance.m_location is { } location)
    {
      RemoveFromCache(zs.m_locationIDCache, location.m_prefab.m_assetID);
      RemoveFromCache(zs.m_locationGroupCache, location.m_group);
      RemoveFromCache(zs.m_locationMaxGroupCache, location.m_groupMax);
    }
    return true;

    void RemoveFromCache<TKey>(Dictionary<TKey, List<ZoneSystem.LocationInstance>> cache, TKey key) where TKey : notnull
    {
      if (key is not null && cache.TryGetValue(key, out var locations) && locations.RemoveAll(InZone) > 0) return;
      foreach (var entries in cache.Values)
        entries.RemoveAll(InZone);
    }
    bool InZone(ZoneSystem.LocationInstance entry) => ZoneSystem.GetZone(entry.m_position).Equals(zone);
  }

  /// <summary>Converts a biome name to a biome.</summary>
  public static Heightmap.Biome GetBiome(string name)
  {
    name = Normalize(name);
    if (Enum.TryParse<Heightmap.Biome>(name, true, out var biome))
      return biome;
    return Heightmap.Biome.None;
  }
  public static List<ZDO>? GetZDOs(Vector2s zone)
  {
    var zman = ZDOMan.instance;
    zman.m_visitedSectorIndices.Clear();
    var list = new List<ZDO>();
    zman.FindObjects(zone, list, zman.m_visitedSectorIndices);
    // Zones outside the native sector grid share a bucket.
    list.RemoveAll(zdo => ZoneSystem.GetZone(zdo.GetPosition()) != zone);
    return list;
  }
  // Queued destroys stay in the ZDO queries until sent, so the game's dead list is filled immediately.
  internal static bool IsDestroyed(ZDOID id) => ZDOMan.instance.m_deadZDOs.ContainsKey(id);

  /// <summary>Destroys only the given object. Returns false if it was skipped.</summary>
  internal static bool DestroyZDO(ZDO zdo)
  {
    if (zdo == null || !zdo.IsValid() || IsDestroyed(zdo.m_uid)) return false;
    if (Player.m_localPlayer && Player.m_localPlayer.GetZDOID() == zdo.m_uid) return false;
    if (ZNet.instance.m_peers.Any(peer => peer.m_characterID == zdo.m_uid)) return false;
    zdo.SetOwnerInternal(ZDOMan.GetSessionID());
    ZDOMan.instance.m_deadZDOs[zdo.m_uid] = ZNet.instance.GetTime().Ticks;
    if (ZNetScene.instance.m_instances.TryGetValue(zdo, out var view))
    {
      if (zdo.GetPrefab() == Settings.TerrainCompilerHash)
        TerrainComp.s_instances.Remove(view.GetComponent<TerrainComp>());
      ZNetScene.instance.Destroy(view.gameObject);
    }
    else
      ZDOMan.instance.DestroyZDO(zdo);
    return true;
  }

  /// <summary>Finds the roots and the chain of objects they spawned, skipping destroyed and protected ones.</summary>
  internal static List<ZDO> FindSpawned(IEnumerable<ZDO> roots, bool includeSpawnedProxies, HashSet<Vector2s>? protectedZones = null)
  {
    List<ZDO> found = [];
    HashSet<ZDOID> seen = [];
    foreach (var root in roots)
    {
      ZDO? zdo = root;
      while (zdo != null && zdo.IsValid() && seen.Add(zdo.m_uid) && !IsDestroyed(zdo.m_uid) &&
        protectedZones?.Contains(ZoneSystem.GetZone(zdo.GetPosition())) != true)
      {
        found.Add(zdo);
        var spawned = zdo.GetConnectionZDOID(ZDOExtraData.ConnectionType.Spawned);
        zdo = spawned != ZDOID.None && ZDOMan.instance.m_objectsByID.TryGetValue(spawned, out var next) &&
          (includeSpawnedProxies || next.m_prefab != LocationProxyHash) ? next : null;
      }
    }
    return found;
  }

  public static void RemoveZDO(ZDO zdo)
  {
    foreach (var target in FindSpawned([zdo], true)) DestroyZDO(target);
  }

  /// <summary>Removes the objects with what they spawned. Returns the removed given objects.</summary>
  internal static List<ZDO> RemoveZDOs(IEnumerable<ZDO> zdos, HashSet<Vector2s>? protectedZones = null)
  {
    var roots = zdos.ToHashSet();
    List<ZDO> removed = [];
    foreach (var target in FindSpawned(roots, false, protectedZones))
      if (DestroyZDO(target) && roots.Contains(target)) removed.Add(target);
    return removed;
  }
  public static void MoveZDO(ZDO zdo, Vector3 pos, Quaternion rot)
  {
    ZDOData data = new(zdo);
    data.Move(pos, rot);
    RemoveZDO(zdo);
  }

  private const float SkyHeight = 3000f;
  private static readonly Dictionary<ZoneSystem.ZoneLocation, bool> SkyCache = [];

  /// <summary>Whether the location puts something up in the sky, like a dungeon.</summary>
  internal static bool HasInterior(ZoneSystem.ZoneLocation location)
  {
    // Many mod locations have an interior radius without having an interior.
    if (location.m_interiorRadius <= 0f) return false;
    // Can't be inspected, so the radius is all there is to go by.
    if (!location.m_prefab.IsValid) return true;
    if (!SkyCache.TryGetValue(location, out var result))
      SkyCache[location] = result = HasSkyContent(location);
    return result;
  }

  private static bool HasSkyContent(ZoneSystem.ZoneLocation location)
  {
    location.m_prefab.Load();
    try
    {
      var asset = location.m_prefab.Asset;
      if (asset.TryGetComponent<Location>(out var loc) && loc.m_useCustomInteriorTransform && loc.m_generator) return true;
      var ground = asset.transform.position.y;
      return asset.GetComponentsInChildren<Transform>(true).Any(t => t.position.y - ground > SkyHeight);
    }
    finally { location.m_prefab.Release(); }
  }

  /// <summary>Clears entities too close to a given position.</summary>
  internal static void ClearZDOsWithinDistance(Vector2s zone, Vector3 center, float distance, bool interior,
    Func<ZDO, bool>? removeProxy, HashSet<Vector2s>? protectedZones)
  {
    var clearObjects = distance != 0f && (distance > 0f || interior);
    if (!clearObjects && removeProxy == null) return;
    var sectorObjects = GetZDOs(zone);
    if (sectorObjects == null) return;
    List<ZDO> targets = [];
    foreach (var zdo in sectorObjects)
    {
      if (zdo.m_prefab == LocationProxyHash)
      {
        if (removeProxy?.Invoke(zdo) == true) targets.Add(zdo);
        continue;
      }
      if (!clearObjects || zdo.m_prefab == Settings.ZoneControlHash || zdo.m_prefab == Settings.TerrainCompilerHash) continue;
      var pos = zdo.GetPosition();
      // Without an own interior, anything in the sky belongs to something else.
      if (!interior && pos.y > SkyHeight) continue;
      var delta = center - pos;
      delta.y = 0;
      if ((interior && pos.y > 4000f) || delta.magnitude < distance)
        targets.Add(zdo);
    }
    RemoveZDOs(targets, protectedZones);
  }
  /// <summary>Returns the player's position while also handling the server-side.</summary>
  public static Vector3 GetPlayerPosition()
  {
    if (Player.m_localPlayer) return Player.m_localPlayer.transform.position;
    if (ServerExecution.User != null)
    {
      var player = ZNet.instance.m_peers.Find(peer => peer.IsReady() && peer.m_socket.GetHostName() == ServerExecution.User.GetSocket().GetHostName());
      if (player != null) return player.m_refPos;
    }
    return Vector3.zero;
  }
  /// <summary>Returns the player's zone while also handling the server-side.</summary>
  public static Vector2s GetPlayerZone() => ZoneSystem.GetZone(GetPlayerPosition());
  public static bool TryGetPosition(Terminal.ConsoleEventArgs args, int index, out Vector3 pos)
  {
    pos = GetPlayerPosition();
    if (args.Length <= index) return true;
    var pieces = Parse.Split(args[index], '=');
    if (pieces.Length == 1 && pieces[0].ToLower() != "pos")
      pos = Parse.VectorXZY(Parse.SplitWithEmpty(pieces[0]));
    else if (pieces.Length > 1 && pieces[0].ToLower() == "pos")
      pos = Parse.VectorXZY(Parse.SplitWithEmpty(pieces[1]));
    else
    {
      Print(args.Context, "Error: Invalid position argument.");
      return false;
    }
    return true;
  }
  public static bool CheckUnhandled(Terminal.ConsoleEventArgs args, IEnumerable<string> extra, int handled = 0)
  {
    if (extra.Count() > handled)
    {
      Print(args.Context, "Error: Unhandled parameters " + string.Join(", ", extra.Skip(handled)));
      return false;
    }
    return true;
  }
  public static bool IsClient(Terminal.ConsoleEventArgs args)
  {
    var isServer = ZNet.instance && ZNet.instance.IsServer();
    if (!isServer)
    {
      ServerExecution.Send(args);
      return true;
    }
    var isDedicated = ZNet.instance && ZNet.instance.IsDedicated();
    if (isDedicated && ServerExecution.User == null && !Settings.IsRoot("-1"))
    {
      Print(args.Context, "Error: Dedicated server is not allowed to directly execute any commands (-1 is missing from root users).");
      return true;
    }
    return false;
  }
  public static void Print(Terminal terminal, ZRpc? user, string value)
  {
    if (ZNet.m_isServer && user != null)
    {
      ZNet.instance.RemotePrint(user, value);
    }
    if (terminal) terminal.AddString(value);
  }
  public static void Print(Terminal terminal, string value) => Print(terminal, ServerExecution.User, value);

  private static string Previous = "";
  private static DateTime PreviousTime = new(0);
  public static void PrintOnce(Terminal terminal, ZRpc? user, string value, float limiter = 0f)
  {
    if (ZNet.m_isServer && user != null)
    {
      var now = DateTime.Now;
      if (limiter == 0f || now.Subtract(PreviousTime).TotalSeconds > limiter)
      {
        user.Invoke(ServerExecution.RPC_RemotePrintOnce, value);
        PreviousTime = now;
      }
    }
    if (!terminal) return;
    if (terminal.m_chatBuffer.LastOrDefault() == value) return;
    if (Previous != "")
      while (terminal.m_chatBuffer.Remove(Previous)) ;
    Previous = value;
    Print(terminal, null, value);
  }
  public static string IdString(IEnumerable<string> ids)
  {
    if (ids.Count() == 0) return "";
    return " " + JoinRows(ids);
  }

  public static bool IsIncluded(string id, string name)
  {
    if (string.IsNullOrEmpty(id)) return false;
    if (id == "*") return true;
    if (id[0] == '*' && id[id.Length - 1] == '*')
    {
      return name.Contains(id.Substring(1, id.Length - 2));
    }
    if (id[0] == '*') return name.EndsWith(id.Substring(1), StringComparison.OrdinalIgnoreCase);
    if (id[id.Length - 1] == '*') return name.StartsWith(id.Substring(0, id.Length - 1), StringComparison.OrdinalIgnoreCase);
    return id == name;
  }


  public static string PrintPin(Vector3 vector) => vector.x.ToString("F0") + ", " + vector.z.ToString("F0") + ", " + vector.y.ToString("F0");
  public static string PrintVectorXZY(Vector3 vector) => "(" + vector.x.ToString("F0") + ", " + vector.z.ToString("F0") + ", " + vector.y.ToString("F0") + ")";
  public static string PrintVectorYXZ(Vector3 vector) => "(" + vector.y.ToString("F0") + ", " + vector.x.ToString("F0") + ", " + vector.z.ToString("F0") + ")";
  public static string PrintAngleYXZ(Quaternion quaternion) => PrintVectorYXZ(quaternion.eulerAngles);

  public static string PrintDay(long v) => ToDay(v).ToString();

  public static long ToDay(long v) => v / 1000 / 10000 / 1800;
  public static long ToTick(long v) => v * 1000 * 10000 * 1800;

  public static void RecalculateTerrain()
  {
    foreach (var hm in Heightmap.s_heightmaps)
    {
      hm.m_buildData = null;
      hm.Poke(1);
    }
  }

  public static void Command(string name, string description, Terminal.ConsoleEvent action, Terminal.ConsoleOptionsFetcher? fetcter = null)
  {
    new Terminal.ConsoleCommand(name, description, Catch(action), isCheat: true, isNetwork: true, optionsFetcher: fetcter,
      alwaysRefreshTabOptions: fetcter == LocationOperation.AllIds);
  }
  public static Terminal.ConsoleEvent Catch(Terminal.ConsoleEvent action) =>
    (args) =>
    {
      try
      {
        action(args);
      }
      catch (InvalidOperationException e)
      {
        AddError(args.Context, e.Message);
      }
    };
  public static void Command(string name, string description, Terminal.ConsoleEventFailable action, Terminal.ConsoleOptionsFetcher? fetcter = null)
  {
    new Terminal.ConsoleCommand(name, description, Catch(action), isCheat: true, isNetwork: true, optionsFetcher: fetcter);
  }
  public static Terminal.ConsoleEventFailable Catch(Terminal.ConsoleEventFailable action) =>
    (args) =>
    {
      try
      {
        return action(args);
      }
      catch (InvalidOperationException e)
      {
        AddError(args.Context, e.Message);
      }
      return null;
    };

  public static void AddError(Terminal context, string message, bool priority = false)
  {
    AddMessage(context, $"Error: {message}", priority);
  }
  public static void AddMessage(Terminal context, string message, bool priority = false)
  {
    if (context == Console.instance)
      context.AddString(message);
    var hud = MessageHud.instance;
    if (!hud) return;
    if (!Player.m_localPlayer) return;
    if (priority)
    {
      var items = hud.m_msgQeue.ToArray();
      hud.m_msgQeue.Clear();
      Player.m_localPlayer.Message(MessageHud.MessageType.TopLeft, message);
      foreach (var item in items)
        hud.m_msgQeue.Enqueue(item);
      hud.m_msgQueueTimer = 10f;
    }
    else
    {
      Player.m_localPlayer.Message(MessageHud.MessageType.TopLeft, message);
    }
  }
}


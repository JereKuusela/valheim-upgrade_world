
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace UpgradeWorld;


// Location generation only spawns them on ungenerated zones. Skipping this check allows upgrading existing zones.
[HarmonyPatch(typeof(ZoneSystem))]
public class ResetTerrain
{
  private const float HeightOffset = 32f;
  private const float PaintOffset = 32.5f;
  public static bool Active = false;
  internal static (Vector3 Center, float Radius, HashSet<Vector2s>? ProtectedZones)? SpawnArea;

  private static bool ShouldOverrideHeight(Vector3 pos) =>
    Active || SpawnArea is { } area && Utils.DistanceXZ(pos, area.Center) < area.Radius &&
      area.ProtectedZones?.Contains(ZoneSystem.GetZone(pos)) != true;

  // Needed so that the vegetation spawns on the reseted terrain.
  [HarmonyPatch(nameof(ZoneSystem.GetGroundData)), HarmonyPostfix]
  static void OverrideGroundDataWithDefaultHeight(ref Vector3 p)
  {
    if (!ShouldOverrideHeight(p)) return;
    p.y = WorldGenerator.instance.GetHeight(p.x, p.z);
  }
  // Needed so that the vegetation spawns on the reseted terrain.
  [HarmonyPatch(nameof(ZoneSystem.GetGroundHeight), typeof(Vector3)), HarmonyPrefix]
  static bool OverrideGroundHeightWithDefaultHeight(Vector3 p, ref float __result)
  {
    if (!ShouldOverrideHeight(p)) return true;
    __result = WorldGenerator.instance.GetHeight(p.x, p.z);
    return false;
  }

  private static Vector3 VertexToWorld(Vector3 pos, int index, int width, float offset)
  {
    pos.x += index % width - offset;
    pos.z += index / width - offset;
    return pos;
  }
  public static void Execute(Vector3 pos, float radius) => Execute(pos, radius, null);

  internal static void Execute(Vector3 pos, float radius, HashSet<ZDOID>? pending, Func<Vector2s, bool>? isProtected = null,
    HashSet<Vector2s>? protectedZones = null)
  {
    if (radius <= 0f) return;
    var centerZone = ZoneSystem.GetZone(pos);
    var d = (int)Math.Ceiling((radius + (PaintOffset - HeightOffset)) / 64f);
    for (var i = centerZone.x - d; i <= centerZone.x + d; i++)
    {
      for (var j = centerZone.y - d; j <= centerZone.y + d; j++)
      {
        var zone = new Vector2s(i, j);
        var center = ZoneSystem.GetZonePos(zone);
        if (!TouchesGrid(center, HeightOffset, pos, radius) && !TouchesGrid(center, PaintOffset, pos, radius)) continue;
        if (isProtected?.Invoke(zone) == true)
        {
          protectedZones?.Add(zone);
          continue;
        }
        pending ??= ZDOMan.instance.m_destroySendList.ToHashSet();
        var zdos = Helper.GetZDOs(zone)?.Where(zdo => zdo.m_prefab == Settings.TerrainCompilerHash && !pending.Contains(zdo.m_uid)).ToArray();
        if (zdos is not { Length: > 0 }) continue;
        var first = zdos.FirstOrDefault(zdo => zdo.GetByteArray(ZDOVars.s_TCData) is { Length: > 0 }) ?? zdos[0];
        var firstData = first.GetByteArray(ZDOVars.s_TCData) ?? [];
        foreach (var zdo in zdos)
        {
          var data = zdo.GetByteArray(ZDOVars.s_TCData);
          if (zdo != first && (data is not { Length: > 0 } || data.SequenceEqual(firstData)))
            Helper.RemoveZDO(zdo, removeLinkedLocationProxies: false, pending: pending, removeSpawned: false);
          else
            Rewrite(zdo, (index, width, paint) =>
              Utils.DistanceXZ(VertexToWorld(center, index, width, paint ? PaintOffset : HeightOffset), pos) < radius);
        }
      }
    }
  }

  private static bool TouchesGrid(Vector3 center, float offset, Vector3 pos, float radius)
  {
    var x = Mathf.Clamp(pos.x, center.x - offset, center.x + 64f - offset);
    var z = Mathf.Clamp(pos.z, center.z - offset, center.z + 64f - offset);
    return Utils.DistanceXZ(pos, new Vector3(x, 0f, z)) < radius;
  }

  internal static void Rewrite(ZDO zdo, Func<int, int, bool, bool> clear)
  {
    var byteArray = zdo.GetByteArray(ZDOVars.s_TCData);
    if (byteArray is not { Length: > 0 }) return;
    byte[]? result;
    try { result = RewriteData(byteArray, clear); }
    catch (Exception e) when (e is InvalidDataException or EndOfStreamException)
    {
      UpgradeWorld.Log.LogWarning($"Could not reset terrain in zone {ZoneSystem.GetZone(zdo.GetPosition())}: {e.Message}");
      return;
    }
    if (result == null) return;
    zdo.Set(ZDOVars.s_TCData, result);
    zdo.DataRevision += 100;
  }

  private static byte[]? RewriteData(byte[] data, Func<int, int, bool, bool> clear)
  {
    var changed = false;
    var unpacked = Utils.Decompress(data);
    var from = new ZPackage(unpacked);
    var to = new ZPackage();
    var version = from.ReadInt();
    if (version < 0 || version > 2) throw new InvalidDataException($"Unsupported terrain data version {version}.");
    to.Write(version);
    to.Write(from.ReadInt() + 1);
    to.Write(from.ReadVector3());
    to.Write(from.ReadSingle());
    CopyLayer(paint: false, values: 2);
    CopyLayer(paint: true, values: 4);
    var remaining = from.Size() - from.GetPos();
    var missingTimer = version == 2 && remaining == 0;
    if (!changed && !missingTimer) return null;
    if (version == 2 && remaining > 0 && remaining < sizeof(double)) throw new EndOfStreamException("The snow timer is truncated.");
    if (missingTimer) to.Write(0d);
    return Utils.Compress(to.GetArray().Concat(unpacked.Skip(from.GetPos())).ToArray());

    void CopyLayer(bool paint, int values)
    {
      var size = from.ReadInt();
      var width = (int)Math.Sqrt(size);
      if (size < 0 || width * width != size) throw new InvalidDataException($"Invalid terrain grid size {size}.");
      to.Write(size);
      for (var index = 0; index < size; index++)
      {
        var modified = from.ReadBool();
        var remove = modified && clear(index, width, paint);
        to.Write(modified && !remove);
        if (!modified) continue;
        changed |= remove;
        for (var field = 0; field < values; field++)
        {
          var value = from.ReadSingle();
          if (!remove) to.Write(value);
        }
      }
    }
  }
}

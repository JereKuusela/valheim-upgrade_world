using System.Collections.Generic;
using System.Linq;
namespace UpgradeWorld;
/// <summary>Lists position and biome of each location.</summary>
public class ListLocationPositions : EntityOperation
{
  public ListLocationPositions(Terminal context, HashSet<string> ids, bool log, FiltererParameters args) : base(context, args.Pin)
  {
    ListPositions(ids, log, args);
  }
  private void ListPositions(HashSet<string> ids, bool log, FiltererParameters args)
  {
    List<string> texts = [];
    var (locs, skippedLocs) = args.SelectLocations(ids);
    var skipped = skippedLocs.Count;
    if (locs.Count == 0)
    {
      Print("No locations found.");
      if (skipped > 0) Print($"{skipped} locations skipped by having a player base");
      PrintPins();
      return;
    }
    foreach (var loc in locs)
    {
      var name = Helper.LocationName(loc.m_location);
      texts.Add($"{name}: {Helper.PrintVectorXZY(loc.m_position)} {WorldGenerator.instance.GetBiome(loc.m_position)}");
      AddPin(loc.m_position);
    }
    if (skipped > 0) texts.Add($"{skipped} locations skipped by having a player base");
    if (log) LogResult(texts);
    else Print(texts, false);
    PrintPins();
  }

}

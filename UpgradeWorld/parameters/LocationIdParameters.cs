using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Service;

namespace UpgradeWorld;

public class LocationIdParameters : FiltererParameters
{
  private readonly List<string> Include = [];
  private readonly List<string> Ignore = [];
  public HashSet<string> Ids = [];
  public bool Log = false;
  internal bool RequireId = true;
  public LocationIdParameters(FiltererParameters pars) : base(pars)
  {
  }
  public LocationIdParameters(Terminal.ConsoleEventArgs args) : base(args)
  {
    foreach (var par in Unhandled.ToList())
    {
      var split = par.Split('=');
      var name = split[0];
      if (name == "id" && split.Length > 1)
        Include = [.. split[1].Split(',')];
      else if (name == "ignore" && split.Length > 1)
        Ignore = [.. split[1].Split(',')];
      else if (name == "log")
        Log = true;
      else if (name == "explored" && split.Length > 1 && Parse.Boolean(split[1]) is { } explored)
        Explored = explored;
      else continue;
      Unhandled.Remove(par);
    }
  }
  internal bool TryReadAttemptMultiplier(Terminal terminal, out double attemptMultiplier)
  {
    const string prefix = "attempts=";
    attemptMultiplier = 1;
    foreach (var parameter in Unhandled.Where(value => value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).ToArray())
    {
      if (!double.TryParse(parameter.Substring(prefix.Length), NumberStyles.Float, CultureInfo.InvariantCulture, out attemptMultiplier) ||
        !(attemptMultiplier > 0) || double.IsInfinity(attemptMultiplier))
      {
        Helper.Print(terminal, ServerExecution.User, "Error: attempts must be a positive number.");
        return false;
      }
      Unhandled.Remove(parameter);
    }
    return true;
  }
  public override IEnumerable<ZoneSystem.LocationInstance> FilterLocations(IEnumerable<ZoneSystem.LocationInstance> locations) =>
    base.FilterLocations(locations.Where(location => Helper.LocationName(location.m_location) is { Length: > 0 } name &&
      !Ignore.Any(pattern => Helper.IsIncluded(pattern, name)) &&
      Zones.MatchesExplored(ZoneSystem.GetZone(location.m_position), Explored)));
  public override bool Valid(Terminal terminal)
  {
    Include.AddRange(Unhandled.SelectMany(kvp => Parse.Split(kvp)));
    Unhandled.Clear();
    if (!base.Valid(terminal)) return false;
    var allIds = LocationOperation.AllIds();
    var invalidIncludes = Include.Where(id => !id.Contains('*') && !allIds.Contains(id)).ToList();
    if (invalidIncludes.Count > 0)
    {
      Helper.Print(terminal, ServerExecution.User, $"Error: Location id {string.Join(", ", invalidIncludes)} not recognized.");
      return false;
    }
    var invalidIgnores = Ignore.Where(id => !id.Contains('*') && !allIds.Contains(id)).ToList();
    if (invalidIgnores.Count > 0)
    {
      Helper.Print(terminal, ServerExecution.User, $"Error: Location id {string.Join(", ", invalidIgnores)} not recognized.");
      return false;
    }
    if (!RequireId && Include.Count == 0) return true;
    Ids = LocationOperation.Ids(Include, Ignore);
    if (Ids.Count == 0)
    {
      Helper.Print(terminal, ServerExecution.User, "Error: No valid location ids.");
      return false;
    }
    return true;
  }
}

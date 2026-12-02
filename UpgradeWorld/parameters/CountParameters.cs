using System;
using System.Collections.Generic;
using System.Linq;
using Service;

namespace UpgradeWorld;
public class CountParameters : DataParameters
{
  public Range<int> Count = new(1, int.MaxValue);
  public CountParameters(FiltererParameters pars) : base(pars)
  {
  }
  public CountParameters(Terminal.ConsoleEventArgs args) : base(args, false)
  {
    foreach (var par in Unhandled.ToList())
    {
      var split = par.Split('=');
      if (split[0] == "count" && split.Length > 1)
      {
        Count = Parse.IntRange(split[1]);
      }
      else continue;
      Unhandled.Remove(par);
    }
  }

  public static new Dictionary<string, Func<int, List<string>?>> GetAutoComplete(params string[] names) => Filter(CreateAutoComplete(), names);
  protected static new Dictionary<string, Func<int, List<string>?>> CreateAutoComplete()
  {
    var autoComplete = DataParameters.CreateAutoComplete();
    autoComplete["count"] = index => index == 0 ? CommandWrapper.Info("count=<color=yellow>amount</color> or count=<color=yellow>min-max</color> | Required amount of objects to be included in the count.") : null;
    return autoComplete;
  }
}

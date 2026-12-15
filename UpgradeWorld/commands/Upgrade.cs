using Service;

namespace UpgradeWorld;
public class UpgradeCommand
{
  public UpgradeCommand()
  {
    FiltererParameters.Register("upgrade", FiltererParameters.GetAutoComplete(FiltererParameters.ResetNames), () => Upgrade.Types);
    Helper.Command("upgrade", "[operation] [...args] - Performs a predefined upgrade operation.", (args) =>
    {
      FiltererParameters pars = new(args);
      var selectedType = "";
      foreach (var type in Upgrade.Types)
      {
        if (Parse.Flag(pars.Unhandled, type.ToLower())) selectedType = type;
      }
      if (Helper.IsClient(args)) return;
      if (!pars.Valid(args.Context)) return;
      new Upgrade(args.Context, selectedType, pars.Unhandled, pars);
    }, () => Upgrade.Types);
  }
}

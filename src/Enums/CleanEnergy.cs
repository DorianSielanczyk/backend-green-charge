namespace GreenCharge.API.Enums;

public static class CleanEnergy
{
    private static readonly HashSet<string> CleanSources =
        new(Enum.GetNames<CleanEnergySource>(), StringComparer.OrdinalIgnoreCase);

    public static bool IsClean(string? fuel) =>
        fuel is not null && CleanSources.Contains(fuel);
}

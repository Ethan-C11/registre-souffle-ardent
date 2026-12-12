namespace Registre.Api.Common;

/// <summary>Weeks run from Morndas (Monday) to Sundas, in the clan's time zone.</summary>
public class Calendar(IConfiguration configuration)
{
    private readonly TimeZoneInfo _zone =
        TimeZoneInfo.FindSystemTimeZoneById(configuration["Clan:TimeZone"] ?? "Europe/Paris");

    public static DateOnly Check(DateOnly date) =>
        date.Year is >= 2000 and <= 2999 ? date : throw RegistreException.Invalid("Cette date sort du calendrier.");

    public static DateOnly WeekStartOf(DateOnly date) => Check(date).AddDays(-(((int)date.DayOfWeek + 6) % 7));

    private static readonly string[] Months =
    [
        "Primétoile", "Clairciel", "Semailles", "Ondepluie", "Plantaisons", "Mi-l'an",
        "Hautzénith", "Vifazur", "Âtrefeu", "Soufflegivre", "Sombreciel", "Soirétoile",
    ];

    /// <summary>Writes a date the way the register does, 2026 being 4E 226.</summary>
    public static string Write(DateOnly date) => $"{date.Day} {Months[date.Month - 1]}, 4E {date.Year - 1800}";

    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, _zone).DateTime);

    /// <summary>The instant at which an act dated on that day is written down.</summary>
    public DateTimeOffset At(DateOnly day) => day == Today ? DateTimeOffset.UtcNow : StartOfDay(day).AddHours(12);

    public (DateTimeOffset From, DateTimeOffset To) Week(DateOnly day)
    {
        var start = WeekStartOf(day);
        return (StartOfDay(start), StartOfDay(start.AddDays(7)));
    }

    private DateTimeOffset StartOfDay(DateOnly date)
    {
        var local = date.ToDateTime(TimeOnly.MinValue);
        return new DateTimeOffset(local, _zone.GetUtcOffset(local)).ToUniversalTime();
    }
}

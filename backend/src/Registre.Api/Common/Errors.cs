using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Registre.Api.Common;

public class RegistreException(int status, string message) : Exception(message)
{
    public int Status { get; } = status;

    public static RegistreException Invalid(string message) => new(StatusCodes.Status400BadRequest, message);
    public static RegistreException Forbidden(string message = "Votre rang ne vous autorise pas cet acte.") =>
        new(StatusCodes.Status403Forbidden, message);
    public static RegistreException NotFound(string message = "Aucune trace de cela dans le registre.") =>
        new(StatusCodes.Status404NotFound, message);
    public static RegistreException Conflict(string message) => new(StatusCodes.Status409Conflict, message);
}

public class RegistreExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, message) = exception switch
        {
            RegistreException e => (e.Status, e.Message),
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } =>
                (StatusCodes.Status409Conflict, "Ce nom figure déjà au registre."),
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation } } =>
                (StatusCodes.Status409Conflict, "D'autres écrits s'appuient encore sur cette entrée."),
            BadHttpRequestException => (StatusCodes.Status400BadRequest, "L'écrit est illisible."),
            _ => (0, ""),
        };
        if (status == 0) return false;

        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new { message }, ct);
        return true;
    }
}

public static class Check
{
    public static string Name(string? value, string field)
    {
        var trimmed = value?.Trim() ?? "";
        if (trimmed.Length is 0 or > 120) throw RegistreException.Invalid($"{field} : entre 1 et 120 lettres.");
        return trimmed;
    }

    public static string Text(string? value)
    {
        var trimmed = value?.Trim() ?? "";
        if (trimmed.Length > 2000) throw RegistreException.Invalid("Le texte est trop long pour ce feuillet.");
        return trimmed;
    }

    // Bounds keep every total far from overflowing, here and in the browser.
    public const decimal MaxGold = 1_000_000_000;
    public const decimal MaxPrice = 10_000_000;
    public const int MaxQuantity = 1_000_000;
    public const decimal MaxCoffers = 10_000_000_000_000;

    /// <summary>A sum of septims: never negative, to the hundredth at most.</summary>
    public static decimal Amount(decimal value, string field, decimal max)
    {
        if (value < 0 || value > max || decimal.Round(value, 2) != value)
            throw RegistreException.Invalid($"{field} : nombre hors de mesure.");
        return value;
    }

    public static int Quantity(int value)
    {
        if (value is < 0 or > MaxQuantity) throw RegistreException.Invalid("Quantité : nombre hors de mesure.");
        return value;
    }
}

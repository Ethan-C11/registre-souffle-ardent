using Microsoft.Extensions.Caching.Memory;

namespace Registre.Api.Common;

/// <summary>Counts password attempts per name and per place, without ever locking the whole clan out.</summary>
public class LoginThrottle(IMemoryCache cache)
{
    private const int PerPlace = 5;
    private const int PerName = 50;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(5);

    private sealed class Counter
    {
        public int Value;
    }

    public void Attempt(string name, string? place)
    {
        if (Increment($"login:{name}:{place}") > PerPlace || Increment($"login:{name}") > PerName)
            throw new RegistreException(StatusCodes.Status429TooManyRequests,
                "Trop d'essais : les gardes vous prient de patienter quelques instants.");
    }

    public void Succeeded(string name, string? place)
    {
        cache.Remove($"login:{name}:{place}");
        cache.Remove($"login:{name}");
    }

    private int Increment(string key)
    {
        var counter = cache.GetOrCreate(key, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = Window;
            return new Counter();
        })!;
        return Interlocked.Increment(ref counter.Value);
    }
}

using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Registre.Api.Data;

namespace Registre.Api.Common;

/// <summary>The member behind the request, reloaded from the database so that rank changes apply at once.</summary>
public class CurrentMember(IHttpContextAccessor accessor, RegistreDbContext db)
{
    public const string SessionClaim = "session";
    public const string SecretHeader = "X-Registre-Secret";

    private Member? _member;

    public async Task<Member?> FindAsync()
    {
        if (_member is not null) return _member;

        var user = accessor.HttpContext?.User;
        if (!int.TryParse(user?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return null;
        if (!int.TryParse(user.FindFirstValue(SessionClaim), out var session)) return null;

        return _member = await db.Members
            .Include(m => m.Rank)
            .SingleOrDefaultAsync(m => m.Id == id && m.SessionVersion == session && m.LeftAt == null);
    }

    public async Task<Member> GetAsync() =>
        await FindAsync() ?? throw new RegistreException(StatusCodes.Status401Unauthorized, "Présentez-vous d'abord.");

    public async Task<Member> RequireAsync(string permission)
    {
        var member = await GetAsync();
        if (!member.Rank.Permissions.Contains(permission)) throw RegistreException.Forbidden();
        return member;
    }

    /// <summary>True only when secret mode is asked for and the rank allows it.</summary>
    public async Task<bool> SeesSecretsAsync()
    {
        if (accessor.HttpContext?.Request.Headers[SecretHeader].ToString() != "1") return false;
        var member = await GetAsync();
        return member.Rank.Permissions.Contains(Permissions.SecretAccess);
    }

    /// <summary>Refuses a secret entry from anyone who is not currently in secret mode.</summary>
    public async Task GuardSecretAsync(bool isSecret)
    {
        if (isSecret && !await SeesSecretsAsync()) throw RegistreException.Forbidden();
    }
}

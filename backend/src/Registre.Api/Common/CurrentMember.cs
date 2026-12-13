using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Registre.Api.Data;

namespace Registre.Api.Common;

/// <summary>The member behind the request, reloaded from the database so that rank changes apply at once.</summary>
public class CurrentMember(IHttpContextAccessor accessor, RegistreDbContext db)
{
    public const string SessionClaim = "session";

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

    public async Task<Member> RequireTabAsync(string tab)
    {
        var member = await GetAsync();
        if (!member.Rank.Shows(tab)) throw RegistreException.Forbidden();
        return member;
    }

    /// <summary>Open to whoever reads the register, and to those merely shown the given tab.</summary>
    public async Task<Member> RequireTabOrRegisterAsync(string tab)
    {
        var member = await GetAsync();
        if (!member.Rank.Permissions.Contains(Permissions.RegisterView) && !member.Rank.Shows(tab))
            throw RegistreException.Forbidden();
        return member;
    }

    /// <summary>For acts no rank can be granted: only the founding rank may do them.</summary>
    public async Task<Member> RequireAdminAsync()
    {
        var member = await GetAsync();
        if (!member.Rank.IsFounder) throw RegistreException.Forbidden();
        return member;
    }
}

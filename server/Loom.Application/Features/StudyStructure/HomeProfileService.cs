using ErrorOr;
using Loom.Application.Common;
using Loom.Application.Features.Catalog;
using Loom.Application.Interfaces;
using Loom.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Loom.Application.Features.StudyStructure;

public sealed class HomeProfileService(IAppDbContext db)
{
    public async Task<ErrorOr<HomeProfileResponse>> CreateAsync(int programId, HomeProfileRequest request, CancellationToken ct)
    {
        if (!await db.HomePrograms.AnyAsync(p => p.Id == programId, ct)) return StudyStructureErrors.ProgramNotFound;

        var profile = new HomeProfile { ProgramId = programId };
        var applied = Apply(profile, request);
        if (applied.IsError) return applied.Errors;

        db.HomeProfiles.Add(profile);
        await db.SaveChangesAsync(ct);
        return profile.ToResponse();
    }

    public async Task<ErrorOr<HomeProfileResponse>> UpdateAsync(int profileId, HomeProfileRequest request, CancellationToken ct)
    {
        var profile = await db.HomeProfiles.FindAsync([profileId], ct);
        if (profile is null) return StudyStructureErrors.ProfileNotFound;

        var applied = Apply(profile, request);
        if (applied.IsError) return applied.Errors;

        await db.SaveChangesAsync(ct);
        return profile.ToResponse();
    }

    /// <summary>Deletes the profile with its slots.</summary>
    public async Task<ErrorOr<Deleted>> DeleteAsync(int profileId, CancellationToken ct)
    {
        var profile = await db.HomeProfiles.FindAsync([profileId], ct);
        if (profile is null) return StudyStructureErrors.ProfileNotFound;

        if (await db.Exchanges.AnyAsync(e => e.HomeProfileId == profileId, ct)) return StudyStructureErrors.InUse;

        db.HomeProfiles.Remove(profile);
        await db.SaveChangesAsync(ct);
        return Result.Deleted;
    }

    private static ErrorOr<Success> Apply(HomeProfile profile, HomeProfileRequest request)
    {
        var name = request.Name.NullIfBlank();
        if (name is null) return StudyStructureErrors.NameRequired;

        profile.Name = name;
        profile.NameEn = request.NameEn.NullIfBlank();
        return Result.Success;
    }
}

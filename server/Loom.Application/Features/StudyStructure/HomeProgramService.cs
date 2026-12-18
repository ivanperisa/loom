using ErrorOr;
using Loom.Application.Common;
using Loom.Application.Common.Errors;
using Loom.Application.Features.Catalog;
using Loom.Application.Interfaces;
using Loom.Domain.Entities;
using Loom.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Loom.Application.Features.StudyStructure;

public sealed class HomeProgramService(IAppDbContext db)
{
    /// <summary>The programme belongs to the home institution (there is one).</summary>
    public async Task<ErrorOr<HomeProgramResponse>> CreateAsync(HomeProgramRequest request, CancellationToken ct)
    {
        var institution = await db.Institutions.FirstOrDefaultAsync(i => i.Type == InstitutionType.Home, ct);
        if (institution is null) return CommonErrors.InstitutionNotFound;

        var program = new HomeProgram { InstitutionId = institution.Id };
        var applied = Apply(program, request);
        if (applied.IsError) return applied.Errors;

        db.HomePrograms.Add(program);
        await db.SaveChangesAsync(ct);
        return program.ToResponse();
    }

    public async Task<ErrorOr<HomeProgramResponse>> UpdateAsync(int programId, HomeProgramRequest request, CancellationToken ct)
    {
        var program = await db.HomePrograms.Include(p => p.Profiles).FirstOrDefaultAsync(p => p.Id == programId, ct);
        if (program is null) return StudyStructureErrors.ProgramNotFound;

        var applied = Apply(program, request);
        if (applied.IsError) return applied.Errors;

        // A shorter programme must still hold every slot of its profiles.
        var lastSemester = await db.HomeSlots.Where(s => s.Profile.ProgramId == programId).MaxAsync(s => (int?)s.Semester, ct);
        if (lastSemester > program.DurationSemesters) return StudyStructureErrors.SemesterOutOfRange(lastSemester.Value, program.DurationSemesters);

        await db.SaveChangesAsync(ct);
        return program.ToResponse();
    }

    public async Task<ErrorOr<Deleted>> DeleteAsync(int programId, CancellationToken ct)
    {
        var program = await db.HomePrograms.FindAsync([programId], ct);
        if (program is null) return StudyStructureErrors.ProgramNotFound;

        // The database would delete the profiles with it (cascade).
        if (await db.HomeProfiles.AnyAsync(p => p.ProgramId == programId, ct)) return StudyStructureErrors.InUse;

        db.HomePrograms.Remove(program);
        await db.SaveChangesAsync(ct);
        return Result.Deleted;
    }

    private static ErrorOr<Success> Apply(HomeProgram program, HomeProgramRequest request)
    {
        var name = request.Name.NullIfBlank();
        if (name is null) return StudyStructureErrors.NameRequired;
        if (!Enum.TryParse<StudyProgramLevel>(request.Level, out var level) || !Enum.IsDefined(level)) return StudyStructureErrors.InvalidLevel;
        if (request.DurationSemesters is < 1 or > 10) return StudyStructureErrors.InvalidDuration;

        program.Name = name;
        program.NameEn = request.NameEn.NullIfBlank();
        program.Level = level;
        program.DurationSemesters = request.DurationSemesters;
        return Result.Success;
    }
}

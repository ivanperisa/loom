using System.Text.RegularExpressions;
using ErrorOr;
using Loom.Application.Common;
using Loom.Application.Interfaces;
using Loom.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Loom.Application.Features.StudyStructure;

public sealed partial class HomeSlotTypeService(IAppDbContext db)
{
    public Task<List<HomeSlotTypeResponse>> ListAsync(CancellationToken ct) =>
        db.HomeSlotTypes.AsNoTracking().OrderBy(t => t.Id).Select(StudyStructureProjections.SlotType).ToListAsync(ct);

    public async Task<ErrorOr<HomeSlotTypeResponse>> CreateAsync(HomeSlotTypeRequest request, CancellationToken ct)
    {
        var slotType = new HomeSlotType();
        var applied = Apply(slotType, request);
        if (applied.IsError) return applied.Errors;

        db.HomeSlotTypes.Add(slotType);
        await db.SaveChangesAsync(ct);
        return slotType.ToResponse();
    }

    public async Task<ErrorOr<HomeSlotTypeResponse>> UpdateAsync(int slotTypeId, HomeSlotTypeRequest request, CancellationToken ct)
    {
        var slotType = await db.HomeSlotTypes.FindAsync([slotTypeId], ct);
        if (slotType is null) return StudyStructureErrors.SlotTypeNotFound;

        var applied = Apply(slotType, request);
        if (applied.IsError) return applied.Errors;

        await db.SaveChangesAsync(ct);
        return slotType.ToResponse();
    }

    public async Task<ErrorOr<Deleted>> DeleteAsync(int slotTypeId, CancellationToken ct)
    {
        var slotType = await db.HomeSlotTypes.FindAsync([slotTypeId], ct);
        if (slotType is null) return StudyStructureErrors.SlotTypeNotFound;

        if (await db.HomeSlots.AnyAsync(s => s.SlotTypeId == slotTypeId, ct)
            || await db.HomeCourseGroups.AnyAsync(g => g.CourseTypeId == slotTypeId, ct)) return StudyStructureErrors.InUse;

        db.HomeSlotTypes.Remove(slotType);
        await db.SaveChangesAsync(ct);
        return Result.Deleted;
    }

    private static ErrorOr<Success> Apply(HomeSlotType slotType, HomeSlotTypeRequest request)
    {
        var name = request.Name.NullIfBlank();
        if (name is null) return StudyStructureErrors.NameRequired;
        if (!ColorPattern().IsMatch(request.Color)) return StudyStructureErrors.InvalidColor;

        slotType.Name = name;
        slotType.NameEn = request.NameEn.NullIfBlank();
        slotType.Color = request.Color;
        return Result.Success;
    }

    [GeneratedRegex(@"^#[0-9a-fA-F]{6}\z")]
    private static partial Regex ColorPattern();
}

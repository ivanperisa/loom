using ErrorOr;
using Loom.Application.Common;
using Loom.Application.Common.Querying;
using Loom.Application.Interfaces;
using Loom.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Loom.Application.Features.StudyStructure;

/// <summary>Elective groups: the student picks a course from the group. Different groups may share an ISVU code.</summary>
public sealed class HomeCourseGroupService(IAppDbContext db)
{
    private static readonly ListSpec<HomeCourseGroup, HomeCourseGroupResponse> List = ListSpec.For<HomeCourseGroup>()
        .SearchIn(g => g.IsvuCode.ToString(), g => g.Name, g => g.NameEn)
        .SortBy("name", g => g.Name, isDefault: true)
        .SortBy("isvuCode", g => g.IsvuCode)
        .Project(StudyStructureProjections.CourseGroup);

    public Task<PagedResponse<HomeCourseGroupResponse>> ListAsync(ListQuery query, CancellationToken ct) =>
        db.HomeCourseGroups.AsNoTracking().ToPageAsync(List, query, ct);

    public async Task<ErrorOr<HomeCourseGroupResponse>> CreateAsync(HomeCourseGroupRequest request, CancellationToken ct)
    {
        var group = new HomeCourseGroup();
        var applied = await ApplyAsync(group, request, ct);
        if (applied.IsError) return applied.Errors;

        db.HomeCourseGroups.Add(group);
        await db.SaveChangesAsync(ct);
        return group.ToResponse();
    }

    public async Task<ErrorOr<HomeCourseGroupResponse>> UpdateAsync(int groupId, HomeCourseGroupRequest request, CancellationToken ct)
    {
        var group = await db.HomeCourseGroups.FindAsync([groupId], ct);
        if (group is null) return StudyStructureErrors.CourseGroupNotFound;

        var applied = await ApplyAsync(group, request, ct);
        if (applied.IsError) return applied.Errors;

        await db.SaveChangesAsync(ct);
        return group.ToResponse();
    }

    public async Task<ErrorOr<Deleted>> DeleteAsync(int groupId, CancellationToken ct)
    {
        var group = await db.HomeCourseGroups.FindAsync([groupId], ct);
        if (group is null) return StudyStructureErrors.CourseGroupNotFound;

        if (await db.HomeSlots.AnyAsync(s => s.CourseGroupId == groupId, ct)) return StudyStructureErrors.InUse;

        db.HomeCourseGroups.Remove(group);
        await db.SaveChangesAsync(ct);
        return Result.Deleted;
    }

    private async Task<ErrorOr<Success>> ApplyAsync(HomeCourseGroup group, HomeCourseGroupRequest request, CancellationToken ct)
    {
        var name = request.Name.NullIfBlank();
        if (name is null) return StudyStructureErrors.NameRequired;
        if (!await db.HomeSlotTypes.AnyAsync(t => t.Id == request.CourseTypeId, ct)) return StudyStructureErrors.SlotTypeNotFound;

        group.CourseTypeId = request.CourseTypeId;
        group.IsvuCode = request.IsvuCode;
        group.Name = name;
        group.NameEn = request.NameEn.NullIfBlank();
        return Result.Success;
    }
}

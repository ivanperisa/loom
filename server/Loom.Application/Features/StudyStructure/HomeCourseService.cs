using ErrorOr;
using Loom.Application.Common;
using Loom.Application.Common.Querying;
using Loom.Application.Interfaces;
using Loom.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Loom.Application.Features.StudyStructure;

public sealed class HomeCourseService(IAppDbContext db)
{
    private static readonly ListSpec<HomeCourse, HomeCourseResponse> List = ListSpec.For<HomeCourse>()
        .SearchIn(c => c.IsvuCode.ToString(), c => c.Name, c => c.NameEn)
        .SortBy("name", c => c.Name, isDefault: true)
        .SortBy("isvuCode", c => c.IsvuCode)
        .Project(StudyStructureProjections.Course);

    public Task<PagedResponse<HomeCourseResponse>> ListAsync(ListQuery query, CancellationToken ct) =>
        db.HomeCourses.AsNoTracking().ToPageAsync(List, query, ct);

    public async Task<ErrorOr<HomeCourseResponse>> CreateAsync(HomeCourseRequest request, CancellationToken ct)
    {
        var course = new HomeCourse();
        var applied = await ApplyAsync(course, request, ct);
        if (applied.IsError) return applied.Errors;

        db.HomeCourses.Add(course);
        await db.SaveChangesAsync(ct);
        return course.ToResponse();
    }

    public async Task<ErrorOr<HomeCourseResponse>> UpdateAsync(int courseId, HomeCourseRequest request, CancellationToken ct)
    {
        var course = await db.HomeCourses.FindAsync([courseId], ct);
        if (course is null) return StudyStructureErrors.CourseNotFound;

        var applied = await ApplyAsync(course, request, ct);
        if (applied.IsError) return applied.Errors;

        await db.SaveChangesAsync(ct);
        return course.ToResponse();
    }

    public async Task<ErrorOr<Deleted>> DeleteAsync(int courseId, CancellationToken ct)
    {
        var course = await db.HomeCourses.FindAsync([courseId], ct);
        if (course is null) return StudyStructureErrors.CourseNotFound;

        if (await db.HomeSlots.AnyAsync(s => s.CourseId == courseId, ct)) return StudyStructureErrors.InUse;

        db.HomeCourses.Remove(course);
        await db.SaveChangesAsync(ct);
        return Result.Deleted;
    }

    private async Task<ErrorOr<Success>> ApplyAsync(HomeCourse course, HomeCourseRequest request, CancellationToken ct)
    {
        var name = request.Name.NullIfBlank();
        if (request.IsvuCode <= 0) return StudyStructureErrors.IsvuCodeRequired;
        if (name is null) return StudyStructureErrors.NameRequired;
        if (await db.HomeCourses.AnyAsync(c => c.Id != course.Id && c.IsvuCode == request.IsvuCode, ct)) return StudyStructureErrors.DuplicateIsvuCode;

        course.IsvuCode = request.IsvuCode;
        course.Name = name;
        course.NameEn = request.NameEn.NullIfBlank();
        return Result.Success;
    }
}

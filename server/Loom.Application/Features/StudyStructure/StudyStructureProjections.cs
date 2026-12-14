using System.Linq.Expressions;
using Loom.Application.Features.Catalog;
using Loom.Domain.Entities;

namespace Loom.Application.Features.StudyStructure;

public static class StudyStructureProjections
{
    public static readonly Expression<Func<HomeSlotType, HomeSlotTypeResponse>> SlotType = t => new HomeSlotTypeResponse(t.Id, t.Name, t.NameEn, t.Color);

    public static readonly Expression<Func<HomeCourse, HomeCourseResponse>> Course = c => new HomeCourseResponse(c.Id, c.IsvuCode, c.Name, c.NameEn);

    public static readonly Expression<Func<HomeCourseGroup, HomeCourseGroupResponse>> CourseGroup = g => new HomeCourseGroupResponse(
        g.Id, g.CourseTypeId, g.IsvuCode, g.Name, g.NameEn);

    private static readonly Func<HomeSlotType, HomeSlotTypeResponse> SlotTypeCompiled = SlotType.Compile();
    private static readonly Func<HomeCourse, HomeCourseResponse> CourseCompiled = Course.Compile();
    private static readonly Func<HomeCourseGroup, HomeCourseGroupResponse> CourseGroupCompiled = CourseGroup.Compile();

    public static HomeSlotTypeResponse ToResponse(this HomeSlotType slotType) => SlotTypeCompiled(slotType);
    public static HomeCourseResponse ToResponse(this HomeCourse course) => CourseCompiled(course);
    public static HomeCourseGroupResponse ToResponse(this HomeCourseGroup group) => CourseGroupCompiled(group);

    /// <summary>Needs Profiles loaded.</summary>
    public static HomeProgramResponse ToResponse(this HomeProgram program) => new(
        program.Id, program.Name, program.NameEn, program.Level, program.DurationSemesters,
        program.Profiles.OrderBy(p => p.Id).Select(p => p.ToResponse()).ToList());
}

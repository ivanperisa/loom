namespace Loom.Application.Features.StudyStructure;

// ---- programmes and profiles (read through GET /api/home-programs, same responses)
public record HomeProgramRequest(string Name, string? NameEn, string Level, int DurationSemesters);
public record HomeProfileRequest(string Name, string? NameEn);

// ---- slot grid of one profile
/// <summary>The whole grid: a known id changes that slot, id 0 adds one, slots left out are removed.</summary>
public record SaveHomeProfileSlotsRequest(List<HomeProfileSlotRequest> Slots);

public record HomeProfileSlotRequest(
    int Id, int Semester, int SlotPosition, int Ects, int CourseTypeId, int? CourseId, int? CourseGroupId);

public record HomeProfileSlotsResponse(List<HomeProfileSlotResponse> Slots);

public record HomeProfileSlotResponse(
    int Id,
    int Semester,
    int SlotPosition,
    int Ects,
    int CourseTypeId,
    string CourseTypeName,
    string? CourseTypeNameEn,
    string Color,
    int? CourseId,
    int? CourseIsvuCode,
    string? CourseName,
    string? CourseNameEn,
    int? CourseGroupId,
    int? CourseGroupIsvuCode,
    string? CourseGroupName,
    string? CourseGroupNameEn,
    int ExchangeCount);

// ---- slot types
public record HomeSlotTypeRequest(string Name, string? NameEn, string Color);
public record HomeSlotTypeResponse(int Id, string Name, string? NameEn, string Color);

// ---- home courses
public record HomeCourseRequest(int IsvuCode, string Name, string? NameEn);
public record HomeCourseResponse(int Id, int IsvuCode, string Name, string? NameEn);

// ---- course groups
public record HomeCourseGroupRequest(int CourseTypeId, int? IsvuCode, string Name, string? NameEn);
public record HomeCourseGroupResponse(int Id, int CourseTypeId, int? IsvuCode, string Name, string? NameEn);

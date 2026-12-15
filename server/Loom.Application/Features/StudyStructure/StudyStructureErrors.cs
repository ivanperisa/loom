using ErrorOr;

namespace Loom.Application.Features.StudyStructure;

public static class StudyStructureErrors
{
    public static Error NameRequired => Error.Validation("INVALID_NAME", "Name is required.");
    public static Error InvalidLevel => Error.Validation("INVALID_LEVEL", "Invalid study program level.");
    public static Error InvalidDuration => Error.Validation("INVALID_STUDY_SEMESTER", "A programme lasts between 1 and 10 semesters.");
    public static Error InvalidColor => Error.Validation("INVALID_COLOR", "Color must be a hex value like #e2efda.");
    public static Error IsvuCodeRequired => Error.Validation("INVALID_CODE", "ISVU code is required.");
    public static Error DuplicateIsvuCode => Error.Conflict("DUPLICATE_CODE", "A course with this ISVU code already exists.");

    public static Error ProgramNotFound => Error.NotFound("HOME_PROGRAM_NOT_FOUND", "Home programme not found.");
    public static Error ProfileNotFound => Error.NotFound("HOME_PROFILE_NOT_FOUND", "Home profile not found.");
    public static Error SlotTypeNotFound => Error.NotFound("SLOT_TYPE_NOT_FOUND", "Slot type not found.");
    public static Error CourseNotFound => Error.NotFound("COURSE_NOT_FOUND", "Course not found.");
    public static Error CourseGroupNotFound => Error.NotFound("COURSE_GROUP_NOT_FOUND", "Course group not found.");

    /// <summary>Same code as the database's foreign key check (<c>ApiExceptionHandler</c>).</summary>
    public static Error InUse => Error.Conflict("IN_USE", "This record is still referenced by other data.");

    public static Error SlotNotInProfile(int slotId) => Error.Validation("SLOT_NOT_IN_PROFILE", $"Home slot {slotId} does not belong to this profile.", new Dictionary<string, object> { ["slotId"] = slotId });
    public static Error SlotSourceInvalid(int semester, int slotPosition) => Error.Validation("SLOT_SOURCE_INVALID", $"Semester {semester}: the slot starting at column {slotPosition} needs either a course or a course group.", new Dictionary<string, object> { ["semester"] = semester, ["slotPosition"] = slotPosition });
    public static Error SemesterOutOfRange(int semester, int durationSemesters) => Error.Validation("SEMESTER_OUT_OF_RANGE", $"Semester {semester} is outside the programme, which has {durationSemesters}.", new Dictionary<string, object> { ["semester"] = semester, ["durationSemesters"] = durationSemesters });
    public static Error SlotPositionInvalid(int semester, int slotPosition) => Error.Validation("SLOT_POSITION_INVALID", $"Semester {semester}: the slot starting at column {slotPosition} overlaps another one or does not fit in 30 columns.", new Dictionary<string, object> { ["semester"] = semester, ["slotPosition"] = slotPosition });
    public static Error SemesterEctsInvalid(int semester, int ects) => Error.Validation("SEMESTER_ECTS_INVALID", $"Semester {semester} has {ects} ECTS, but it must have exactly 30.", new Dictionary<string, object> { ["semester"] = semester, ["ects"] = ects });
    public static Error SlotInUse(int slotId, int exchangeCount) => Error.Conflict("SLOT_IN_USE", $"Home slot {slotId} cannot be changed or removed because exchanges use it ({exchangeCount}). Clone the profile and edit the copy.", new Dictionary<string, object> { ["slotId"] = slotId, ["exchangeCount"] = exchangeCount });
}

using ErrorOr;
using Loom.Application.Common.Querying;
using Loom.Application.Features.Catalog;
using Loom.Application.Features.Planning;
using Loom.Application.Features.StudyStructure;
using Loom.Domain.Entities;
using Loom.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Loom.IntegrationTests;

public class StudyStructureTests(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    // Reference data: "Obavezni predmeti" / "Izborni kolegij", one course and one group.
    private const int MandatoryType = 1, ElectiveType = 4, CourseId = 1, GroupId = 103;

    private static int _isvuCode = 900000;
    private static int NextIsvuCode() => Interlocked.Increment(ref _isvuCode);

    [Fact]
    public async Task Programmes_and_profiles_are_edited_and_the_cached_list_stays_fresh()
    {
        var program = await NewProgram(duration: 6);
        Assert.Equal((StudyProgramLevel.Undergraduate, 6), (program.Level, program.DurationSemesters));
        Assert.Empty((await ListedProgram(program.Id))!.Profiles);

        var profile = await Ok<HomeProfileService, HomeProfileResponse>(s => s.CreateAsync(program.Id, new HomeProfileRequest(" Profil ", " "), Ct));
        Assert.Equal(("Profil", null), (profile.Name, profile.NameEn));
        Assert.Equal([profile], (await ListedProgram(program.Id))!.Profiles);

        var updated = await Ok<HomeProgramService, HomeProgramResponse>(s => s.UpdateAsync(program.Id, new HomeProgramRequest("Novi naziv", "New name", "Graduate", 4), Ct));
        Assert.Equal([profile], updated.Profiles);
        Assert.Equal(("Novi naziv", StudyProgramLevel.Graduate, 4), (updated.Name, updated.Level, updated.DurationSemesters));
        Assert.Equal("Novi naziv", (await ListedProgram(program.Id))!.Name);

        await Ok<HomeProfileService, HomeProfileResponse>(s => s.UpdateAsync(profile.Id, new HomeProfileRequest("Drugi profil", "Other profile"), Ct));
        Assert.Equal("Drugi profil", Assert.Single((await ListedProgram(program.Id))!.Profiles).Name);

        // A programme with profiles stays; without them it can go.
        Assert.Equal("IN_USE", (await Call<HomeProgramService, Deleted>(s => s.DeleteAsync(program.Id, Ct))).FirstError.Code);
        await Ok<HomeProfileService, Deleted>(s => s.DeleteAsync(profile.Id, Ct));
        await Ok<HomeProgramService, Deleted>(s => s.DeleteAsync(program.Id, Ct));
        Assert.Null(await ListedProgram(program.Id));
    }

    [Theory]
    [InlineData(" ", "Graduate", 4, "INVALID_NAME")]
    [InlineData("Naziv", "Master", 4, "INVALID_LEVEL")]
    [InlineData("Naziv", "7", 4, "INVALID_LEVEL")]
    [InlineData("Naziv", "Graduate", 0, "INVALID_STUDY_SEMESTER")]
    public async Task An_invalid_programme_is_refused(string name, string level, int duration, string code) =>
        Assert.Equal(code, (await Call<HomeProgramService, HomeProgramResponse>(
            s => s.CreateAsync(new HomeProgramRequest(name, null, level, duration), Ct))).FirstError.Code);

    [Fact]
    public async Task A_profile_with_exchanges_cannot_be_deleted()
    {
        var (partner, _) = await NewPartner();
        await NewExchange(await NewUser(), partner, coordinator: null);

        Assert.Equal("IN_USE", (await Call<HomeProfileService, Deleted>(s => s.DeleteAsync(ProfileId, Ct))).FirstError.Code);
    }

    [Fact]
    public async Task Saving_the_grid_adds_changes_and_removes_slots()
    {
        var profile = await NewProfile(duration: 6);

        var created = (await Save(profile, Course(0, semester: 5, position: 1, ects: 10), Group(0, semester: 5, position: 11, ects: 20), Group(0, semester: 6, position: 1, ects: 30))).Slots;
        Assert.Equal([(5, 1), (5, 11), (6, 1)], created.Select(s => (s.Semester, s.SlotPosition)));
        Assert.Equal((CourseId, 222496, "Napredni algoritmi i strukture podataka", null), (created[0].CourseId, created[0].CourseIsvuCode, created[0].CourseName, created[0].CourseGroupId));
        Assert.Equal((GroupId, 18760, "Izborni kolegij", null), (created[1].CourseGroupId, created[1].CourseGroupIsvuCode, created[1].CourseGroupName, created[1].CourseId));
        Assert.Equal(("Obavezni predmeti", "#e2efda", 0), (created[0].CourseTypeName, created[0].Color, created[0].ExchangeCount));

        // The first slot becomes a group in another column, the second is left out, a new one takes its place.
        var changed = (await Save(profile, Group(created[0].Id, semester: 5, position: 21, ects: 10), created[2].ToRequest(), Course(0, semester: 5, position: 1, ects: 20))).Slots;
        Assert.Equal([(5, 1), (5, 21), (6, 1)], changed.Select(s => (s.Semester, s.SlotPosition)));
        Assert.Equal([created[0].Id, created[2].Id], changed.Skip(1).Select(s => s.Id));
        Assert.Equal((null, GroupId, ElectiveType), (changed[1].CourseId, changed[1].CourseGroupId, changed[1].CourseTypeId));

        Assert.Equal(changed, (await Ok<HomeProfileSlotService, HomeProfileSlotsResponse>(s => s.GetAsync(profile, Ct))).Slots);
        Assert.Empty((await Save(profile)).Slots);
    }

    [Fact]
    public async Task A_grid_that_keeps_every_rule_is_saved()
    {
        // One source per slot, semester 3 is the last one, the slots touch and end at column 30, semester 2 stays empty.
        var profile = await NewProfile(duration: 3);

        var saved = (await Save(profile, Course(0, 1, position: 1, ects: 20), Group(0, 1, position: 21, ects: 10), Course(0, semester: 3, position: 1, ects: 30))).Slots;

        Assert.Equal([(1, 1, 20), (1, 21, 10), (3, 1, 30)], saved.Select(s => (s.Semester, s.SlotPosition, s.Ects)));
    }

    [Fact]
    public async Task An_invalid_grid_is_refused_and_nothing_is_saved()
    {
        var profile = await NewProfile(duration: 2);
        var slot = Assert.Single((await Save(profile, Course(0, semester: 1, position: 1, ects: 30))).Slots).ToRequest();

        // The saved slot shrinks to columns 1-20; the slot under test would fill columns 21-30.
        async Task<Error> Refused(string code, HomeProfileSlotRequest invalid)
        {
            var result = await Call<HomeProfileSlotService, HomeProfileSlotsResponse>(
                s => s.SaveAsync(profile, new SaveHomeProfileSlotsRequest([slot with { Ects = 20 }, invalid]), Ct));
            Assert.Equal(code, result.FirstError.Code);
            return result.FirstError;
        }

        await Refused("SLOT_SOURCE_INVALID", Course(0, 1, 21, 10) with { CourseGroupId = GroupId });
        await Refused("SLOT_SOURCE_INVALID", Course(0, 1, 21, 10) with { CourseId = null });
        await Refused("SEMESTER_OUT_OF_RANGE", Course(0, semester: 3, position: 21, ects: 10));
        await Refused("SEMESTER_OUT_OF_RANGE", Course(0, semester: 0, position: 21, ects: 10));
        await Refused("SLOT_POSITION_INVALID", Course(0, 1, position: 20, ects: 10));   // overlaps column 20
        await Refused("SLOT_POSITION_INVALID", Course(0, 1, position: 22, ects: 10));   // ends at column 31
        await Refused("SLOT_POSITION_INVALID", Course(0, 1, position: 21, ects: 0));
        var ects = await Refused("SEMESTER_ECTS_INVALID", Course(0, 1, 21, ects: 5));
        Assert.Equal((1, 25), ((int)ects.Metadata!["semester"], (int)ects.Metadata["ects"]));
        await Refused("SLOT_TYPE_NOT_FOUND", Course(0, 1, 21, 10) with { CourseTypeId = -1 });
        await Refused("COURSE_NOT_FOUND", Course(0, 1, 21, 10) with { CourseId = -1 });
        await Refused("COURSE_GROUP_NOT_FOUND", Group(0, 1, 21, 10) with { CourseGroupId = -1 });
        await Refused("SLOT_NOT_IN_PROFILE", Course(Slot1, 1, 21, 10));                 // belongs to another profile
        await Refused("SLOT_NOT_IN_PROFILE", slot with { SlotPosition = 21, Ects = 10 }); // the same slot twice

        Assert.Equal(30, Assert.Single((await Ok<HomeProfileSlotService, HomeProfileSlotsResponse>(s => s.GetAsync(profile, Ct))).Slots).Ects);
        Assert.Equal("HOME_PROFILE_NOT_FOUND", (await Call<HomeProfileSlotService, HomeProfileSlotsResponse>(s => s.GetAsync(-1, Ct))).FirstError.Code);
    }

    [Fact]
    public async Task A_programme_is_not_shortened_below_its_slots()
    {
        var program = await NewProgram(duration: 4);
        var profile = (await Ok<HomeProfileService, HomeProfileResponse>(s => s.CreateAsync(program.Id, new HomeProfileRequest("Profil", null), Ct))).Id;
        await Save(profile, Course(0, semester: 4, position: 1, ects: 30));
        var shorter = new HomeProgramRequest(program.Name, null, "Undergraduate", 3);

        var refused = (await Call<HomeProgramService, HomeProgramResponse>(s => s.UpdateAsync(program.Id, shorter, Ct))).FirstError;
        Assert.Equal(("SEMESTER_OUT_OF_RANGE", 4, 3), (refused.Code, (int)refused.Metadata!["semester"], (int)refused.Metadata["durationSemesters"]));

        // Without the slot in semester 4 it can be shortened.
        await Save(profile);
        Assert.Equal(3, (await Ok<HomeProgramService, HomeProgramResponse>(s => s.UpdateAsync(program.Id, shorter, Ct))).DurationSemesters);
    }

    [Fact]
    public async Task A_slot_that_an_exchange_uses_cannot_be_changed_or_removed()
    {
        var profile = await NewProfile(duration: 4);
        var slots = (await Save(profile, Course(0, 3, 1, 10), Course(0, 3, 11, 10), Course(0, 3, 21, 10))).Slots;
        var (partner, courses) = await NewPartner();
        var student = await NewUser();
        await Db(db =>
        {
            db.Exchanges.Add(new Exchange
            {
                StudentId = student, HomeProfileId = profile, PartnerInstitutionId = partner, AcademicYear = "2025/2026",
                SemesterType = ExchangeSemester.Winter, StudySemesters = [3],
                LearningAgreement = new LearningAgreement
                {
                    Entries = [new LearningAgreementEntry { HomeSlotId = slots[0].Id, Mode = SlotMode.AtExchange, PartnerCourseId = courses["A"], AwardedEcts = 2 }],
                },
            });
            return db.SaveChangesAsync(Ct);
        });
        var (used, free1, free2) = (slots[0].ToRequest(), slots[1].ToRequest(), slots[2].ToRequest());

        async Task Refused(params HomeProfileSlotRequest[] grid)
        {
            var error = (await Call<HomeProfileSlotService, HomeProfileSlotsResponse>(s => s.SaveAsync(profile, new SaveHomeProfileSlotsRequest([.. grid]), Ct))).FirstError;
            Assert.Equal((ErrorType.Conflict, "SLOT_IN_USE"), (error.Type, error.Code));
            Assert.Equal((used.Id, 1), ((int)error.Metadata!["slotId"], (int)error.Metadata["exchangeCount"]));
        }

        await Refused();                                                                 // removed with the whole grid
        await Refused(free1 with { SlotPosition = 1, Ects = 20 }, free2);                 // removed, its columns taken
        await Refused(used with { SlotPosition = 11 }, free1 with { SlotPosition = 1 }, free2);   // moved
        await Refused(used with { CourseTypeId = ElectiveType }, free1, free2);          // another type
        await Refused(used with { CourseId = null, CourseGroupId = GroupId }, free1, free2);   // a group instead of the course

        // Sent back unchanged, it lets the slots around it change.
        var saved = (await Save(profile, used, free1 with { Ects = 20 })).Slots;
        Assert.Equal([(used.Id, 10, 1), (free1.Id, 20, 0)], saved.Select(s => (s.Id, s.Ects, s.ExchangeCount)));
    }

    [Fact]
    public async Task Exchange_count_is_the_number_of_different_exchanges_on_a_slot()
    {
        var profile = await NewProfile(duration: 4);
        var slots = (await Save(profile, Course(0, 3, 1, 10), Course(0, 3, 11, 10), Course(0, 3, 21, 10))).Slots;
        var (partner, courses) = await NewPartner();
        var student = await NewUser();
        await Db(async db =>
        {
            Exchange NewOne() => new()
            {
                StudentId = student, HomeProfileId = profile, PartnerInstitutionId = partner, AcademicYear = "2025/2026",
                SemesterType = ExchangeSemester.Winter, StudySemesters = [3],
            };
            LearningAgreementEntry Entry(int slot, string course, bool deleted = false) => new()
            {
                HomeSlotId = slots[slot].Id, Mode = SlotMode.AtExchange, PartnerCourseId = courses[course], AwardedEcts = 2, IsDeleted = deleted,
            };
            // First slot: two exchanges, one of them twice and in both documents. Second slot: only a removed entry.
            var first = NewOne();
            first.LearningAgreement = new LearningAgreement { Entries = [Entry(0, "A"), Entry(0, "B"), Entry(1, "C", deleted: true)] };
            first.Recognition = new Recognition
            {
                Entries = [new RecognitionEntry { PartnerCourseId = courses["A"], Placements = [new MappingSchemeEntry { HomeSlotId = slots[0].Id, AwardedEcts = 2 }] }],
            };
            var second = NewOne();
            second.LearningAgreement = new LearningAgreement { Entries = [Entry(0, "A")] };
            db.Exchanges.AddRange(first, second);
            return await db.SaveChangesAsync(Ct);
        });

        var counts = (await Ok<HomeProfileSlotService, HomeProfileSlotsResponse>(s => s.GetAsync(profile, Ct))).Slots.Select(s => s.ExchangeCount);

        Assert.Equal([2, 1, 0], counts);
    }

    [Fact]
    public async Task Slot_types_are_listed_created_changed_and_deleted()
    {
        var created = await Ok<HomeSlotTypeService, HomeSlotTypeResponse>(s => s.CreateAsync(new HomeSlotTypeRequest("Praksa", "Internship", "#AABBCC"), Ct));
        var updated = await Ok<HomeSlotTypeService, HomeSlotTypeResponse>(s => s.UpdateAsync(created.Id, new HomeSlotTypeRequest("Stručna praksa", null, "#112233"), Ct));
        Assert.Equal(new HomeSlotTypeResponse(created.Id, "Stručna praksa", null, "#112233"), updated);
        Assert.Contains(updated, await SlotTypes());

        Assert.Equal("INVALID_COLOR", (await Call<HomeSlotTypeService, HomeSlotTypeResponse>(s => s.CreateAsync(new HomeSlotTypeRequest("Praksa", null, "red"), Ct))).FirstError.Code);

        // A group is enough to keep a type, even without slots.
        var group = await Ok<HomeCourseGroupService, HomeCourseGroupResponse>(s => s.CreateAsync(new HomeCourseGroupRequest(created.Id, null, "Grupa", null), Ct));
        Assert.Equal("IN_USE", (await Call<HomeSlotTypeService, Deleted>(s => s.DeleteAsync(created.Id, Ct))).FirstError.Code);
        await Ok<HomeCourseGroupService, Deleted>(s => s.DeleteAsync(group.Id, Ct));
        await Ok<HomeSlotTypeService, Deleted>(s => s.DeleteAsync(created.Id, Ct));
        Assert.DoesNotContain(await SlotTypes(), t => t.Id == created.Id);

        async Task<List<HomeSlotTypeResponse>> SlotTypes() => await Ok<HomeSlotTypeService, List<HomeSlotTypeResponse>>(async s => await s.ListAsync(Ct));
    }

    [Fact]
    public async Task Home_courses_are_searched_created_changed_and_deleted()
    {
        var code = NextIsvuCode();
        var created = await Ok<HomeCourseService, HomeCourseResponse>(s => s.CreateAsync(new HomeCourseRequest(code, "Čvrstoća", "Strength"), Ct));
        Assert.Equal([created], (await Search(code.ToString())).Items);
        Assert.Contains(created, (await Search("cvrstoca")).Items);

        Assert.Equal("DUPLICATE_CODE", (await Call<HomeCourseService, HomeCourseResponse>(s => s.CreateAsync(new HomeCourseRequest(code, "Drugi", null), Ct))).FirstError.Code);
        Assert.Equal("INVALID_CODE", (await Call<HomeCourseService, HomeCourseResponse>(s => s.CreateAsync(new HomeCourseRequest(0, "Drugi", null), Ct))).FirstError.Code);

        // Its own code is not a duplicate.
        var updated = await Ok<HomeCourseService, HomeCourseResponse>(s => s.UpdateAsync(created.Id, new HomeCourseRequest(code, "Novi naziv", null), Ct));
        Assert.Equal(new HomeCourseResponse(created.Id, code, "Novi naziv", null), updated);

        Assert.Equal("IN_USE", (await Call<HomeCourseService, Deleted>(s => s.DeleteAsync(CourseId, Ct))).FirstError.Code);
        await Ok<HomeCourseService, Deleted>(s => s.DeleteAsync(created.Id, Ct));
        Assert.Equal("COURSE_NOT_FOUND", (await Call<HomeCourseService, Deleted>(s => s.DeleteAsync(created.Id, Ct))).FirstError.Code);

        async Task<PagedResponse<HomeCourseResponse>> Search(string term) =>
            await Ok<HomeCourseService, PagedResponse<HomeCourseResponse>>(async s => await s.ListAsync(new ListQuery { Search = term }, Ct));
    }

    [Fact]
    public async Task Course_groups_are_searched_created_changed_and_deleted()
    {
        var code = NextIsvuCode();
        var created = await Ok<HomeCourseGroupService, HomeCourseGroupResponse>(s => s.CreateAsync(new HomeCourseGroupRequest(ElectiveType, code, "Izborna grupa", null), Ct));
        Assert.Equal([created], (await Search(code.ToString())).Items);

        // The ISVU code is optional and may repeat.
        var updated = await Ok<HomeCourseGroupService, HomeCourseGroupResponse>(s => s.UpdateAsync(created.Id, new HomeCourseGroupRequest(MandatoryType, null, $"Grupa {code}", "Group"), Ct));
        Assert.Equal(new HomeCourseGroupResponse(created.Id, MandatoryType, null, $"Grupa {code}", "Group"), updated);
        Assert.Equal([updated], (await Search($"grupa {code}")).Items);

        Assert.Equal("SLOT_TYPE_NOT_FOUND", (await Call<HomeCourseGroupService, HomeCourseGroupResponse>(s => s.CreateAsync(new HomeCourseGroupRequest(-1, null, "Grupa", null), Ct))).FirstError.Code);
        Assert.Equal("IN_USE", (await Call<HomeCourseGroupService, Deleted>(s => s.DeleteAsync(GroupId, Ct))).FirstError.Code);
        await Ok<HomeCourseGroupService, Deleted>(s => s.DeleteAsync(created.Id, Ct));
        Assert.Equal("COURSE_GROUP_NOT_FOUND", (await Call<HomeCourseGroupService, Deleted>(s => s.DeleteAsync(created.Id, Ct))).FirstError.Code);

        async Task<PagedResponse<HomeCourseGroupResponse>> Search(string term) =>
            await Ok<HomeCourseGroupService, PagedResponse<HomeCourseGroupResponse>>(async s => await s.ListAsync(new ListQuery { Search = term }, Ct));
    }

    // ---- helpers

    private Task<HomeProgramResponse> NewProgram(int duration) =>
        Ok<HomeProgramService, HomeProgramResponse>(s => s.CreateAsync(new HomeProgramRequest($"Studij {Guid.NewGuid():N}", null, "Undergraduate", duration), Ct));

    private async Task<int> NewProfile(int duration)
    {
        var program = await NewProgram(duration);
        return (await Ok<HomeProfileService, HomeProfileResponse>(s => s.CreateAsync(program.Id, new HomeProfileRequest("Profil", null), Ct))).Id;
    }

    /// <summary>The programme as GET /api/home-programs returns it (cached).</summary>
    private async Task<HomeProgramResponse?> ListedProgram(int id) =>
        (await Ok<HomeCatalogService, List<HomeProgramResponse>>(async s => await s.GetHomeProgramsAsync(Ct))).Find(p => p.Id == id);

    private Task<HomeProfileSlotsResponse> Save(int profile, params HomeProfileSlotRequest[] slots) =>
        Ok<HomeProfileSlotService, HomeProfileSlotsResponse>(s => s.SaveAsync(profile, new SaveHomeProfileSlotsRequest([.. slots]), Ct));

    private static HomeProfileSlotRequest Course(int id, int semester, int position, int ects) => new(id, semester, position, ects, MandatoryType, CourseId, null);
    private static HomeProfileSlotRequest Group(int id, int semester, int position, int ects) => new(id, semester, position, ects, ElectiveType, null, GroupId);
}

internal static class HomeProfileSlotExtensions
{
    public static HomeProfileSlotRequest ToRequest(this HomeProfileSlotResponse s) =>
        new(s.Id, s.Semester, s.SlotPosition, s.Ects, s.CourseTypeId, s.CourseId, s.CourseGroupId);
}

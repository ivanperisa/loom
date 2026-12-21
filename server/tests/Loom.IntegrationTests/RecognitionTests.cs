using Loom.Application.Features.Completion;
using Loom.Application.Features.Documents;
using Loom.Application.Features.Planning;
using Loom.Domain.Enums;

namespace Loom.IntegrationTests;

/// <summary>"Start final recognition", table 1 from the approved learning agreement, results (grades + mapping scheme), approval.</summary>
public class RecognitionTests(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private sealed record Setup(int Student, int Coordinator, Guid Exchange, Dictionary<string, int> Courses);

    /// <summary>Learning agreement with A (5) and B (6, split over two slots: 3 + 3), approved.</summary>
    private async Task<Setup> ApprovedExchange()
    {
        var student = await NewUser();
        var coordinator = await NewUser(UserRole.Coordinator);
        var (partner, courses) = await NewPartner();
        var exchange = await NewExchange(student, partner, coordinator);
        await SaveLearningAgreement(exchange, student, AtExchange(Slot1, courses["A"], 5), AtExchange(Slot2, courses["B"], 3), AtExchange(Slot3, courses["B"], 3));
        await Approve(exchange, coordinator);
        return new Setup(student, coordinator, exchange, courses);
    }

    private async Task<Setup> StartedExchange()
    {
        var s = await ApprovedExchange();
        await Ok<RecognitionService, RecognitionResponse>(x => x.StartAsync(s.Exchange, Ct), actor: s.Student);
        return s;
    }

    private Task<RecognitionResponse> Get(Setup s) =>
        Ok<RecognitionService, RecognitionResponse>(x => x.GetAsync(s.Exchange, Ct), actor: s.Student);

    private Task<MappingSchemeResponse> Scheme(Setup s) =>
        Ok<MappingSchemeService, MappingSchemeResponse>(x => x.GetAsync(s.Exchange, Ct), actor: s.Student);

    private Task<ErrorOr.ErrorOr<RecognitionResponse>> SaveGrades(Setup s, params CourseGradesRequest[] grades) =>
        Call<RecognitionService, RecognitionResponse>(x => x.SaveGradesAsync(s.Exchange, new SaveGradesRequest([.. grades]), Ct), actor: s.Student);

    private Task<ErrorOr.ErrorOr<RecognitionResponse>> SetStatus(Setup s, int actor, string status) =>
        Call<RecognitionService, RecognitionResponse>(x => x.SetStatusAsync(s.Exchange, new UpdateRecognitionStatusRequest(status), Ct), actor: actor);

    private static CourseGradesRequest Passed(int courseId, string grade = "A") => new(courseId, "Passed", "1.0", grade, "5", new DateOnly(2026, 2, 1));

    [Fact]
    public async Task Final_recognition_starts_only_from_an_approved_la_and_only_once()
    {
        var student = await NewUser();
        var coordinator = await NewUser(UserRole.Coordinator);
        var (partner, courses) = await NewPartner();
        var exchange = await NewExchange(student, partner, coordinator);
        await SaveLearningAgreement(exchange, student, AtExchange(Slot1, courses["A"], 5));

        var early = await Call<RecognitionService, RecognitionResponse>(x => x.StartAsync(exchange, Ct), actor: student);
        Assert.Equal("LEARNING_AGREEMENT_NOT_APPROVED", early.FirstError.Code);

        await Approve(exchange, coordinator);
        var started = await Ok<RecognitionService, RecognitionResponse>(x => x.StartAsync(exchange, Ct), actor: student);
        Assert.True(started.IsStarted);
        Assert.False(started.CanStart);

        var again = await Call<RecognitionService, RecognitionResponse>(x => x.StartAsync(exchange, Ct), actor: coordinator);
        Assert.Equal("RECOGNITION_ALREADY_STARTED", again.FirstError.Code);
    }

    [Fact]
    public async Task Table_1_is_the_latest_approved_version_never_the_draft()
    {
        var s = await ApprovedExchange();
        await Reopen(s.Exchange, s.Coordinator);
        await SaveLearningAgreement(s.Exchange, s.Student, AtExchange(Slot1, s.Courses["C"], 5));

        var recognition = await Get(s);

        Assert.Equal(1, recognition.AgreedVersionNo);
        Assert.Equal(["A", "B", "B"], recognition.Agreed.Select(e => e.PartnerCourseCode).Order());
        Assert.False(recognition.CanStart);   // the learning agreement is a draft again
    }

    [Fact]
    public async Task Before_the_first_approval_the_saved_la_is_shown_as_a_preview()
    {
        var student = await NewUser();
        var coordinator = await NewUser(UserRole.Coordinator);
        var (partner, courses) = await NewPartner();
        var exchange = await NewExchange(student, partner, coordinator);
        await SaveLearningAgreement(exchange, student, AtExchange(Slot1, courses["A"], 5), AtExchange(Slot2, courses["B"], 3));

        var draft = await Ok<RecognitionService, RecognitionResponse>(x => x.GetAsync(exchange, Ct), actor: coordinator);
        Assert.Empty(draft.Agreed);
        Assert.Null(draft.AgreedVersionNo);
        Assert.Equal([("A", 5m), ("B", 3m)], draft.Proposed.Select(e => (e.PartnerCourseCode, e.AwardedEcts)).Order());

        await Approve(exchange, coordinator);
        var approved = await Ok<RecognitionService, RecognitionResponse>(x => x.GetAsync(exchange, Ct), actor: coordinator);
        Assert.Equal(["A", "B"], approved.Agreed.Select(e => e.PartnerCourseCode).Order());
        Assert.Empty(approved.Proposed);
    }

    [Fact]
    public async Task Starting_freezes_the_la_for_good_and_copies_the_approved_version_into_the_results()
    {
        var s = await StartedExchange();

        var scheme = await Scheme(s);
        Assert.Equal([(Slot1, 5m), (Slot2, 3m), (Slot3, 3m)], scheme.Entries.Select(e => (e.HomeSlotId, e.AwardedEcts)).Order());

        var save = await Call<LearningAgreementService, LearningAgreementResponse>(x =>
            x.SaveAsync(s.Exchange, new SaveLearningAgreementRequest([AtExchange(Slot1, s.Courses["A"], 5)]), Ct), actor: s.Student);
        Assert.Equal("LEARNING_AGREEMENT_CONCLUDED", save.FirstError.Code);
        Assert.Equal("LEARNING_AGREEMENT_CONCLUDED", (await SetLearningAgreementStatus(s.Exchange, s.Coordinator, "Draft")).FirstError.Code);
        Assert.True((await Ok<LearningAgreementService, LearningAgreementResponse>(x => x.GetAsync(s.Exchange, Ct), actor: s.Student)).IsConcluded);
    }

    [Fact]
    public async Task Grades_need_a_started_recognition_and_are_one_result_per_course()
    {
        var s = await ApprovedExchange();
        Assert.Equal("RECOGNITION_NOT_STARTED", (await SaveGrades(s, Passed(s.Courses["A"]))).FirstError.Code);

        await Ok<RecognitionService, RecognitionResponse>(x => x.StartAsync(s.Exchange, Ct), actor: s.Student);
        Assert.False((await SaveGrades(s, Passed(s.Courses["B"], "B"))).IsError);

        var b = (await Scheme(s)).Entries.Where(e => e.PartnerCourseId == s.Courses["B"]).ToList();
        Assert.Equal(2, b.Count);
        Assert.All(b, e => Assert.Equal((EnrollmentStatus.Passed, "B"), (e.EnrollmentStatus, e.EctsGrade)));

        Assert.Equal("INVALID_ENROLLMENT_STATUS", (await SaveGrades(s, new CourseGradesRequest(s.Courses["A"], "Maybe", null, null, null, null))).FirstError.Code);
        Assert.Equal("INVALID_PARTNER_COURSE", (await SaveGrades(s, Passed(s.Courses["D"]))).FirstError.Code);
        Assert.Equal("INVALID_GRADE", (await SaveGrades(s, Passed(s.Courses["A"], "TOOLONG"))).FirstError.Code);
    }

    [Fact]
    public async Task The_mapping_scheme_moves_and_splits_but_never_creates_ects()
    {
        var s = await StartedExchange();
        var scheme = await Scheme(s);
        var a = scheme.Entries.Single(e => e.PartnerCourseId == s.Courses["A"]);
        SaveMappingSchemeEntryRequest Keep(MappingSchemeEntryResponse e, int? slot = null, decimal? ects = null) =>
            new(e.Id, slot ?? e.HomeSlotId, e.PartnerCourseId, ects ?? e.AwardedEcts);
        var others = scheme.Entries.Where(e => e != a).Select(e => Keep(e)).ToList();
        Task<ErrorOr.ErrorOr<MappingSchemeResponse>> Save(params SaveMappingSchemeEntryRequest[] entries) =>
            Call<MappingSchemeService, MappingSchemeResponse>(x => x.SaveAsync(s.Exchange, new SaveMappingSchemeRequest([.. others, .. entries], []), Ct), actor: s.Student);

        // Split A (6 ECTS available): 5 in slot 3 + 1 in slot 1 is fine.
        var split = new SaveMappingSchemeEntryRequest(0, Slot1, a.PartnerCourseId, 1);
        Assert.False((await Save(Keep(a, slot: Slot3), split)).IsError);
        Assert.Equal(2, (await Scheme(s)).Entries.Count(e => e.PartnerCourseId == s.Courses["A"]));

        var refreshed = (await Scheme(s)).Entries;
        a = refreshed.First(e => e.PartnerCourseId == s.Courses["A"]);
        others = refreshed.Where(e => e != a).Select(e => Keep(e)).ToList();
        Assert.Equal("ECTS_EXCEEDED", (await Save(Keep(a, ects: 6))).FirstError.Code);
        Assert.Equal("SLOT_NOT_IN_PROFILE", (await Save(Keep(a, slot: 999_999))).FirstError.Code);
        Assert.Equal("INVALID_PARTNER_COURSE", (await Save(Keep(a), new SaveMappingSchemeEntryRequest(0, Slot1, s.Courses["D"], 1))).FirstError.Code);
        Assert.Equal("COURSE_TWICE_IN_SLOT", (await Save(Keep(a), new SaveMappingSchemeEntryRequest(0, a.HomeSlotId, a.PartnerCourseId, 0))).FirstError.Code);
        others = others.Where(e => e.PartnerCourseId != s.Courses["A"]).ToList();
        Assert.Equal("COURSE_NOT_PLACED", (await Save()).FirstError.Code);
    }

    [Fact]
    public async Task Moving_a_split_back_folds_it_into_one_placement_with_one_result()
    {
        var s = await StartedExchange();
        await SaveGrades(s, Passed(s.Courses["B"], "B"));
        var scheme = (await Scheme(s)).Entries;
        var (b2, b3) = (scheme.Single(e => e.HomeSlotId == Slot2), scheme.Single(e => e.HomeSlotId == Slot3));
        var a = scheme.Single(e => e.HomeSlotId == Slot1);

        // B leaves slot 3 for slot 2 (one placement of 6), and is marked not passed.
        var saved = await Ok<MappingSchemeService, MappingSchemeResponse>(x => x.SaveAsync(s.Exchange, new SaveMappingSchemeRequest(
            [new(a.Id, Slot1, a.PartnerCourseId, a.AwardedEcts), new(b2.Id, Slot2, b2.PartnerCourseId, 6)],
            [new(s.Courses["B"], "NotPassed")]), Ct), actor: s.Student);

        var b = Assert.Single(saved.Entries, e => e.PartnerCourseId == s.Courses["B"]);
        Assert.Equal((Slot2, 6m, EnrollmentStatus.NotPassed, "B"), (b.HomeSlotId, b.AwardedEcts, b.EnrollmentStatus, b.EctsGrade));
        Assert.DoesNotContain(saved.Entries, e => e.Id == b3.Id);
    }

    [Fact]
    public async Task The_coordinator_approves_results_as_versions_and_approval_locks_them()
    {
        var s = await StartedExchange();
        await SaveGrades(s, Passed(s.Courses["A"]), Passed(s.Courses["B"]));

        Assert.Equal("FORBIDDEN", (await SetStatus(s, s.Student, "Approved")).FirstError.Code);
        Assert.False((await SetStatus(s, s.Coordinator, "Approved")).IsError);

        Assert.Equal("RECOGNITION_LOCKED", (await SaveGrades(s, Passed(s.Courses["A"], "B"))).FirstError.Code);
        var lockedScheme = await Call<MappingSchemeService, MappingSchemeResponse>(x => x.SaveAsync(s.Exchange, new SaveMappingSchemeRequest([], []), Ct), actor: s.Student);
        Assert.Equal("RECOGNITION_LOCKED", lockedScheme.FirstError.Code);

        // Reopen without changes and approve again: still one version. Change a grade: version 2 shows it.
        Assert.False((await SetStatus(s, s.Coordinator, "Draft")).IsError);
        Assert.False((await SetStatus(s, s.Coordinator, "Approved")).IsError);
        Assert.False((await SetStatus(s, s.Coordinator, "Draft")).IsError);
        Assert.False((await SaveGrades(s, Passed(s.Courses["A"], "C"))).IsError);
        Assert.False((await SetStatus(s, s.Coordinator, "Approved")).IsError);

        var versions = await Ok<RecognitionService, List<DocumentVersionResponse>>(x => x.ListVersionsAsync(s.Exchange, Ct), actor: s.Student);
        Assert.Equal([2, 1], versions.Select(v => v.VersionNo));
        var change = Assert.Single(versions[0].Changes!);
        Assert.Equal((DocumentDiff.Modified, "A"), (change.Type, change.PartnerCourseCode));
        Assert.Equal(("ectsGrade", "A", "C"), (change.Fields.Single().Field, change.Fields.Single().Before, change.Fields.Single().After));
        Assert.Equal(2, (await Get(s)).ApprovedVersionCount);
    }
}

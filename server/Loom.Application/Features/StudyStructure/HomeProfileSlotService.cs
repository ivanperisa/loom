using ErrorOr;
using Loom.Application.Interfaces;
using Loom.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Loom.Application.Features.StudyStructure;

/// <summary>The slot grid of a profile (semester × 30 ECTS columns), read and saved as a whole.</summary>
public sealed class HomeProfileSlotService(IAppDbContext db)
{
    public async Task<ErrorOr<HomeProfileSlotsResponse>> GetAsync(int profileId, CancellationToken ct)
    {
        if (!await db.HomeProfiles.AnyAsync(p => p.Id == profileId, ct)) return StudyStructureErrors.ProfileNotFound;
        return new HomeProfileSlotsResponse(await ListAsync(profileId, ct));
    }

    /// <summary>Makes the grid match the request: a known id changes that slot, id 0 adds one, slots left out are removed.</summary>
    public async Task<ErrorOr<HomeProfileSlotsResponse>> SaveAsync(int profileId, SaveHomeProfileSlotsRequest request, CancellationToken ct)
    {
        var profile = await db.HomeProfiles
            .Include(p => p.Program)
            .Include(p => p.Slots)
            .FirstOrDefaultAsync(p => p.Id == profileId, ct);
        if (profile is null) return StudyStructureErrors.ProfileNotFound;

        var valid = await ValidateAsync(request.Slots, profile.Program.DurationSemesters, ct);
        if (valid.IsError) return valid.Errors;

        // A slot that exchanges use may only come back unchanged.
        foreach (var used in (await ListAsync(profileId, ct)).Where(s => s.ExchangeCount > 0))
        {
            var unchanged = new HomeProfileSlotRequest(used.Id, used.Semester, used.SlotPosition, used.Ects, used.CourseTypeId, used.CourseId, used.CourseGroupId);
            if (!request.Slots.Contains(unchanged)) return StudyStructureErrors.SlotInUse(used.Id, used.ExchangeCount);
        }

        var leftOut = profile.Slots.ToDictionary(s => s.Id);
        foreach (var item in request.Slots)
        {
            HomeSlot? slot;
            if (item.Id == 0)
            {
                slot = new HomeSlot();
                profile.Slots.Add(slot);
            }
            else if (!leftOut.Remove(item.Id, out slot)) return StudyStructureErrors.SlotNotInProfile(item.Id);

            slot.Semester = item.Semester;
            slot.SlotPosition = item.SlotPosition;
            slot.Ects = item.Ects;
            slot.SlotTypeId = item.CourseTypeId;
            slot.CourseId = item.CourseId;
            slot.CourseGroupId = item.CourseGroupId;
        }

        db.HomeSlots.RemoveRange(leftOut.Values);
        await db.SaveChangesAsync(ct);
        return await GetAsync(profileId, ct);
    }

    /// <summary>The slots with their names and the number of exchanges that use each one.</summary>
    private Task<List<HomeProfileSlotResponse>> ListAsync(int profileId, CancellationToken ct) =>
        db.HomeSlots
            .AsNoTracking()
            .Where(s => s.ProfileId == profileId)
            .OrderBy(s => s.Semester).ThenBy(s => s.SlotPosition)
            .Select(s => new HomeProfileSlotResponse(
                s.Id, s.Semester, s.SlotPosition, s.Ects,
                s.SlotTypeId, s.SlotType.Name, s.SlotType.NameEn, s.SlotType.Color,
                s.CourseId, s.Course!.IsvuCode, s.Course.Name, s.Course.NameEn,
                s.CourseGroupId, s.CourseGroup!.IsvuCode, s.CourseGroup.Name, s.CourseGroup.NameEn,
                // Different exchanges that use the slot, removed learning agreement entries included (they are history).
                db.LearningAgreementEntries.Where(e => e.HomeSlotId == s.Id).Select(e => e.LearningAgreement.ExchangeId)
                    .Union(db.MappingSchemeEntries.Where(e => e.HomeSlotId == s.Id).Select(e => e.RecognitionEntry.Recognition.ExchangeId))
                    .Count()))
            .ToListAsync(ct);

    /// <summary>The grid rules in order (first broken one wins), then the referenced rows must exist.</summary>
    private async Task<ErrorOr<Success>> ValidateAsync(List<HomeProfileSlotRequest> slots, int durationSemesters, CancellationToken ct)
    {
        if (slots.Find(s => (s.CourseId is null) == (s.CourseGroupId is null)) is { } source)
            return StudyStructureErrors.SlotSourceInvalid(source.Semester, source.SlotPosition);
        if (slots.Find(s => s.Semester < 1 || s.Semester > durationSemesters) is { } semester)
            return StudyStructureErrors.SemesterOutOfRange(semester.Semester, durationSemesters);

        var semesters = slots.GroupBy(s => s.Semester).OrderBy(g => g.Key).ToList();
        foreach (var semesterSlots in semesters)
        {
            // Each slot starts at or after the first free column, has at least 1 ECTS and ends by column 30.
            var firstFree = 1;
            foreach (var slot in semesterSlots.OrderBy(s => s.SlotPosition))
            {
                if (slot.SlotPosition < firstFree || slot.Ects < 1 || slot.Ects > 31 - slot.SlotPosition)
                    return StudyStructureErrors.SlotPositionInvalid(slot.Semester, slot.SlotPosition);
                firstFree = slot.SlotPosition + slot.Ects;
            }
        }
        // An empty semester is not in the request, so every group here must add up to 30.
        if (semesters.Find(g => g.Sum(s => s.Ects) != 30) is { } notFull)
            return StudyStructureErrors.SemesterEctsInvalid(notFull.Key, notFull.Sum(s => s.Ects));

        var typeIds = slots.Select(s => s.CourseTypeId).Distinct().ToList();
        var courseIds = slots.Select(s => s.CourseId).OfType<int>().Distinct().ToList();
        var groupIds = slots.Select(s => s.CourseGroupId).OfType<int>().Distinct().ToList();
        if (await db.HomeSlotTypes.CountAsync(t => typeIds.Contains(t.Id), ct) != typeIds.Count) return StudyStructureErrors.SlotTypeNotFound;
        if (await db.HomeCourses.CountAsync(c => courseIds.Contains(c.Id), ct) != courseIds.Count) return StudyStructureErrors.CourseNotFound;
        if (await db.HomeCourseGroups.CountAsync(g => groupIds.Contains(g.Id), ct) != groupIds.Count) return StudyStructureErrors.CourseGroupNotFound;
        return Result.Success;
    }
}

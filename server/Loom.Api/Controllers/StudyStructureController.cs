using Loom.Application.Common.Querying;
using Loom.Application.Features.Catalog;
using Loom.Application.Features.StudyStructure;
using Loom.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Loom.Api.Controllers;

/// <summary>Editing the home study structure. Programmes and profiles are read through <c>GET /api/home-programs</c>.</summary>
[Route("api/admin")]
[Authorize(Roles = Roles.Admin)]
public class StudyStructureController(
    HomeProgramService programs,
    HomeProfileService profiles,
    HomeProfileSlotService slots,
    HomeSlotTypeService slotTypes,
    HomeCourseService courses,
    HomeCourseGroupService courseGroups) : ApiController
{
    // ---- programmes

    [HttpPost("home-programs")]
    [ProducesResponseType<HomeProgramResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<HomeProgramResponse>> CreateHomeProgram([FromBody] HomeProgramRequest request, CancellationToken ct) =>
        Match(await programs.CreateAsync(request, ct), value => Created($"/api/admin/home-programs/{value.Id}", value));

    [HttpPut("home-programs/{programId:int}")]
    public async Task<ActionResult<HomeProgramResponse>> UpdateHomeProgram(int programId, [FromBody] HomeProgramRequest request, CancellationToken ct) =>
        Match(await programs.UpdateAsync(programId, request, ct), Ok);

    [HttpDelete("home-programs/{programId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteHomeProgram(int programId, CancellationToken ct) =>
        Match(await programs.DeleteAsync(programId, ct), _ => NoContent());

    // ---- profiles

    [HttpPost("home-programs/{programId:int}/profiles")]
    [ProducesResponseType<HomeProfileResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<HomeProfileResponse>> CreateHomeProfile(int programId, [FromBody] HomeProfileRequest request, CancellationToken ct) =>
        Match(await profiles.CreateAsync(programId, request, ct), value => Created($"/api/admin/home-profiles/{value.Id}", value));

    [HttpPut("home-profiles/{profileId:int}")]
    public async Task<ActionResult<HomeProfileResponse>> UpdateHomeProfile(int profileId, [FromBody] HomeProfileRequest request, CancellationToken ct) =>
        Match(await profiles.UpdateAsync(profileId, request, ct), Ok);

    [HttpDelete("home-profiles/{profileId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteHomeProfile(int profileId, CancellationToken ct) =>
        Match(await profiles.DeleteAsync(profileId, ct), _ => NoContent());

    // ---- slot grid of a profile

    [HttpGet("home-profiles/{profileId:int}/slots")]
    public async Task<ActionResult<HomeProfileSlotsResponse>> GetHomeProfileSlots(int profileId, CancellationToken ct) =>
        Match(await slots.GetAsync(profileId, ct), Ok);

    [HttpPut("home-profiles/{profileId:int}/slots")]
    public async Task<ActionResult<HomeProfileSlotsResponse>> SaveHomeProfileSlots(int profileId, [FromBody] SaveHomeProfileSlotsRequest request, CancellationToken ct) =>
        Match(await slots.SaveAsync(profileId, request, ct), Ok);

    // ---- slot types

    [HttpGet("home-slot-types")]
    public async Task<ActionResult<List<HomeSlotTypeResponse>>> GetHomeSlotTypes(CancellationToken ct) =>
        Ok(await slotTypes.ListAsync(ct));

    [HttpPost("home-slot-types")]
    [ProducesResponseType<HomeSlotTypeResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<HomeSlotTypeResponse>> CreateHomeSlotType([FromBody] HomeSlotTypeRequest request, CancellationToken ct) =>
        Match(await slotTypes.CreateAsync(request, ct), value => Created($"/api/admin/home-slot-types/{value.Id}", value));

    [HttpPut("home-slot-types/{slotTypeId:int}")]
    public async Task<ActionResult<HomeSlotTypeResponse>> UpdateHomeSlotType(int slotTypeId, [FromBody] HomeSlotTypeRequest request, CancellationToken ct) =>
        Match(await slotTypes.UpdateAsync(slotTypeId, request, ct), Ok);

    [HttpDelete("home-slot-types/{slotTypeId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteHomeSlotType(int slotTypeId, CancellationToken ct) =>
        Match(await slotTypes.DeleteAsync(slotTypeId, ct), _ => NoContent());

    // ---- home courses

    [HttpGet("home-courses")]
    public async Task<ActionResult<PagedResponse<HomeCourseResponse>>> GetHomeCourses([FromQuery] ListQuery query, CancellationToken ct) =>
        Ok(await courses.ListAsync(query, ct));

    [HttpPost("home-courses")]
    [ProducesResponseType<HomeCourseResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<HomeCourseResponse>> CreateHomeCourse([FromBody] HomeCourseRequest request, CancellationToken ct) =>
        Match(await courses.CreateAsync(request, ct), value => Created($"/api/admin/home-courses/{value.Id}", value));

    [HttpPut("home-courses/{courseId:int}")]
    public async Task<ActionResult<HomeCourseResponse>> UpdateHomeCourse(int courseId, [FromBody] HomeCourseRequest request, CancellationToken ct) =>
        Match(await courses.UpdateAsync(courseId, request, ct), Ok);

    [HttpDelete("home-courses/{courseId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteHomeCourse(int courseId, CancellationToken ct) =>
        Match(await courses.DeleteAsync(courseId, ct), _ => NoContent());

    // ---- course groups

    [HttpGet("home-course-groups")]
    public async Task<ActionResult<PagedResponse<HomeCourseGroupResponse>>> GetHomeCourseGroups([FromQuery] ListQuery query, CancellationToken ct) =>
        Ok(await courseGroups.ListAsync(query, ct));

    [HttpPost("home-course-groups")]
    [ProducesResponseType<HomeCourseGroupResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<HomeCourseGroupResponse>> CreateHomeCourseGroup([FromBody] HomeCourseGroupRequest request, CancellationToken ct) =>
        Match(await courseGroups.CreateAsync(request, ct), value => Created($"/api/admin/home-course-groups/{value.Id}", value));

    [HttpPut("home-course-groups/{groupId:int}")]
    public async Task<ActionResult<HomeCourseGroupResponse>> UpdateHomeCourseGroup(int groupId, [FromBody] HomeCourseGroupRequest request, CancellationToken ct) =>
        Match(await courseGroups.UpdateAsync(groupId, request, ct), Ok);

    [HttpDelete("home-course-groups/{groupId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteHomeCourseGroup(int groupId, CancellationToken ct) =>
        Match(await courseGroups.DeleteAsync(groupId, ct), _ => NoContent());
}

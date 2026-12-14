using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Loom.Domain.Entities;
using Loom.Domain.Enums;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Loom.IntegrationTests;

/// <summary>Through the real HTTP pipeline: authentication, the exchange actor filter, error shapes, health.</summary>
public class ApiTests(DatabaseFixture fixture) : HttpTest(fixture)
{
    private readonly DatabaseFixture _fixture = fixture;

    [Fact]
    public async Task Exchange_routes_need_a_login()
    {
        await using var factory = Factory();
        var (partner, _) = await NewPartner();
        var exchange = await NewExchange(await NewUser(), partner, coordinator: null);
        var anonymous = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync($"/api/exchanges/{exchange}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync($"/api/exchanges/{exchange}/learning-agreement", Ct)).StatusCode);
        // The old guest routes are gone: the exchange GUID is an id, not a secret.
        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync($"/api/exchanges/access/{exchange}/learning-agreement", Ct)).StatusCode);
    }

    [Fact]
    public async Task Students_only_see_their_own_exchange()
    {
        await using var factory = Factory();
        var (partner, _) = await NewPartner();
        var owner = await NewUser();
        var exchange = await NewExchange(owner, partner, coordinator: null);
        var ownerEmail = await Db(db => db.Users.Where(u => u.Id == owner).Select(u => u.Email).SingleAsync(Ct));
        var otherEmail = await Db(async db => (await db.Users.FindAsync([await NewUser()], Ct))!.Email);

        var asOwner = await LoggedIn(factory, ownerEmail);
        var asOther = await LoggedIn(factory, otherEmail);

        Assert.Equal(HttpStatusCode.OK, (await asOwner.GetAsync($"/api/exchanges/{exchange}", Ct)).StatusCode);
        var denied = await asOther.GetAsync($"/api/exchanges/{exchange}", Ct);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        Assert.Equal("ACCESS_DENIED", await ErrorCode(denied));
    }

    [Fact]
    public async Task Only_admins_can_edit_the_study_structure()
    {
        await using var factory = Factory();
        async Task<HttpClient> As(UserRole role)
        {
            var id = await NewUser(role);
            return await LoggedIn(factory, await Db(db => db.Users.Where(u => u.Id == id).Select(u => u.Email).SingleAsync(Ct)));
        }
        var student = await As(UserRole.Student);
        var coordinator = await As(UserRole.Coordinator);
        var admin = await As(UserRole.Admin);

        // Every route refuses everyone but an admin.
        var body = new { };
        (HttpMethod Method, string Path, object? Body)[] routes =
        [
            (HttpMethod.Post, "home-programs", body), (HttpMethod.Put, "home-programs/10", body), (HttpMethod.Delete, "home-programs/10", null),
            (HttpMethod.Post, "home-programs/10/profiles", body), (HttpMethod.Put, "home-profiles/101", body), (HttpMethod.Delete, "home-profiles/101", null),
            (HttpMethod.Get, "home-profiles/101/slots", null), (HttpMethod.Put, "home-profiles/101/slots", body),
            .. new[] { "home-slot-types", "home-courses", "home-course-groups" }.SelectMany(path => new (HttpMethod, string, object?)[]
            {
                (HttpMethod.Get, path, null), (HttpMethod.Post, path, body), (HttpMethod.Put, $"{path}/1", body), (HttpMethod.Delete, $"{path}/1", null),
            }),
        ];
        Assert.Equal(20, routes.Length);
        foreach (var (method, path, content) in routes)
        {
            Task<HttpResponseMessage> Send(HttpClient client) => client.SendAsync(
                new HttpRequestMessage(method, $"/api/admin/{path}") { Content = content is null ? null : JsonContent.Create(content) }, Ct);
            Assert.Equal(HttpStatusCode.Unauthorized, (await Send(factory.CreateClient())).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await Send(student)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await Send(coordinator)).StatusCode);
        }

        var created = await admin.PostAsJsonAsync("/api/admin/home-programs", new { name = "Studij", level = "Graduate", durationSemesters = 4 }, Ct);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var programId = (await created.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetInt32();
        var profile = await admin.PostAsJsonAsync($"/api/admin/home-programs/{programId}/profiles", new { name = "Profil" }, Ct);
        var profileId = (await profile.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetInt32();

        var slot = new { id = 0, semester = 5, slotPosition = 1, ects = 5, courseTypeId = 1, courseId = 1 };
        var refused = await admin.PutAsJsonAsync($"/api/admin/home-profiles/{profileId}/slots", new { slots = new[] { slot } }, Ct);
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        var problem = await refused.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.Equal("SEMESTER_OUT_OF_RANGE", problem.GetProperty("code").GetString());
        Assert.Equal(4, problem.GetProperty("params").GetProperty("durationSemesters").GetInt32());

        var saved = await admin.PutAsJsonAsync($"/api/admin/home-profiles/{profileId}/slots", new { slots = new[] { slot with { semester = 4 } } }, Ct);
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var inUse = await admin.DeleteAsync($"/api/admin/home-programs/{programId}", Ct);
        Assert.Equal((HttpStatusCode.Conflict, "IN_USE"), (inUse.StatusCode, await ErrorCode(inUse)));
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/admin/home-profiles/{profileId}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/admin/home-programs/{programId}", Ct)).StatusCode);
    }

    /// <summary>The foreign keys refuse it until the API checks slot usage itself.</summary>
    [Fact]
    public async Task A_slot_that_an_exchange_uses_cannot_be_left_out_of_the_grid()
    {
        await using var factory = Factory();
        var (partner, courses) = await NewPartner();
        var student = await NewUser();
        var exchange = await NewExchange(student, partner, coordinator: null);
        await SaveLearningAgreement(exchange, student, AtExchange(Slot1, courses["A"], 5));
        var adminId = await NewUser(UserRole.Admin);
        var admin = await LoggedIn(factory, await Db(db => db.Users.Where(u => u.Id == adminId).Select(u => u.Email).SingleAsync(Ct)));

        var response = await admin.PutAsJsonAsync($"/api/admin/home-profiles/{ProfileId}/slots", new { slots = Array.Empty<object>() }, Ct);

        Assert.Equal((HttpStatusCode.Conflict, "IN_USE"), (response.StatusCode, await ErrorCode(response)));
        Assert.True(await Db(db => db.HomeSlots.AnyAsync(s => s.Id == Slot1, Ct)));
    }

    [Fact]
    public async Task The_official_document_is_an_xlsx_with_the_la_and_recognition_sheets()
    {
        await using var factory = Factory();
        var (partner, courses) = await NewPartner();
        var student = await NewUser();
        var coordinator = await NewUser(UserRole.Coordinator);
        var exchange = await NewExchange(student, partner, coordinator);
        await SaveLearningAgreement(exchange, student, AtExchange(Slot1, courses["A"], 5));
        await Approve(exchange, coordinator);
        var client = await LoggedIn(factory, await Db(db => db.Users.Where(u => u.Id == student).Select(u => u.Email).SingleAsync(Ct)));

        var response = await client.GetAsync($"/api/exchanges/{exchange}/documents/official?lang=en", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", response.Content.Headers.ContentType?.MediaType);
        using var workbook = new ClosedXML.Excel.XLWorkbook(await response.Content.ReadAsStreamAsync(Ct));
        Assert.Equal(["Agreed recognition", "Learning agreement", "Signatures"], workbook.Worksheets.Select(w => w.Name));
        Assert.Equal("Learning agreement, approved version 1 (original agreement)", workbook.Worksheet("Learning agreement").Cell(1, 1).GetString());
    }

    [Fact]
    public async Task The_session_says_who_is_signed_in()
    {
        await using var factory = Factory();

        var anonymous = await factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/auth/session", Ct);
        Assert.False(anonymous.GetProperty("isAuthenticated").GetBoolean());
        Assert.Equal(JsonValueKind.Null, anonymous.GetProperty("user").ValueKind);

        var client = await LoggedIn(factory, "session.user@loom.dev");
        var signedIn = await client.GetFromJsonAsync<JsonElement>("/api/auth/session", Ct);
        Assert.True(signedIn.GetProperty("isAuthenticated").GetBoolean());
        Assert.Equal("session.user@loom.dev", signedIn.GetProperty("user").GetProperty("email").GetString());
    }

    [Theory]
    [InlineData("/exchange/1", "/exchange/1")]
    [InlineData("/home?tab=learningAgreement", "/home?tab=learningAgreement")]
    [InlineData("//evil.example", "/")]
    [InlineData("/\\evil.example", "/")]
    [InlineData("https://evil.example", "/")]
    [InlineData("", "/")]
    public void Return_paths_never_leave_the_site(string path, string expected) =>
        Assert.Equal(expected, Loom.Api.Extensions.FrontendUrls.NormalizeRelativePath(path));

    [Fact]
    public async Task Dev_login_does_not_exist_outside_development()
    {
        await using var factory = Factory("Production");
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/dev/login", new { email = "admin@loom.dev" }, Ct);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Without_a_session_the_api_answers_401_even_with_google_configured()
    {
        await using var factory = Factory("Production");
        var response = await factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false })
            .GetAsync("/api/exchanges/mine", Ct);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);   // not a 302 to accounts.google.com
    }

    [Fact]
    public async Task Readiness_checks_the_database()
    {
        await using var factory = Factory();
        var response = await factory.CreateClient().GetAsync("/healthz/ready", Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Concurrent_writes_to_the_same_document_are_detected()
    {
        var (partner, _) = await NewPartner();
        var exchange = await NewExchange(await NewUser(), partner, coordinator: null);

        await using var first = DatabaseFixture.BuildServices(_fixture.ConnectionString);
        await using var second = DatabaseFixture.BuildServices(_fixture.ConnectionString);
        await using var scopeA = first.CreateAsyncScope();
        await using var scopeB = second.CreateAsyncScope();
        var dbA = scopeA.ServiceProvider.GetRequiredService<Infrastructure.AppDbContext>();
        var dbB = scopeB.ServiceProvider.GetRequiredService<Infrastructure.AppDbContext>();

        var a = await dbA.LearningAgreements.SingleAsync(l => l.Exchange.Guid == exchange, Ct);
        var b = await dbB.LearningAgreements.SingleAsync(l => l.Exchange.Guid == exchange, Ct);
        a.Message = "first";
        await dbA.SaveChangesAsync(Ct);
        b.Message = "second";

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => dbB.SaveChangesAsync(Ct));
    }
}

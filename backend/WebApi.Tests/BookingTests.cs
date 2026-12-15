using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Core.Errors;
using Core.Models.Bookings;
using Xunit;

namespace WebApi.Tests;

public sealed class BookingTests
{
    private const string DemoPassword = "booking tests passphrase";
    private const string TokenHeader = "X-XSRF-TOKEN";
    private const string BookingPath = "/api/bookings";
    private const string AvailabilityPath = "/api/rooms/availability";
    private const string SchedulePath = "/api/rooms/1/bookings?date=2027-06-01";
    private static readonly DateTimeOffset Now = new(2027, 5, 31, 6, 0, 0, TimeSpan.Zero);
    private static readonly RoomResponse[] SeededRooms =
    [
        new(1, "Atlas", 4, 1),
        new(2, "Cedar", 6, 1),
        new(3, "Nile", 8, 2),
        new(4, "Lotus", 10, 2),
        new(5, "Horizon", 14, 3)
    ];

    [Fact]
    public async Task FreshAndRestartedDatabasesHaveTheSameRoomsAndExposeTheBookingRoutes()
    {
        await using var app = CreateApi();
        using var client = app.CreateAuthClient();
        var alice = await LoginAsync(client, "demo.alice");
        Assert.Equal(SeededRooms, await ReadDataAsync<RoomResponse[]>(await SendAsync(client, HttpMethod.Get, "/api/rooms", alice)));
        Assert.Empty(await ReadScheduleAsync(client, alice));

        var document = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        var paths = document.GetProperty("paths");
        foreach (var (path, method) in new[]
        {
            ("/api/rooms", "get"), (AvailabilityPath, "get"), ("/api/rooms/{id}/bookings", "get"),
            (BookingPath, "post"), ("/api/bookings/{id}", "delete")
        })
        {
            var operation = paths.GetProperty(path).GetProperty(method);
            Assert.Contains(operation.GetProperty("security").EnumerateArray(),
                requirement => requirement.TryGetProperty("SessionCookie", out _));
        }

        using var preflight = new HttpRequestMessage(HttpMethod.Options, BookingPath);
        preflight.Headers.Add("Origin", "https://localhost:4200");
        preflight.Headers.Add("Access-Control-Request-Method", "POST");
        preflight.Headers.Add("Access-Control-Request-Headers", $"content-type,{TokenHeader}");
        using var cors = await client.SendAsync(preflight);
        Assert.Equal(HttpStatusCode.NoContent, cors.StatusCode);
        Assert.Equal("https://localhost:4200", Assert.Single(cors.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.Equal("true", Assert.Single(cors.Headers.GetValues("Access-Control-Allow-Credentials")));

        await using var restarted = CreateApi(app.DatabasePath);
        using var restartedClient = restarted.CreateAuthClient();
        var restartedAlice = await LoginAsync(restartedClient, "demo.alice");
        Assert.Equal(alice.UserId, restartedAlice.UserId);
        Assert.Equal(SeededRooms, await ReadDataAsync<RoomResponse[]>(
            await SendAsync(restartedClient, HttpMethod.Get, "/api/rooms", restartedAlice)));
    }

    [Fact]
    public async Task AvailabilityMatchesCapacityAndExcludesOnlyRoomsWithOverlappingBookings()
    {
        await using var app = CreateApi();
        using var client = app.CreateAuthClient();
        var alice = await LoginAsync(client, "demo.alice");
        var bob = await LoginAsync(client, "demo.bob");

        const string start = "2027-06-01T09:00:00+03:00";
        const string end = "2027-06-01T07:00:00.000Z";
        var conflict = await CreateAsync(client, alice, Slot("2027-06-01T06:30:00Z", "2027-06-01T07:30:00Z", roomId: 3));
        await CreateAsync(client, alice, Slot("2027-06-01T05:00:00Z", "2027-06-01T06:00:00Z", roomId: 2));
        await CreateAsync(client, alice, Slot("2027-06-01T07:00:00Z", "2027-06-01T08:00:00Z", roomId: 4));

        var search = Availability(start, end, 6);
        var rooms = await ReadDataAsync<RoomResponse[]>(await SendAsync(client, HttpMethod.Get, search, bob));
        Assert.Equal(new[] { SeededRooms[1], SeededRooms[3], SeededRooms[4] }, rooms);

        Assert.Empty(await ReadDataAsync<RoomResponse[]>(
            await SendAsync(client, HttpMethod.Get, Availability(start, end, 15), bob)));

        await ReadDataAsync<JsonElement>(await SendAsync(client, HttpMethod.Delete, $"{BookingPath}/{conflict.Id}", alice));
        rooms = await ReadDataAsync<RoomResponse[]>(await SendAsync(client, HttpMethod.Get, search, bob));
        Assert.Equal(SeededRooms[1..], rooms);
    }

    [Fact]
    public async Task AvailabilityRequiresASessionValidTimestampsAndABookableSlot()
    {
        await using var app = CreateApi();
        using var client = app.CreateAuthClient();
        var alice = await LoginAsync(client, "demo.alice");
        const string start = "2027-06-01T05:00:00Z";
        const string end = "2027-06-01T06:00:00Z";

        await ExpectErrorAsync(await SendAsync(client, HttpMethod.Get, Availability(start, end, 1)),
            HttpStatusCode.Unauthorized, ErrorKeys.AuthenticationRequired);

        var invalidSearches = new (string Path, string Key)[]
        {
            (AvailabilityPath, ErrorKeys.ValidationFailed),
            (Availability(start, end, 0), ErrorKeys.ValidationFailed),
            (Availability("2027-06-01T05:00:00", end, 1), ErrorKeys.ValidationFailed),
            (Availability(start, "2027-06-31T06:00:00Z", 1), ErrorKeys.ValidationFailed),
            (Availability(end, start, 1), ErrorKeys.BookingEndBeforeStart),
            (Availability("2027-05-31T05:00:00Z", "2027-05-31T06:00:00Z", 1), ErrorKeys.BookingInPast),
            (Availability("2027-06-01T04:59:00Z", end, 1), ErrorKeys.BookingWorkingHours),
            (Availability(start, "2027-06-01T09:01:00Z", 1), ErrorKeys.BookingTooLong),
        };

        foreach (var (path, key) in invalidSearches)
        {
            await ExpectErrorAsync(await SendAsync(client, HttpMethod.Get, path, alice), HttpStatusCode.BadRequest, key);
        }
    }

    [Fact]
    public async Task DailyScheduleUsesCairoTimeAndAllowsAdjacentBookingsAtTheWorkingHoursBoundaries()
    {
        await using var app = CreateApi();
        using var client = app.CreateAuthClient();
        var alice = await LoginAsync(client, "demo.alice");

        var last = await CreateAsync(client, alice, Slot("2027-06-01T16:00:00+03:00", "2027-06-01T20:00:00+03:00"));
        var first = await CreateAsync(client, alice, Slot("2027-06-01T05:00:00Z", "2027-06-01T09:00:00Z"));
        var middle = await CreateAsync(client, alice, Slot("2027-06-01T09:00:00Z", "2027-06-01T13:00:00Z"));
        var tomorrow = await CreateAsync(client, alice, Slot("2027-06-02T05:00:00Z", "2027-06-02T06:00:00Z"));
        await CreateAsync(client, alice, Slot("2027-05-31T06:00:00Z", "2027-05-31T07:00:00Z"));
        await CreateAsync(client, alice, Slot("2027-06-01T05:00:00Z", "2027-06-01T09:00:00Z", roomId: 2));

        Assert.Equal(new[] { first.Id, middle.Id, last.Id }, (await ReadScheduleAsync(client, alice)).Select(item => item.Id));
        var nextSchedule = await ReadDataAsync<BookingResponse[]>(
            await SendAsync(client, HttpMethod.Get, "/api/rooms/1/bookings?date=2027-06-02", alice));
        Assert.Equal(tomorrow.Id, Assert.Single(nextSchedule).Id);
        Assert.Equal(new DateTime(2027, 6, 1, 13, 0, 0, DateTimeKind.Utc), last.StartTime);
        Assert.Equal(DateTimeKind.Utc, last.StartTime.Kind);
        Assert.Equal(DateTimeKind.Utc, last.EndTime.Kind);
        Assert.Equal(DateTimeKind.Utc, last.CreatedAt.Kind);
        Assert.Equal(Now.UtcDateTime, last.CreatedAt);
    }

    [Fact]
    public async Task InvalidRequestsAndUnknownRoomsReturnActionableErrors()
    {
        await using var app = CreateApi();
        using var client = app.CreateAuthClient();
        var alice = await LoginAsync(client, "demo.alice");

        const string start = "2027-06-01T05:00:00Z";
        const string end = "2027-06-01T06:00:00Z";
        var invalidSlots = new (object Body, string Key)[]
        {
            (Slot(start, start), ErrorKeys.BookingEndBeforeStart),
            (Slot(end, start), ErrorKeys.BookingEndBeforeStart),
            (Slot("2027-05-31T05:59:59.9999999Z", "2027-05-31T07:00:00Z"), ErrorKeys.BookingInPast),
            (Slot("2027-06-01T04:59:59.9999999Z", end), ErrorKeys.BookingWorkingHours),
            (Slot("2027-06-01T16:30:00Z", "2027-06-01T17:00:00.0000001Z"), ErrorKeys.BookingWorkingHours),
            (Slot("2027-06-01T16:30:00Z", "2027-06-02T05:30:00Z"), ErrorKeys.BookingWorkingHours),
            (Slot(start, "2027-06-01T09:00:00.0000001Z"), ErrorKeys.BookingTooLong),
            (Slot("2027-06-01T08:00:00", end), ErrorKeys.ValidationFailed),
            (Slot(start, "2027-06-01T09:00:00"), ErrorKeys.ValidationFailed),
            (Slot(start, "2027-06-31T09:00:00Z"), ErrorKeys.ValidationFailed),
            (Slot(start, end, roomId: 0), ErrorKeys.ValidationFailed),
            (Slot(start, end, title: "   "), ErrorKeys.ValidationFailed),
            (Slot(start, end, title: new string('a', 201)), ErrorKeys.ValidationFailed),
            (new { roomId = 1, title = "Missing times" }, ErrorKeys.ValidationFailed)
        };

        foreach (var (body, key) in invalidSlots)
        {
            await ExpectErrorAsync(await SendAsync(client, HttpMethod.Post, BookingPath, alice, body), HttpStatusCode.BadRequest, key);
        }

        await ExpectErrorAsync(await SendAsync(client, HttpMethod.Post, BookingPath, alice, Slot(start, end, roomId: 999)),
            HttpStatusCode.NotFound, ErrorKeys.RoomNotFound);
        await ExpectErrorAsync(await SendAsync(client, HttpMethod.Get, "/api/rooms/999/bookings?date=2027-06-01", alice),
            HttpStatusCode.NotFound, ErrorKeys.RoomNotFound);
        await ExpectErrorAsync(await SendAsync(client, HttpMethod.Get, "/api/rooms/0/bookings?date=2027-06-01", alice),
            HttpStatusCode.BadRequest, ErrorKeys.ValidationFailed);
        await ExpectErrorAsync(await SendAsync(client, HttpMethod.Get, "/api/rooms/1/bookings", alice),
            HttpStatusCode.BadRequest, ErrorKeys.ValidationFailed);
        await ExpectErrorAsync(await SendAsync(client, HttpMethod.Get, "/api/rooms/1/bookings?date=06-01-2027", alice),
            HttpStatusCode.BadRequest, ErrorKeys.BookingDateInvalid);
        Assert.Empty(await ReadScheduleAsync(client, alice));
    }

    [Fact]
    public async Task ConcurrentOverlapsInTheSameRoomAllowOneCreatorAndLeaveOtherRoomsAvailable()
    {
        await using var app = CreateApi();
        using var client = app.CreateAuthClient();
        var alice = await LoginAsync(client, "demo.alice");
        var bob = await LoginAsync(client, "demo.bob");
        var first = Slot("2027-06-01T06:00:00Z", "2027-06-01T08:00:00Z");
        var second = Slot("2027-06-01T07:00:00Z", "2027-06-01T09:00:00Z");
        var otherRoom = Slot("2027-06-01T07:00:00Z", "2027-06-01T09:00:00Z", roomId: 2);

        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var requests = new[] { SubmitAsync(alice, first), SubmitAsync(bob, second), SubmitAsync(bob, otherRoom) };
        start.SetResult();
        var responses = await Task.WhenAll(requests);
        await ReadDataAsync<BookingResponse>(responses[2], HttpStatusCode.Created);

        var race = responses.Take(2).OrderBy(response => response.StatusCode).ToArray();
        var winner = await ReadDataAsync<BookingResponse>(race[0], HttpStatusCode.Created);
        await ExpectErrorAsync(race[1], HttpStatusCode.Conflict, ErrorKeys.BookingOverlap);
        Assert.Equal(winner.Id, Assert.Single(await ReadScheduleAsync(client, alice)).Id);

        await ExpectErrorAsync(await SendAsync(client, HttpMethod.Post, BookingPath, alice,
            Slot("2027-06-01T07:15:00Z", "2027-06-01T07:30:00Z")), HttpStatusCode.Conflict, ErrorKeys.BookingOverlap);
        await ExpectErrorAsync(await SendAsync(client, HttpMethod.Post, BookingPath, alice,
            Slot("2027-06-01T05:30:00Z", "2027-06-01T09:30:00Z")), HttpStatusCode.Conflict, ErrorKeys.BookingOverlap);

        async Task<HttpResponseMessage> SubmitAsync(Session session, object slot)
        {
            await start.Task;
            return await SendAsync(client, HttpMethod.Post, BookingPath, session, slot);
        }
    }

    [Fact]
    public async Task OnlyTheAuthenticatedCreatorCanCancelAndAClientCannotSetTheCreator()
    {
        await using var app = CreateApi();
        using var client = app.CreateAuthClient();
        var alice = await LoginAsync(client, "demo.alice");
        var bob = await LoginAsync(client, "demo.bob");
        const string start = "2027-06-01T06:00:00Z";
        const string end = "2027-06-01T07:00:00Z";
        var input = new
        {
            roomId = 1, title = "  Planning meeting  ", startTime = start, endTime = end,
            bookedBy = "Demo Bob", createdBy = bob.UserId, canCancel = false
        };

        await ExpectErrorAsync(await SendAsync(client, HttpMethod.Get, "/api/rooms"),
            HttpStatusCode.Unauthorized, ErrorKeys.AuthenticationRequired);
        await ExpectErrorAsync(await SendAsync(client, HttpMethod.Get, SchedulePath),
            HttpStatusCode.Unauthorized, ErrorKeys.AuthenticationRequired);
        await ExpectErrorAsync(await SendAsync(client, HttpMethod.Post, BookingPath, body: input),
            HttpStatusCode.Unauthorized, ErrorKeys.AuthenticationRequired);
        await ExpectErrorAsync(await SendAsync(client, HttpMethod.Post, BookingPath, alice, input, includeCsrf: false),
            HttpStatusCode.Forbidden, ErrorKeys.InvalidCsrfToken);

        var booking = await CreateAsync(client, alice, input);
        var itemPath = $"{BookingPath}/{booking.Id}";
        Assert.Equal("Demo Alice", booking.BookedBy);
        Assert.Equal("Planning meeting", booking.Title);
        Assert.True(booking.CanCancel);
        Assert.True(Assert.Single(await ReadScheduleAsync(client, alice)).CanCancel);
        Assert.False(Assert.Single(await ReadScheduleAsync(client, bob)).CanCancel);

        await ExpectErrorAsync(await SendAsync(client, HttpMethod.Delete, itemPath),
            HttpStatusCode.Unauthorized, ErrorKeys.AuthenticationRequired);
        await ExpectErrorAsync(await SendAsync(client, HttpMethod.Delete, itemPath, alice, includeCsrf: false),
            HttpStatusCode.Forbidden, ErrorKeys.InvalidCsrfToken);
        await ExpectErrorAsync(await SendAsync(client, HttpMethod.Delete, itemPath, bob),
            HttpStatusCode.Forbidden, ErrorKeys.BookingCancellationForbidden);
        Assert.Single(await ReadScheduleAsync(client, bob));

        Assert.Equal(JsonValueKind.Null,
            (await ReadDataAsync<JsonElement>(await SendAsync(client, HttpMethod.Delete, itemPath, alice))).ValueKind);
        await ExpectErrorAsync(await SendAsync(client, HttpMethod.Delete, itemPath, alice),
            HttpStatusCode.NotFound, ErrorKeys.BookingNotFound);
        Assert.Empty(await ReadScheduleAsync(client, bob));
        Assert.Equal("Demo Bob", (await CreateAsync(client, bob, Slot(start, end))).BookedBy);
    }

    private static AuthApi CreateApi(string? databasePath = null) =>
        new(seedPassword: DemoPassword, databasePath: databasePath, fixedUtcNow: Now);

    private static object Slot(string startTime, string endTime, int roomId = 1, string title = "Meeting") =>
        new { roomId, title, startTime, endTime };

    private static string Availability(string startTime, string endTime, int minimumCapacity) =>
        $"{AvailabilityPath}?startTime={Uri.EscapeDataString(startTime)}&endTime={Uri.EscapeDataString(endTime)}&minimumCapacity={minimumCapacity}";

    private static async Task<BookingResponse> CreateAsync(HttpClient client, Session session, object slot) =>
        await ReadDataAsync<BookingResponse>(await SendAsync(client, HttpMethod.Post, BookingPath, session, slot), HttpStatusCode.Created);

    private static async Task<BookingResponse[]> ReadScheduleAsync(HttpClient client, Session session) =>
        await ReadDataAsync<BookingResponse[]>(await SendAsync(client, HttpMethod.Get, SchedulePath, session));

    private static async Task<Session> LoginAsync(HttpClient client, string username)
    {
        var beforeLogin = await client.GetAsync("/api/auth/csrf");
        var csrfCookie = ReadCookie(beforeLogin, "__Host-DigitalHub-Csrf");
        var csrf = await ReadDataAsync<JsonElement>(beforeLogin);
        var anonymous = new Session(csrfCookie, csrf.GetProperty("csrfToken").GetString()!);
        var login = await SendAsync(client, HttpMethod.Post, "/api/auth/login", anonymous, new { username, password = DemoPassword });
        var sessionCookie = ReadCookie(login, "__Host-DigitalHub-Session");
        var user = await ReadDataAsync<JsonElement>(login);

        var authenticated = anonymous with { Cookies = $"{sessionCookie}; {csrfCookie}", UserId = user.GetProperty("id").GetString() };
        csrf = await ReadDataAsync<JsonElement>(await SendAsync(client, HttpMethod.Get, "/api/auth/csrf", authenticated));
        return authenticated with { CsrfToken = csrf.GetProperty("csrfToken").GetString()! };
    }

    private static string ReadCookie(HttpResponseMessage response, string name) =>
        Assert.Single(response.Headers.GetValues("Set-Cookie"),
            value => value.StartsWith($"{name}=", StringComparison.Ordinal)).Split(';', 2)[0];

    private static async Task<HttpResponseMessage> SendAsync(
        HttpClient client, HttpMethod method, string path, Session? session = null, object? body = null, bool includeCsrf = true)
    {
        using var request = new HttpRequestMessage(method, path);
        if (session is not null)
        {
            request.Headers.Add("Cookie", session.Cookies);
            if (includeCsrf && method != HttpMethod.Get)
            {
                request.Headers.Add(TokenHeader, session.CsrfToken);
            }
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await client.SendAsync(request);
    }

    private static async Task<T> ReadDataAsync<T>(HttpResponseMessage response, HttpStatusCode status = HttpStatusCode.OK)
    {
        using (response)
        {
            Assert.Equal(status, response.StatusCode);
            var envelope = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(JsonValueKind.Null, envelope.GetProperty("error").ValueKind);
            return envelope.GetProperty("data").Deserialize<T>(JsonSerializerOptions.Web)!;
        }
    }

    private static async Task ExpectErrorAsync(HttpResponseMessage response, HttpStatusCode status, string messageKey)
    {
        using (response)
        {
            Assert.Equal(status, response.StatusCode);
            var envelope = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(JsonValueKind.Null, envelope.GetProperty("data").ValueKind);
            var error = envelope.GetProperty("error");
            Assert.Equal(messageKey, error.GetProperty("messageKey").GetString());
            Assert.False(string.IsNullOrWhiteSpace(error.GetProperty("messageEn").GetString()));
            Assert.False(string.IsNullOrWhiteSpace(error.GetProperty("messageAr").GetString()));
        }
    }

    private sealed record Session(string Cookies, string CsrfToken, string? UserId = null);
}

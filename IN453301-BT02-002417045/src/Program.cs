using Npgsql;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Missing connection string 'ConnectionStrings:DefaultConnection'. " +
        "Set it via environment variable ConnectionStrings__DefaultConnection or dotnet user-secrets.");

builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));

var app = builder.Build();

app.UseExceptionHandler();

static IResult CreateProblem(int statusCode, string slug, string title, string detail, HttpContext httpContext) =>
    Results.Problem(
        type: $"https://eduhub.example.com/problems/{slug}",
        title: title,
        statusCode: statusCode,
        detail: detail,
        instance: httpContext.Request.Path);

static IResult? ValidatePositiveId(int id, string paramName, HttpContext httpContext) =>
    id > 0
        ? null
        : CreateProblem(
            StatusCodes.Status400BadRequest,
            "invalid-identifier",
            "Invalid Identifier",
            $"Parameter '{paramName}' must be a positive integer.",
            httpContext);

// GET /api/v1/courses/{courseId}/registrations — Xem danh sách đăng ký của một khoá học
app.MapGet("/api/v1/courses/{courseId:int}/registrations", async (
    int courseId,
    NpgsqlDataSource dataSource,
    HttpContext httpContext,
    CancellationToken ct) =>
{
    if (ValidatePositiveId(courseId, nameof(courseId), httpContext) is { } invalidIdResult)
    {
        return invalidIdResult;
    }

    await using var conn = await dataSource.OpenConnectionAsync(ct);

    await using (var courseCmd = new NpgsqlCommand(
        "SELECT EXISTS (SELECT 1 FROM courses WHERE id = @courseId);", conn))
    {
        courseCmd.Parameters.AddWithValue("courseId", courseId);
        var courseExists = (bool)(await courseCmd.ExecuteScalarAsync(ct) ?? false);
        if (!courseExists)
        {
            return CreateProblem(
                StatusCodes.Status404NotFound,
                "course-not-found",
                "Course Not Found",
                $"Course {courseId} does not exist.",
                httpContext);
        }
    }

    const string sql = """
        SELECT r.id, r.member_id, m.full_name, m.email, r.course_id, r.status, r.created_at
        FROM registrations r
        JOIN members m ON m.id = r.member_id
        WHERE r.course_id = @courseId
        ORDER BY r.id ASC;
        """;

    await using var cmd = new NpgsqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("courseId", courseId);

    var items = new List<RegistrationDetailResponse>();
    await using var reader = await cmd.ExecuteReaderAsync(ct);
    while (await reader.ReadAsync(ct))
    {
        items.Add(new RegistrationDetailResponse(
            Id: reader.GetInt32(0),
            MemberId: reader.GetInt32(1),
            FullName: reader.GetString(2),
            Email: reader.GetString(3),
            CourseId: reader.GetInt32(4),
            Status: reader.GetString(5),
            CreatedAt: reader.GetDateTime(6)));
    }

    return Results.Ok(items);
});

// POST /api/v1/courses/{courseId}/registrations — Tạo đăng ký mới
app.MapPost("/api/v1/courses/{courseId:int}/registrations", async (
    int courseId,
    CreateRegistrationRequest request,
    NpgsqlDataSource dataSource,
    HttpContext httpContext,
    CancellationToken ct) =>
{
    if (ValidatePositiveId(courseId, nameof(courseId), httpContext) is { } invalidCourseId)
    {
        return invalidCourseId;
    }

    if (ValidatePositiveId(request.MemberId, "memberId", httpContext) is { } invalidMemberId)
    {
        return invalidMemberId;
    }

    await using var conn = await dataSource.OpenConnectionAsync(ct);

    int capacity;
    await using (var courseCmd = new NpgsqlCommand(
        "SELECT capacity FROM courses WHERE id = @courseId;", conn))
    {
        courseCmd.Parameters.AddWithValue("courseId", courseId);
        var result = await courseCmd.ExecuteScalarAsync(ct);
        if (result is null)
        {
            return CreateProblem(
                StatusCodes.Status404NotFound,
                "course-not-found",
                "Course Not Found",
                $"Course {courseId} does not exist.",
                httpContext);
        }
        capacity = (int)result;
    }

    await using (var memberCmd = new NpgsqlCommand(
        "SELECT EXISTS (SELECT 1 FROM members WHERE id = @memberId);", conn))
    {
        memberCmd.Parameters.AddWithValue("memberId", request.MemberId);
        var memberExists = (bool)(await memberCmd.ExecuteScalarAsync(ct) ?? false);
        if (!memberExists)
        {
            return CreateProblem(
                StatusCodes.Status404NotFound,
                "member-not-found",
                "Member Not Found",
                $"Member {request.MemberId} does not exist.",
                httpContext);
        }
    }

    await using (var countCmd = new NpgsqlCommand(
        "SELECT COUNT(*) FROM registrations WHERE course_id = @courseId AND status <> 'cancelled';", conn))
    {
        countCmd.Parameters.AddWithValue("courseId", courseId);
        var activeCount = (long)(await countCmd.ExecuteScalarAsync(ct) ?? 0L);
        if (activeCount >= capacity)
        {
            return CreateProblem(
                StatusCodes.Status409Conflict,
                "course-capacity-reached",
                "Course Capacity Reached",
                $"Course {courseId} has reached its maximum capacity of {capacity}.",
                httpContext);
        }
    }

    const string insertSql = """
        INSERT INTO registrations (member_id, course_id)
        VALUES (@memberId, @courseId)
        RETURNING id, member_id, course_id, status;
        """;

    try
    {
        await using var insertCmd = new NpgsqlCommand(insertSql, conn);
        insertCmd.Parameters.AddWithValue("memberId", request.MemberId);
        insertCmd.Parameters.AddWithValue("courseId", courseId);

        await using var reader = await insertCmd.ExecuteReaderAsync(ct);
        await reader.ReadAsync(ct);

        var created = new RegistrationResponse(
            Id: reader.GetInt32(0),
            MemberId: reader.GetInt32(1),
            CourseId: reader.GetInt32(2),
            Status: reader.GetString(3));

        return Results.Created($"/api/v1/registrations/{created.Id}", created);
    }
    catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
    {
        return CreateProblem(
            StatusCodes.Status409Conflict,
            "duplicate-registration",
            "Duplicate Registration",
            $"Member {request.MemberId} is already registered for course {courseId}.",
            httpContext);
    }
});

// PATCH /api/v1/registrations/{registrationId} — Xác nhận (hoặc cập nhật trạng thái) đăng ký
app.MapPatch("/api/v1/registrations/{registrationId:int}", async (
    int registrationId,
    UpdateRegistrationStatusRequest request,
    NpgsqlDataSource dataSource,
    HttpContext httpContext,
    CancellationToken ct) =>
{
    if (ValidatePositiveId(registrationId, nameof(registrationId), httpContext) is { } invalidId)
    {
        return invalidId;
    }

    var normalizedStatus = request.Status?.Trim().ToLowerInvariant();
    if (normalizedStatus is not ("confirmed" or "cancelled" or "pending"))
    {
        return CreateProblem(
            StatusCodes.Status400BadRequest,
            "invalid-status",
            "Invalid Status",
            "Status must be one of: 'pending', 'confirmed', or 'cancelled'.",
            httpContext);
    }

    await using var conn = await dataSource.OpenConnectionAsync(ct);

    string? currentStatus;
    await using (var selectCmd = new NpgsqlCommand(
        "SELECT status FROM registrations WHERE id = @registrationId;", conn))
    {
        selectCmd.Parameters.AddWithValue("registrationId", registrationId);
        currentStatus = (string?)await selectCmd.ExecuteScalarAsync(ct);
    }

    if (currentStatus is null)
    {
        return CreateProblem(
            StatusCodes.Status404NotFound,
            "registration-not-found",
            "Registration Not Found",
            $"Registration {registrationId} does not exist.",
            httpContext);
    }

    if (currentStatus == "cancelled" && normalizedStatus == "confirmed")
    {
        return CreateProblem(
            StatusCodes.Status409Conflict,
            "invalid-status-transition",
            "Invalid Status Transition",
            $"Registration {registrationId} is already cancelled and cannot be confirmed.",
            httpContext);
    }

    const string updateSql = """
        UPDATE registrations
        SET status = @status
        WHERE id = @registrationId
        RETURNING id, member_id, course_id, status;
        """;

    await using var updateCmd = new NpgsqlCommand(updateSql, conn);
    updateCmd.Parameters.AddWithValue("status", normalizedStatus);
    updateCmd.Parameters.AddWithValue("registrationId", registrationId);

    await using var reader = await updateCmd.ExecuteReaderAsync(ct);
    await reader.ReadAsync(ct);

    var updated = new RegistrationResponse(
        Id: reader.GetInt32(0),
        MemberId: reader.GetInt32(1),
        CourseId: reader.GetInt32(2),
        Status: reader.GetString(3));

    return Results.Ok(updated);
});

// DELETE /api/v1/registrations/{registrationId} — Huỷ đăng ký
app.MapDelete("/api/v1/registrations/{registrationId:int}", async (
    int registrationId,
    NpgsqlDataSource dataSource,
    HttpContext httpContext,
    CancellationToken ct) =>
{
    if (ValidatePositiveId(registrationId, nameof(registrationId), httpContext) is { } invalidId)
    {
        return invalidId;
    }

    await using var conn = await dataSource.OpenConnectionAsync(ct);

    string? currentStatus;
    await using (var selectCmd = new NpgsqlCommand(
        "SELECT status FROM registrations WHERE id = @registrationId;", conn))
    {
        selectCmd.Parameters.AddWithValue("registrationId", registrationId);
        currentStatus = (string?)await selectCmd.ExecuteScalarAsync(ct);
    }

    if (currentStatus is null)
    {
        return CreateProblem(
            StatusCodes.Status404NotFound,
            "registration-not-found",
            "Registration Not Found",
            $"Registration {registrationId} does not exist.",
            httpContext);
    }

    if (currentStatus == "cancelled")
    {
        return CreateProblem(
            StatusCodes.Status409Conflict,
            "already-cancelled",
            "Registration Already Cancelled",
            $"Registration {registrationId} has already been cancelled.",
            httpContext);
    }

    await using var cancelCmd = new NpgsqlCommand(
        "UPDATE registrations SET status = 'cancelled' WHERE id = @registrationId;", conn);
    cancelCmd.Parameters.AddWithValue("registrationId", registrationId);
    await cancelCmd.ExecuteNonQueryAsync(ct);

    return Results.NoContent();
});

app.Run();

internal sealed record CreateRegistrationRequest(int MemberId);

internal sealed record UpdateRegistrationStatusRequest(string Status);

internal sealed record RegistrationResponse(int Id, int MemberId, int CourseId, string Status);

internal sealed record RegistrationDetailResponse(
    int Id,
    int MemberId,
    string FullName,
    string Email,
    int CourseId,
    string Status,
    DateTime CreatedAt);

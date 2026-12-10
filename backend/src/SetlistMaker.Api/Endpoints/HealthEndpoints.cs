using SetlistMaker.Api.Data;

namespace SetlistMaker.Api.Endpoints;

public static class HealthEndpoints
{
    public static RouteGroupBuilder MapHealthEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/health", async (AppDbContext db, CancellationToken ct) =>
        {
            var canConnect = await db.Database.CanConnectAsync(ct);
            return canConnect
                ? Results.Ok(new { status = "ok", database = "connected" })
                : Results.Problem("データベースへ接続できません．", statusCode: StatusCodes.Status503ServiceUnavailable);
        });

        return group;
    }
}

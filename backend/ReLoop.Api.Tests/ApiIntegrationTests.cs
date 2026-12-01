using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ReLoop.Api.Data;
using ReLoop.Api.Identity;
using ReLoop.Api.Services;

namespace ReLoop.Api.Tests;

public class ApiIntegrationTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly WebApplicationFactory<Program> _factory;

    public ApiIntegrationTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting("Jwt:SecretKey", "integration-test-secret-key-at-least-32-chars!!");
                builder.UseSetting("Jwt:Issuer", "ReLoop.Api");
                builder.UseSetting("Jwt:Audience", "ReLoop.Client");
                builder.UseSetting("Jwt:ExpirationHours", "24");

                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<DbContextOptions<ReLoopDbContext>>();
                    services.RemoveAll<IDbContextOptionsConfiguration<ReLoopDbContext>>();
                    services.AddDbContext<ReLoopDbContext>(options => options.UseSqlite(_connection));

                    using var sp = services.BuildServiceProvider();
                    using var scope = sp.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<ReLoopDbContext>();
                    db.Database.EnsureCreated();
                });
            });
    }

    public void Dispose()
    {
        _factory.Dispose();
        _connection.Dispose();
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync(string email, string password = "password123")
    {
        var client = _factory.CreateClient();
        var reg = await client.PostAsJsonAsync("/api/auth/register", new { email, password });
        if (!reg.IsSuccessStatusCode)
        {
            var body = await reg.Content.ReadAsStringAsync();
            throw new InvalidOperationException($"Register failed {(int)reg.StatusCode}: {body}");
        }
        var auth = await reg.Content.ReadFromJsonAsync<AuthResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        return client;
    }

    [Fact]
    public async Task Health_ReturnsOkWithoutAuth_AndProtectedRoutesReturn401()
    {
        var client = _factory.CreateClient();

        var health = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);

        var problems = await client.GetAsync("/api/problems");
        Assert.Equal(HttpStatusCode.Unauthorized, problems.StatusCode);

        var review = await client.GetAsync("/api/review?date=2026-12-01");
        Assert.Equal(HttpStatusCode.Unauthorized, review.StatusCode);
    }

    [Fact]
    public async Task OwnershipIsolation_CrossUserReadAndMutationsAreRejected()
    {
        var userA = await CreateAuthenticatedClientAsync("alice@example.com");
        var userB = await CreateAuthenticatedClientAsync("bob@example.com");

        var createResp = await userA.PostAsJsonAsync("/api/problems", new
        {
            name = "Binary Search",
            source = "LeetCode",
            url = "https://leetcode.com/problems/binary-search",
            localDate = "2026-12-01"
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await createResp.Content.ReadFromJsonAsync<ProblemSummaryDto>();

        // User B cannot see Alice's problem in lists or endpoints
        var bobList = await userB.GetFromJsonAsync<List<ProblemSummaryDto>>("/api/problems");
        Assert.Empty(bobList!);

        Assert.Equal(HttpStatusCode.NotFound, (await userB.GetAsync($"/api/problems/{created!.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await userB.PutAsJsonAsync($"/api/problems/{created.Id}", new { name = "X", source = "Y" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await userB.PostAsync($"/api/problems/{created.Id}/archive", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await userB.PostAsync($"/api/problems/{created.Id}/restore", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await userB.PostAsJsonAsync($"/api/review/{created.Id}/result", new { result = 3, localDate = "2026-12-08" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await userB.PostAsJsonAsync($"/api/review/{created.Id}/snooze", new { postponeDays = 7, localDate = "2026-12-08" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await userB.PostAsync($"/api/review/{created.Id}/undo", null)).StatusCode);
    }

    [Fact]
    public async Task ApiValidationAndArchivedRestrictions_AndCanUndoFlagWorkEndToEnd()
    {
        var client = await CreateAuthenticatedClientAsync("charlie@example.com");

        // Invalid URL scheme rejected
        var badUrl = await client.PostAsJsonAsync("/api/problems", new
        {
            name = "Bad URL",
            source = "LC",
            url = "javascript:alert(1)",
            localDate = "2026-12-01"
        });
        Assert.Equal(HttpStatusCode.BadRequest, badUrl.StatusCode);

        // Missing date on GET /api/review rejected
        var missingDate = await client.GetAsync("/api/review");
        Assert.Equal(HttpStatusCode.BadRequest, missingDate.StatusCode);

        // Create valid problem
        var created = await (await client.PostAsJsonAsync("/api/problems", new
        {
            name = "Valid Problem",
            source = "Codeforces",
            url = "https://codeforces.com/problemset/problem/1/A",
            localDate = "2026-12-01"
        })).Content.ReadFromJsonAsync<ProblemSummaryDto>();
        Assert.False(created!.CanUndo);

        // Review on due date -> canUndo becomes true
        var reviewed = await (await client.PostAsJsonAsync($"/api/review/{created.Id}/result", new
        {
            result = ReviewResult.SolvedIndependently,
            localDate = "2026-12-08"
        })).Content.ReadFromJsonAsync<ProblemSummaryDto>();
        Assert.True(reviewed!.CanUndo);

        var activeList = await client.GetFromJsonAsync<List<ProblemSummaryDto>>("/api/problems");
        Assert.NotNull(activeList);
        Assert.Single(activeList);
        Assert.True(activeList[0].CanUndo);

        // Archive -> excluded from active, rejected for edit/review/snooze/undo, and locks undo permanently
        var archived = await client.PostAsync($"/api/problems/{created.Id}/archive", null);
        Assert.Equal(HttpStatusCode.OK, archived.StatusCode);

        Assert.Empty((await client.GetFromJsonAsync<List<ProblemSummaryDto>>("/api/problems"))!);
        Assert.Single((await client.GetFromJsonAsync<List<ProblemSummaryDto>>("/api/problems/archived"))!);

        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync($"/api/problems/{created.Id}", new { name = "X", source = "Y" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"/api/review/{created.Id}/result", new { result = 3, localDate = "2026-12-08" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"/api/review/{created.Id}/snooze", new { postponeDays = 7, localDate = "2026-12-22" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsync($"/api/review/{created.Id}/undo", null)).StatusCode);

        // Restore -> Undo remains permanently locked
        var restored = await (await client.PostAsync($"/api/problems/{created.Id}/restore", null)).Content.ReadFromJsonAsync<ProblemSummaryDto>();
        Assert.False(restored!.IsArchived);
        Assert.False(restored.CanUndo);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsync($"/api/review/{created.Id}/undo", null)).StatusCode);
    }

    [Fact]
    public async Task AuthEndpoints_RateLimitExcessiveRequestsPerForwardedIp_Returns429()
    {
        var client = _factory.CreateClient();

        for (var i = 0; i < 10; i++)
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
            {
                Content = JsonContent.Create(new { email = "nobody@example.com", password = "wrongpassword" })
            };
            req.Headers.Add("X-Forwarded-For", "203.0.113.50");

            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
        }

        // 11th request from the same forwarded IP exceeds the 10/min limit
        using var blockedReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/register")
        {
            Content = JsonContent.Create(new { email = "ratelimited@example.com", password = "password123" })
        };
        blockedReq.Headers.Add("X-Forwarded-For", "203.0.113.50");

        var blockedResp = await client.SendAsync(blockedReq);
        Assert.Equal(HttpStatusCode.TooManyRequests, blockedResp.StatusCode);

        // A different forwarded IP still has its own independent quota
        using var otherIpReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new { email = "nobody@example.com", password = "wrongpassword" })
        };
        otherIpReq.Headers.Add("X-Forwarded-For", "203.0.113.51");

        var otherIpResp = await client.SendAsync(otherIpReq);
        Assert.Equal(HttpStatusCode.Unauthorized, otherIpResp.StatusCode);
    }
}

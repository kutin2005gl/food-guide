using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using WebAPI.Models.Entities;
using WebAPI.Services;
using Xunit;

namespace WebAPI.Tests;

public sealed class TourTests
{
    private const string Route = "/api/tour";
    private const int MissingId = int.MaxValue;

    [Fact]
    public async Task PublicToursRankByNearestActiveStopAndGroupDistances()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        await using var db = factory.OpenDatabaseContext();
        (await db.Tours.SingleAsync()).IsActive = false;

        var far = AddTour("Far", new Poi { Name = "Far stop", Longitude = 2 });
        var missing = AddTour("No coordinates",
            new Poi { Name = "Unset coordinates" },
            new Poi { Name = "Invalid coordinates", Latitude = 91 },
            new Poi { Name = "Inactive stop", Longitude = 0.001, IsActive = false });
        var region = AddTour("Region", new Poi { Name = "Regional stop", Longitude = 1 });
        var near = AddTour("Near", new Poi { Name = "Nearby stop", Longitude = 0.2 });
        var nearest = AddTour("Nearest",
            new Poi { Name = "First stop", Longitude = 3 },
            new Poi { Name = "Nearest inactive stop", Longitude = 0.001, IsActive = false },
            new Poi { Name = "Nearest active stop", Longitude = 0.00765 });
        await db.SaveChangesAsync();

        var ordinary = (await client.GetFromJsonAsync<JsonElement[]>(Route))!;
        Assert.Equal(new[] { far.Id, missing.Id, region.Id, near.Id, nearest.Id },
            ordinary.Select(tour => tour.GetProperty("id").GetInt32()));
        Assert.All(ordinary, tour =>
        {
            Assert.False(tour.TryGetProperty("distanceMeters", out _));
            Assert.False(tour.TryGetProperty("distanceGroup", out _));
        });

        var ranked = (await client.GetFromJsonAsync<JsonElement[]>($"{Route}?lat=0&lng=0"))!;
        Assert.Equal(new[] { nearest.Id, near.Id, region.Id, far.Id, missing.Id },
            ranked.Select(tour => tour.GetProperty("id").GetInt32()));
        Assert.Equal(new[] { "near", "near", "region", "far", "far" },
            ranked.Select(tour => tour.GetProperty("distanceGroup").GetString()));
        Assert.InRange(ranked[0].GetProperty("distanceMeters").GetDouble(), 850, 851);
        Assert.False(ranked[^1].TryGetProperty("distanceMeters", out _));
        Assert.True(JsonElement.DeepEquals(ordinary[^1].GetProperty("pois"), ranked[0].GetProperty("pois")));

        Tour AddTour(string name, params Poi[] stops)
        {
            var tour = new Tour
            {
                Name = name,
                TourPois = stops.Select((poi, index) => new TourPoi { Poi = poi, Order = index + 1 }).ToList()
            };
            db.Tours.Add(tour);
            return tour;
        }
    }

    [Fact]
    public async Task AnonymousTourRankingIgnoresUnverifiedStops()
    {
        await using var factory = new ApiFactory();
        using var visitor = factory.CreateClient();
        await using var db = factory.OpenDatabaseContext();
        (await db.Tours.SingleAsync()).IsActive = false;

        var hidden = new Poi { Name = "Unverified nearby stop", Longitude = 0.001, IsVerified = false };
        var visible = new Poi { Name = "Verified regional stop", Longitude = 1 };
        var hiddenOnly = new Tour
        {
            Name = "Unverified stops only",
            TourPois = [new TourPoi { Poi = hidden, Order = 1 }]
        };
        var mixed = new Tour
        {
            Name = "Mixed stops",
            TourPois = [new TourPoi { Poi = hidden, Order = 1 }, new TourPoi { Poi = visible, Order = 2 }]
        };
        db.Tours.AddRange(hiddenOnly, mixed);
        await db.SaveChangesAsync();

        var ranked = (await visitor.GetFromJsonAsync<JsonElement[]>($"{Route}?lat=0&lng=0"))!;
        Assert.Equal(new[] { mixed.Id, hiddenOnly.Id }, ranked.Select(tour => tour.GetProperty("id").GetInt32()));
        Assert.Equal("region", ranked[0].GetProperty("distanceGroup").GetString());
        Assert.InRange(ranked[0].GetProperty("distanceMeters").GetDouble(), 111_000, 112_000);
        var stop = Assert.Single(ranked[0].GetProperty("pois").EnumerateArray());
        Assert.Equal(visible.Id, stop.GetProperty("poiId").GetInt32());
        Assert.Equal("far", ranked[1].GetProperty("distanceGroup").GetString());
        Assert.False(ranked[1].TryGetProperty("distanceMeters", out _));
        Assert.Empty(ranked[1].GetProperty("pois").EnumerateArray());
    }

    [Theory]
    [InlineData("lat=10")]
    [InlineData("lng=106")]
    [InlineData("lat=&lng=")]
    [InlineData("lat=-90.01&lng=0")]
    [InlineData("lat=90.01&lng=0")]
    [InlineData("lat=0&lng=-180.01")]
    [InlineData("lat=0&lng=180.01")]
    [InlineData("lat=NaN&lng=0")]
    [InlineData("lat=0&lng=Infinity")]
    [InlineData("lat=abc&lng=106")]
    public async Task PublicToursRejectInvalidCoordinatesWithVietnameseMessage(string query)
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"{Route}?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Vui lòng cung cấp cả vĩ độ", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task PublicToursReturnStopsInOrderAndHideDeletedTours()
    {
        await using var factory = new ApiFactory();
        using var publicClient = factory.CreateClient();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);

        var tour = Assert.Single(await publicClient.GetFromJsonAsync<JsonElement[]>(Route) ?? []);
        var id = tour.GetProperty("id").GetInt32();
        var stops = tour.GetProperty("pois").EnumerateArray().ToArray();
        Assert.Equal(7, stops.Length);
        Assert.Equal(Enumerable.Range(1, stops.Length), stops.Select(stop => stop.GetProperty("order").GetInt32()));
        Assert.Equal(stops.Length, stops.Select(stop => stop.GetProperty("poiId").GetInt32()).Distinct().Count());
        Assert.All(stops, stop => Assert.False(string.IsNullOrWhiteSpace(stop.GetProperty("name").GetString())));

        using var deleted = await admin.DeleteAsync($"{Route}/{id}");
        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
        Assert.Empty((await publicClient.GetFromJsonAsync<JsonElement[]>(Route))!);

        using var database = factory.OpenDatabaseContext();
        Assert.False((await database.Tours.FindAsync(id))!.IsActive);
    }

    [Fact]
    public async Task AdminCanCreateAndReorderTourWithOrderedResponses()
    {
        await using var factory = new ApiFactory();
        await using var host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddSingleton<TranslateService>(new StubTranslator(SuccessfulTranslation))));
        using var publicClient = host.CreateClient();
        using var admin = host.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);

        var seededTour = Assert.Single((await publicClient.GetFromJsonAsync<JsonElement[]>(Route))!);
        var stops = seededTour.GetProperty("pois").EnumerateArray().Take(2).Select(stop => new
        {
            poiId = stop.GetProperty("poiId").GetInt32(),
            name = stop.GetProperty("name").GetString()
        }).ToArray();
        Assert.Equal(2, stops.Length);

        var initial = new { name = "Tasting tour", description = "Two stops", poiIds = new[] { stops[0].poiId, stops[1].poiId } };
        using var created = await admin.PostAsJsonAsync(Route, initial);
        Assert.Contains(created.StatusCode, new[] { HttpStatusCode.OK, HttpStatusCode.Created });
        var createdTour = await created.Content.ReadFromJsonAsync<JsonElement>();
        var id = createdTour.GetProperty("id").GetInt32();
        Assert.NotEqual(seededTour.GetProperty("id").GetInt32(), id);
        var expected = new
        {
            id,
            initial.name,
            initial.description,
            isActive = true,
            pois = stops.Select((stop, index) => new { order = index + 1, stop.poiId, stop.name }).ToArray()
        };
        Assert.True(JsonElement.DeepEquals(JsonSerializer.SerializeToElement(expected), createdTour), createdTour.GetRawText());

        var translations = await admin.GetFromJsonAsync<JsonElement[]>($"{Route}/{id}/translations");
        Assert.Equal(new[] { "en", "fr", "ja", "ko", "zh" }, translations!.Select(t => t.GetProperty("language").GetString()));
        Assert.All(translations!, item =>
        {
            var language = item.GetProperty("language").GetString();
            Assert.Equal($"{language}: {initial.name}", item.GetProperty("name").GetString());
            Assert.Equal($"{language}: {initial.description}", item.GetProperty("description").GetString());
        });

        var reordered = new { name = "Evening tasting tour", description = "Reversed stops", poiIds = new[] { stops[1].poiId, stops[0].poiId } };
        using var updated = await admin.PutAsJsonAsync($"{Route}/{id}", reordered);
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var updatedTour = await updated.Content.ReadFromJsonAsync<JsonElement>();
        var expectedUpdate = expected with
        {
            name = reordered.name,
            description = reordered.description,
            pois = stops.Reverse().Select((stop, index) => new { order = index + 1, stop.poiId, stop.name }).ToArray()
        };
        Assert.True(JsonElement.DeepEquals(JsonSerializer.SerializeToElement(expectedUpdate), updatedTour), updatedTour.GetRawText());

        var tours = await publicClient.GetFromJsonAsync<JsonElement[]>(Route);
        var readTour = Assert.Single(tours!, tour => tour.GetProperty("id").GetInt32() == id);
        Assert.True(JsonElement.DeepEquals(updatedTour, readTour), readTour.GetRawText());

        using var manual = await admin.PutAsJsonAsync($"{Route}/{id}/translations/fr", new
        {
            name = "Titre corrigé", description = "Description corrigée"
        });
        Assert.Equal(HttpStatusCode.OK, manual.StatusCode);
        using var unchangedSource = await admin.PutAsJsonAsync($"{Route}/{id}?lang=fr", reordered);
        Assert.Equal(HttpStatusCode.OK, unchangedSource.StatusCode);
        Assert.Equal("Titre corrigé", (await unchangedSource.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("name").GetString());
        using var retranslated = await admin.PutAsJsonAsync($"{Route}/{id}?lang=fr", new
        {
            reordered.name, reordered.description, reordered.poiIds, retranslate = true
        });
        Assert.Equal(HttpStatusCode.OK, retranslated.StatusCode);
        Assert.Equal($"fr: {reordered.name}", (await retranslated.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("name").GetString());
    }

    [Fact]
    public async Task ExistingToursBackfillTheRequestedLanguageAndKeepTheVietnameseSource()
    {
        await using var factory = new ApiFactory();
        await using var host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddSingleton<TranslateService>(new StubTranslator(SuccessfulTranslation))));
        using var client = host.CreateClient();
        await using var db = factory.OpenDatabaseContext();
        var original = Assert.Single((await client.GetFromJsonAsync<JsonElement[]>(Route))!);
        var name = original.GetProperty("name").GetString();
        var description = original.GetProperty("description").GetString();
        Assert.Empty(await db.TourTranslations.ToListAsync());

        foreach (var language in new[] { "en", "fr", "ja", "ko", "zh" })
        {
            var localized = Assert.Single((await client.GetFromJsonAsync<JsonElement[]>(
                $"{Route}?lang=%20{language.ToUpperInvariant()}%20"))!);
            Assert.Equal($"{language}: {name}", localized.GetProperty("name").GetString());
            Assert.Equal($"{language}: {description}", localized.GetProperty("description").GetString());
            Assert.Equal(name, localized.GetProperty("sourceName").GetString());
            Assert.Equal(description, localized.GetProperty("sourceDescription").GetString());
            Assert.True(JsonElement.DeepEquals(original.GetProperty("pois"), localized.GetProperty("pois")));
            Assert.Single(await db.TourTranslations.Where(t => t.Language == language).ToListAsync());
        }

        foreach (var language in new[] { "vi", "unsupported" })
        {
            var fallback = Assert.Single((await client.GetFromJsonAsync<JsonElement[]>($"{Route}?lang={language}"))!);
            Assert.True(JsonElement.DeepEquals(original, fallback), fallback.GetRawText());
        }
    }

    [Fact]
    public async Task ManualTranslationsSurviveFailedAndEmptyAutomaticResults()
    {
        const string sourceName = "Tên tiếng Việt đã sửa";
        const string sourceDescription = "Mô tả tiếng Việt đã sửa";
        await using var factory = new ApiFactory();
        await using var host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddSingleton<TranslateService>(new StubTranslator((text, _, language) => (text, language) switch
            {
                (sourceName, "en") => ("Updated English title", true),
                (_, "en") => ("  ", true),
                _ => (text, false)
            }))));
        using var visitor = host.CreateClient();
        using var admin = host.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);

        var original = Assert.Single((await visitor.GetFromJsonAsync<JsonElement[]>(Route))!);
        var id = original.GetProperty("id").GetInt32();
        var stops = original.GetProperty("pois").EnumerateArray().Select(stop => stop.GetProperty("poiId").GetInt32()).ToArray();
        var english = new { name = "Edited English title", description = "Edited English description" };
        var french = new { name = "Titre corrigé", description = "Description corrigée" };
        using var anonymous = await visitor.PutAsJsonAsync($"{Route}/{id}/translations/en", english);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        using var editEnglish = await admin.PutAsJsonAsync($"{Route}/{id}/translations/EN", english);
        Assert.Equal(HttpStatusCode.OK, editEnglish.StatusCode);
        using var editFrench = await admin.PutAsJsonAsync($"{Route}/{id}/translations/fr", french);
        Assert.Equal(HttpStatusCode.OK, editFrench.StatusCode);

        using var update = await admin.PutAsJsonAsync($"{Route}/{id}?lang=en", new
        {
            name = sourceName, description = sourceDescription, poiIds = stops
        });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var updated = await update.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Updated English title", updated.GetProperty("name").GetString());
        Assert.Equal(english.description, updated.GetProperty("description").GetString());

        var localizedFrench = Assert.Single((await visitor.GetFromJsonAsync<JsonElement[]>($"{Route}?lang=fr"))!);
        Assert.Equal(french.name, localizedFrench.GetProperty("name").GetString());
        Assert.Equal(french.description, localizedFrench.GetProperty("description").GetString());
        var fallback = Assert.Single((await visitor.GetFromJsonAsync<JsonElement[]>($"{Route}?lang=ja"))!);
        Assert.Equal(sourceName, fallback.GetProperty("name").GetString());
        Assert.Equal(sourceDescription, fallback.GetProperty("description").GetString());

        await using var db = factory.OpenDatabaseContext();
        Assert.Equal(new[] { "en", "fr" }, await db.TourTranslations.OrderBy(t => t.Language).Select(t => t.Language).ToArrayAsync());
    }

    [Fact]
    public async Task TourTranslationMigrationPreservesExistingToursAndStops()
    {
        const string previousMigration = "20261202000000_RemoveModelManagedDemoPois";
        const string name = "Tour đã lưu";
        const string description = "Mô tả đã lưu";
        await using var factory = new ApiFactory();
        int id;
        await using (var before = factory.OpenDatabaseContext())
        {
            await before.GetService<IMigrator>().MigrateAsync(previousMigration);
            var tour = new Tour
            {
                Name = name,
                Description = description,
                TourPois = [new TourPoi { PoiId = 1, Order = 1 }]
            };
            before.Tours.Add(tour);
            await before.SaveChangesAsync();
            id = tour.Id;
        }

        using var client = factory.CreateClient();
        var saved = Assert.Single((await client.GetFromJsonAsync<JsonElement[]>(Route))!);
        Assert.Equal(id, saved.GetProperty("id").GetInt32());
        Assert.Equal(name, saved.GetProperty("name").GetString());
        Assert.Equal(description, saved.GetProperty("description").GetString());
        Assert.Equal(1, Assert.Single(saved.GetProperty("pois").EnumerateArray()).GetProperty("poiId").GetInt32());

        await using var db = factory.OpenDatabaseContext();
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.Empty(await db.TourTranslations.ToListAsync());
        db.TourTranslations.Add(new TourTranslation { TourId = id, Language = "en", Name = "Existing tour" });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        db.TourTranslations.Add(new TourTranslation { TourId = id, Language = "en", Name = "Duplicate" });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Theory]
    [InlineData(" ", 2)]
    [InlineData("Tasting tour", MissingId)]
    public async Task TourWritesRejectBlankNamesAndUnknownPoisWithoutSaving(string name, int secondPoiId)
    {
        await using var factory = new ApiFactory();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);

        var before = await admin.GetStringAsync(Route);
        var body = new { name, description = "Invalid tour", poiIds = new[] { 1, secondPoiId } };
        using var created = await admin.PostAsJsonAsync(Route, body);
        Assert.Equal(HttpStatusCode.BadRequest, created.StatusCode);

        using var updated = await admin.PutAsJsonAsync($"{Route}/1", body);
        Assert.Equal(HttpStatusCode.BadRequest, updated.StatusCode);
        Assert.Equal(before, await admin.GetStringAsync(Route));
    }

    [Fact]
    public async Task TourWritesRejectInvalidBodiesAndMissingIds()
    {
        await using var factory = new ApiFactory();
        using var admin = factory.CreateClient();
        await factory.AuthenticateAsAdminAsync(admin);

        using var invalidCreate = await admin.PostAsJsonAsync(Route, new { description = "", poiIds = new[] { 1 } });
        Assert.Equal(HttpStatusCode.BadRequest, invalidCreate.StatusCode);
        var valid = new { name = "Tasting tour", description = "", poiIds = new[] { 1 } };
        var invalidUpdates = new[]
        {
            new { name = " ", valid.description, valid.poiIds },
            new { valid.name, valid.description, poiIds = Array.Empty<int>() }
        };
        foreach (var body in invalidUpdates)
        {
            using var invalid = await admin.PutAsJsonAsync($"{Route}/1", body);
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        }

        using var missingUpdate = await admin.PutAsJsonAsync($"{Route}/{MissingId}", valid);
        using var missingDelete = await admin.DeleteAsync($"{Route}/{MissingId}");
        Assert.Equal(HttpStatusCode.NotFound, missingUpdate.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingDelete.StatusCode);
    }

    private static (string Text, bool Succeeded) SuccessfulTranslation(string text, string source, string target)
    {
        Assert.Equal("vi", source);
        return ($"{target}: {text}", true);
    }

    [Fact]
    public async Task FailedBackfillIsNotRetriedOnEveryAnonymousRequest()
    {
        var calls = 0;
        await using var factory = new ApiFactory();
        await using var host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddSingleton<TranslateService>(new StubTranslator((text, _, _) =>
            {
                Interlocked.Increment(ref calls);
                return (text, false);
            }))));
        using var client = host.CreateClient();

        Assert.Single((await client.GetFromJsonAsync<JsonElement[]>($"{Route}?lang=en"))!);
        var afterFirst = calls;
        Assert.True(afterFirst > 0);
        Assert.Single((await client.GetFromJsonAsync<JsonElement[]>($"{Route}?lang=en"))!);
        Assert.Equal(afterFirst, calls);
    }

    private sealed class StubTranslator(Func<string, string, string, (string, bool)> translate)
        : TranslateService(NullLogger<TranslateService>.Instance)
    {
        public override Task<(string Text, bool Succeeded)> TranslateAsync(string text, string fromLang, string toLang) =>
            Task.FromResult(translate(text, fromLang, toLang));
    }
}

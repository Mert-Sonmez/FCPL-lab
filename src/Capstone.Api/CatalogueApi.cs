using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using Capstone.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using SharpQuest.Contracts;

namespace Capstone.Api;

public static class CatalogueApi
{
    public static IServiceCollection AddCatalogue(this IServiceCollection services)
    {
        services.AddSingleton<IItemStore, CourseStore>();
        services.ConfigureHttpJsonOptions(o =>
            o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        return services;
    }

    public static IEndpointRouteBuilder MapCatalogue(this IEndpointRouteBuilder app)
    {
        var items = app.MapGroup("/items");
        items.MapGet("", List);
        items.MapGet("/{id}", GetOne);

        var changes = items.MapGroup("").AddEndpointFilter(ApiKey.Require);
        changes.MapPost("", Add);
        changes.MapDelete("/{id}", Remove);

        return app;
    }

    private static Ok<List<CourseDto>> List(IItemStore store)
    {
        var list = store.All()
            .OfType<Course>()
            .Select(ToDto)
            .ToList();
        return TypedResults.Ok(list);
    }

    private static Results<Ok<CourseDto>, NotFound> GetOne(string id, IItemStore store) =>
        store.FindById(id) is Course course
            ? TypedResults.Ok(ToDto(course))
            : TypedResults.NotFound();

    private static Results<Created<CourseDto>, BadRequest<string>, Conflict<string>> Add(
        CourseDto? dto,
        IItemStore store)
    {
        if (dto is null ||
            string.IsNullOrWhiteSpace(dto.Id) ||
            string.IsNullOrWhiteSpace(dto.DisplayName) ||
            dto.Credits is null ||
            string.IsNullOrWhiteSpace(dto.AssessmentType))
        {
            return TypedResults.BadRequest("Invalid course data.");
        }

        if (!Enum.TryParse<Assessment>(dto.AssessmentType, true, out var assessment))
        {
            return TypedResults.BadRequest("Invalid assessment type.");
        }

        if (store.FindById(dto.Id) is not null)
        {
            return TypedResults.Conflict($"There is already a course with id '{dto.Id}'.");
        }

        try
        {
            Course course = assessment == Assessment.Exam
                ? new MandatoryCourse
                {
                    Id = dto.Id,
                    DisplayName = dto.DisplayName,
                    Credits = dto.Credits.Value,
                    AssessmentType = assessment
                }
                : new ElectiveCourse
                {
                    Id = dto.Id,
                    DisplayName = dto.DisplayName,
                    Credits = dto.Credits.Value,
                    AssessmentType = assessment
                };

            store.Add(course);
            return TypedResults.Created($"/items/{course.Id}", ToDto(course));
        }
        catch (ArgumentException ex)
        {
            return TypedResults.BadRequest(ex.Message);
        }
    }

    private static Results<NoContent, NotFound> Remove(string id, IItemStore store) =>
        store.Remove(id)
            ? TypedResults.NoContent()
            : TypedResults.NotFound();

    private static CourseDto ToDto(Course c) =>
        new CourseDto(c.Id, c.DisplayName, c.Credits, c.AssessmentType.ToString());
}
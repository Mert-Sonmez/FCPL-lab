using System;
using System.Collections.Generic;
using Capstone.Core;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using SharpQuest.Contracts;

namespace Capstone.Api.Wiring;

public sealed class Lab10Wiring : ILab10Wiring
{
    public IItemStore CreateStore() => new CourseStore();

    public IItemMapper CreateMapper() => new CourseMapper();

    public IItem CreateSample(int seed) => new MandatoryCourse
    {
        Id = $"cs-{seed}",
        DisplayName = $"Course {seed}",
        Credits = 5,
        AssessmentType = Assessment.Exam
    };

    public IReadOnlyList<Type> KindTypes => new[] { typeof(MandatoryCourse), typeof(ElectiveCourse) };

    public IItem CreateOfKind(int kind, int seed)
    {
        string id = $"{kind}-{seed}";
        string name = $"Course {seed}";

        if (kind == 0)
        {
            return new MandatoryCourse { Id = id, DisplayName = name, Credits = 3, AssessmentType = Assessment.Exam };
        }
        else
        {
            return new ElectiveCourse { Id = id, DisplayName = name, Credits = 3, AssessmentType = Assessment.Project };
        }
    }

    public void AddServices(IServiceCollection services) => services.AddCatalogue();

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapCatalogue();
}
using System;
using System.Collections.Generic;
using System.Reflection;
using SharpQuest.Contracts;

namespace Capstone.Core.Wiring;

public sealed class Lab12Wiring : ILab12Wiring
{
    public Type LabelAttribute => typeof(ShowAttribute);

    public IReadOnlyList<Type> KindTypes => new[] { typeof(MandatoryCourse), typeof(ElectiveCourse) };

    public IItem CreateOfKind(int kindIndex, int seed)
    {
        string id = $"{kindIndex}-{seed}";
        string name = $"Course {seed}";

        if (kindIndex == 0)
        {
            return new MandatoryCourse { Id = id, DisplayName = name, Credits = 3, AssessmentType = Assessment.Exam };
        }

        return new ElectiveCourse { Id = id, DisplayName = name, Credits = 3, AssessmentType = Assessment.Project };
    }

    public IReadOnlyList<DetailRow> Describe(object item) => ItemDescriber.Describe(item);

    public Type CheckAttribute => typeof(CheckAttribute);

    public IReadOnlyList<CheckResult> Run(Type fixture, Type marker) => CheckRunner.Run(fixture, marker);

    public IReadOnlyList<CheckResult> RunAll(Assembly assembly, Type marker) => CheckRunner.RunAll(assembly, marker);
}

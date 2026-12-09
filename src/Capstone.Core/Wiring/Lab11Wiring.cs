using System;
using System.Collections.Generic;
using Capstone.Core.Data;
using SharpQuest.Contracts;

namespace Capstone.Core.Wiring;

public sealed class Lab11Wiring : ILab11Wiring
{
    public IItem CreateSample(int seed) => new MandatoryCourse
    {
        Id = $"cs-{seed}",
        DisplayName = $"Course {seed}",
        Credits = 5,
        AssessmentType = Assessment.Exam
    };

    public IReadOnlyList<Type> KindTypes => new[] { typeof(MandatoryCourse), typeof(ElectiveCourse) };

    public IItem CreateOfKind(int kindIndex, int seed)
    {
        string id = $"{kindIndex}-{seed}";
        string name = $"Course {seed}";

        if (kindIndex == 0)
        {
            return new MandatoryCourse { Id = id, DisplayName = name, Credits = 3, AssessmentType = Assessment.Exam };
        }
        else
        {
            return new ElectiveCourse { Id = id, DisplayName = name, Credits = 3, AssessmentType = Assessment.Project };
        }
    }

    public IItemDatabase Open(string path) => CourseDatabase.Open(path);
}

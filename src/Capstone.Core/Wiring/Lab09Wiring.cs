using System;
using System.Collections.Generic;
using Capstone.Core.ViewModels;
using SharpQuest.Contracts;

namespace Capstone.Core.Wiring;
public sealed class Lab09Wiring : ILab09Wiring
{
    public IItemStore CreateStore() => new CourseStore();
    public IItem CreateSample(int seed)
    {
        int n = Math.Abs(seed);
        return new MandatoryCourse
        {
            Id = $"CS-{seed}",
            DisplayName = $"Course {seed}",
            Credits = 3 + (n % 4),
            AssessmentType = Assessment.Exam,
            Slot = new TimeSlot(DayOfWeek.Monday, new TimeOnly(8 + (n % 8), 0), new TimeOnly(10 + (n % 8), 0), $"A{100 + n}"),
            Semester = new Semester(1 + (n % 3), 1 + (n % 2)),
            Prerequisites = seed == 0 ? new List<string>() : new List<string> { $"PR-{seed}" },
            Room = $"A{100 + n}"
        };
    }
    public ICatalogueViewModel CreateViewModel(IItemStore store) => new CatalogueViewModel(store);
}

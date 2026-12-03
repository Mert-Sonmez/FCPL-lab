using System;
using System.Collections.Generic;
using Capstone.Core;

string filePath = "curriculum.json";
var store = await CourseStore.LoadAsync(filePath);

if (store.Count == 0)
{
    store.Add(new MandatoryCourse
    {
        Id = "CS101",
        DisplayName = "Programming Fundamentals",
        Credits = 6,
        AssessmentType = Assessment.Exam,
        Slot = new TimeSlot(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(10, 0), "A101"),
        Semester = new Semester(1, 1),
        Room = "A101"
    });
    store.Add(new ElectiveCourse
    {
        Id = "CS305",
        DisplayName = "AI Fundamentals",
        Credits = 4,
        AssessmentType = Assessment.Project,
        Slot = new TimeSlot(DayOfWeek.Wednesday, new TimeOnly(11, 0), new TimeOnly(13, 0), null),
        Semester = new Semester(3, 1),
        Prerequisites = new List<string> { "CS101" },
        Capacity = 40
    });

    await store.SaveAsync(filePath);
}

Console.WriteLine($"Loaded {store.Count} courses ({store.GetTotalCredits()} ECTS):");
foreach (Course c in store)
{
    Console.WriteLine($"- {c.Id}: {c.DisplayName} ({c.Credits} cr)");
}

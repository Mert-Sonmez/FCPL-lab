using System;
using System.Collections.Generic;
using Capstone.Core;
using SharpQuest.Contracts;

if (args.Length > 0 && args[0] == "--check")
{
    var results = CheckRunner.RunAll(typeof(Course).Assembly, typeof(CheckAttribute));
    foreach (var result in results)
    {
        if (result.Outcome == CheckOutcome.Passed)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.Write("PASS ");
        }
        else if (result.Outcome == CheckOutcome.Failed)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.Write("FAIL ");
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.Write("SKIP ");
        }

        Console.ResetColor();
        Console.WriteLine($"{result.Fixture}.{result.Check}" + (result.Message is null ? "" : $" — {result.Message}"));
    }

    return;
}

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

if (args.Length > 1 && args[0] == "--show")
{
    var found = store.FindById(args[1]);
    if (found is null)
    {
        Console.WriteLine($"Course not found: {args[1]}");
        return;
    }

    foreach (var row in ItemDescriber.Describe(found))
    {
        Console.WriteLine($"{row.Label}: {row.Value}");
    }

    return;
}

Console.WriteLine($"Loaded {store.Count} courses ({store.GetTotalCredits()} ECTS):");
foreach (Course c in store)
{
    Console.WriteLine($"- {c.Id}: {c.DisplayName} ({c.Credits} cr)");
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace Capstone.Core;

public sealed class CourseChecks
{
    private readonly CourseStore _store = new();

    [Check]
    public void Duplicate_course_id_is_rejected()
    {
        var first = new MandatoryCourse { Id = "CS101", DisplayName = "Programming", Credits = 5, AssessmentType = Assessment.Exam };
        var duplicate = new MandatoryCourse { Id = "CS101", DisplayName = "Algorithms", Credits = 5, AssessmentType = Assessment.Exam };

        _store.Add(first);
        try
        {
            _store.Add(duplicate);
        }
        catch (ArgumentException)
        {
            return;
        }

        throw new InvalidOperationException("Duplicate course id was allowed.");
    }

    [Check]
    public void Overlapping_time_slots_are_detected()
    {
        var first = new TimeSlot(DayOfWeek.Monday, new TimeOnly(10, 0), new TimeOnly(12, 0), "A101");
        var second = new TimeSlot(DayOfWeek.Monday, new TimeOnly(11, 0), new TimeOnly(13, 0), "A102");

        if (!first.Overlaps(second))
            throw new InvalidOperationException("Expected overlapping time slots to return true.");
    }

    [Check]
    public void Prerequisites_control_course_availability()
    {
        var intro = new MandatoryCourse { Id = "CS101", DisplayName = "Intro", Credits = 4, AssessmentType = Assessment.Exam };
        var advanced = new ElectiveCourse
        {
            Id = "CS201",
            DisplayName = "AI",
            Credits = 5,
            AssessmentType = Assessment.Project,
            Prerequisites = new List<string> { "CS101" }
        };

        _store.Add(intro);
        _store.Add(advanced);

        if (_store.CanTake("CS201", Array.Empty<string>()))
            throw new InvalidOperationException("Course should not be available without prerequisite.");

        if (!_store.CanTake("CS201", new[] { "CS101" }))
            throw new InvalidOperationException("Course should be available once prerequisite is passed.");
    }

    [Check]
    public void Describe_returns_labelled_rows_for_course()
    {
        var course = new MandatoryCourse
        {
            Id = "CS301",
            DisplayName = "Operating Systems",
            Credits = 6,
            AssessmentType = Assessment.Exam,
            Room = "B204"
        };

        var rows = ItemDescriber.Describe(course);
        if (!rows.Any(r => r.Label == "Code" && r.Value == "CS301"))
            throw new InvalidOperationException("Code row was missing.");

        if (!rows.Any(r => r.Label == "Room" && r.Value == "B204"))
            throw new InvalidOperationException("Room row was missing.");
    }
}

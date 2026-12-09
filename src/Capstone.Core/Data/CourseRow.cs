using System;
using System.Collections.Generic;

namespace Capstone.Core.Data;

public sealed class CourseRow
{
    public int Position { get; set; }
    public required string Kind { get; set; }
    public required string Id { get; set; }
    public required string DisplayName { get; set; }
    public int Credits { get; set; }
    public Assessment AssessmentType { get; set; }
    public DayOfWeek SlotDay { get; set; }
    public TimeOnly SlotStart { get; set; }
    public TimeOnly SlotEnd { get; set; }
    public string? SlotRoom { get; set; }
    public int SemesterYear { get; set; }
    public int SemesterTerm { get; set; }
    public int SemesterTargetCredits { get; set; }
    public required string PrerequisitesJson { get; set; }
    public string? Room { get; set; }
    public int? Capacity { get; set; }
    public int? DepartmentPosition { get; set; }
    public DepartmentRow? Department { get; set; }
}

public sealed class DepartmentRow
{
    public int Position { get; set; }
    public required string Name { get; set; }
    public List<CourseRow> Courses { get; } = [];
}

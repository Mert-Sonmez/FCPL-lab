using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Capstone.Core;
using Capstone.Core.ViewModels;

namespace Capstone.Ui;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            string filePath = "curriculum.json";
            var store = Task.Run(() => CourseStorage.LoadAsync(filePath)).GetAwaiter().GetResult();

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
                store.Add(new MandatoryCourse
                {
                    Id = "MATH101",
                    DisplayName = "Calculus",
                    Credits = 5,
                    AssessmentType = Assessment.Exam,
                    Slot = new TimeSlot(DayOfWeek.Monday, new TimeOnly(10, 0), new TimeOnly(12, 0), "A102"),
                    Semester = new Semester(1, 1),
                    Room = "A102"
                });
                store.Add(new MandatoryCourse
                {
                    Id = "CS201",
                    DisplayName = "Data Structures",
                    Credits = 6,
                    AssessmentType = Assessment.Exam,
                    Slot = new TimeSlot(DayOfWeek.Wednesday, new TimeOnly(10, 0), new TimeOnly(12, 0), "B204"),
                    Semester = new Semester(2, 1),
                    Prerequisites = new List<string> { "CS101" },
                    Room = "B204"
                });
                store.Add(new ElectiveCourse
                {
                    Id = "CS305",
                    DisplayName = "AI Fundamentals",
                    Credits = 4,
                    AssessmentType = Assessment.Project,
                    Slot = new TimeSlot(DayOfWeek.Wednesday, new TimeOnly(11, 0), new TimeOnly(13, 0), null),
                    Semester = new Semester(3, 1),
                    Prerequisites = new List<string> { "CS201" },
                    Capacity = 40
                });
                store.Add(new ElectiveCourse
                {
                    Id = "CS310",
                    DisplayName = "Web Engineering",
                    Credits = 4,
                    AssessmentType = Assessment.Colloquium,
                    Slot = new TimeSlot(DayOfWeek.Friday, new TimeOnly(14, 0), new TimeOnly(16, 0), "C301"),
                    Semester = new Semester(3, 1),
                    Prerequisites = new List<string> { "CS101" },
                    Capacity = 35
                });
            }

            desktop.MainWindow = new MainWindow
            {
                DataContext = new CatalogueViewModel(store, filePath)
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}

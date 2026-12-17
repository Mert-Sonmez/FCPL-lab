using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SharpQuest.Contracts;

namespace Capstone.Core.Data;
//kaydet ve oku kurs ve department kullanarak migration
public sealed class CourseDatabase : IItemDatabase
{
    private static readonly byte[] SqliteHeader = Encoding.ASCII.GetBytes("SQLite format 3\0");
    private readonly DbContextOptions<CapstoneDb> _options;
    private CourseDatabase(DbContextOptions<CapstoneDb> options)
    {
        _options = options;
    }
    public static CourseDatabase Open(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        string fullPath = Path.GetFullPath(path);
        string? directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        if (File.Exists(fullPath))
        {
            var info = new FileInfo(fullPath);
            if (info.Length > 0)
            {
                if (info.Length < SqliteHeader.Length)
                {
                    throw new InvalidDataException("The file is not a valid SQLite database.");
                }

                byte[] header = new byte[SqliteHeader.Length];
                using (var stream = File.OpenRead(fullPath))
                {
                    int read = stream.Read(header, 0, header.Length);
                    if (read < SqliteHeader.Length || !header.SequenceEqual(SqliteHeader))
                    {
                        throw new InvalidDataException("The file is not a valid SQLite database.");
                    }
                }
            }
        }
    //dosya asla kalmaz kilitli
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = fullPath,
            Pooling = false,
            ForeignKeys = true
        }.ToString();

        var options = new DbContextOptionsBuilder<CapstoneDb>()
            .UseSqlite(connectionString)
            .Options;
        
        try
        {
            using var db = new CapstoneDb(options);
            db.Database.Migrate();
        }
        catch (SqliteException ex)
        {
            throw new InvalidDataException("The file is not a valid SQLite database.", ex);
        }

        return new CourseDatabase(options);
    }

    private CapstoneDb Connect() => new(_options);

    public int Count
    {
        get
        {
            using var db = Connect();
            return db.Courses.Count();
        }
    }

    public void Add(IItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (item is not Course course)
        {
            throw new ArgumentException("Item must be a Course.", nameof(item));
        }

        if (string.IsNullOrWhiteSpace(course.Id))
        {
            throw new ArgumentException("Course Id cannot be blank.", nameof(item));
        }

        using var db = Connect();
        if (db.Courses.Any(r => r.Id == course.Id))
        {
            throw new ArgumentException($"A course with id '{course.Id}' already exists.", nameof(item));
        }

        db.Courses.Add(ToRow(course));
        db.SaveChanges();
    }

    public bool Remove(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return false;
        }

        using var db = Connect();
        var row = db.Courses.FirstOrDefault(r => r.Id == id);
        if (row is null)
        {
            return false;
        }

        db.Courses.Remove(row);
        db.SaveChanges();
        return true;
    }

    public IItem? FindById(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return null;
        }

        using var db = Connect();
        var row = db.Courses.AsNoTracking().FirstOrDefault(r => r.Id == id);
        return row is null ? null : FromRow(row);
    }

    public IReadOnlyList<IItem> All()
    {
        using var db = Connect();
        return db.Courses
            .AsNoTracking()
            .OrderBy(r => r.Position)
            .ToList()
            .Select(FromRow)
            .ToList();
    }

    public IReadOnlyList<string> Groups()
    {
        using var db = Connect();
        return db.Departments
            .AsNoTracking()
            .OrderBy(d => d.Position)
            .Select(d => d.Name)
            .ToList();
    }

    public void AddGroup(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Group name cannot be blank.", nameof(name));
        }

        using var db = Connect();
        if (db.Departments.Any(d => d.Name == name))
        {
            throw new ArgumentException($"Group '{name}' already exists.", nameof(name));
        }

        db.Departments.Add(new DepartmentRow { Name = name });
        db.SaveChanges();
    }

    public bool RemoveGroup(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        using var db = Connect();
        var dept = db.Departments.FirstOrDefault(d => d.Name == name);
        if (dept is null)
        {
            return false;
        }

        db.Departments.Remove(dept);
        db.SaveChanges();
        return true;
    }

    public void Assign(string itemId, string group)
    {
        if (string.IsNullOrWhiteSpace(itemId))
        {
            throw new ArgumentException("Item Id cannot be blank.", nameof(itemId));
        }

        if (string.IsNullOrWhiteSpace(group))
        {
            throw new ArgumentException("Group name cannot be blank.", nameof(group));
        }

        using var db = Connect();
        var course = db.Courses.FirstOrDefault(r => r.Id == itemId)
            ?? throw new ArgumentException($"No course with id '{itemId}'.", nameof(itemId));
        var dept = db.Departments.FirstOrDefault(d => d.Name == group)
            ?? throw new ArgumentException($"No group named '{group}'.", nameof(group));

        course.Department = dept;
        db.SaveChanges();
    }

    public string? GroupOf(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
        {
            return null;
        }

        using var db = Connect();
        return db.Courses
            .AsNoTracking()
            .Where(r => r.Id == itemId)
            .Select(r => r.Department != null ? r.Department.Name : null)
            .FirstOrDefault();
    }

    public IReadOnlyList<IItem> ItemsIn(string group)
    {
        if (string.IsNullOrWhiteSpace(group))
        {
            return Array.Empty<IItem>();
        }

        using var db = Connect();
        return db.Courses
            .AsNoTracking()
            .Where(r => r.Department != null && r.Department.Name == group)
            .OrderBy(r => r.Position)
            .ToList()
            .Select(FromRow)
            .ToList();
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
    }

    private static CourseRow ToRow(Course c)
    {
        return new CourseRow
        {
            Kind = c is MandatoryCourse ? nameof(MandatoryCourse) : nameof(ElectiveCourse),
            Id = c.Id,
            DisplayName = c.DisplayName,
            Credits = c.Credits,
            AssessmentType = c.AssessmentType,
            SlotDay = c.Slot.Day,
            SlotStart = c.Slot.Start,
            SlotEnd = c.Slot.End,
            SlotRoom = c.Slot.Room,
            SemesterYear = c.Semester.Year,
            SemesterTerm = c.Semester.Term,
            SemesterTargetCredits = c.Semester.TargetCredits,
            PrerequisitesJson = JsonSerializer.Serialize(c.Prerequisites),
            Room = c is MandatoryCourse m ? m.Room : null,
            Capacity = c is ElectiveCourse e ? e.Capacity : null
        };
    }

    private static IItem FromRow(CourseRow row)
    {
        var slot = new TimeSlot(row.SlotDay, row.SlotStart, row.SlotEnd, row.SlotRoom);
        var semester = new Semester(row.SemesterYear, row.SemesterTerm, row.SemesterTargetCredits);
        var prereqs = JsonSerializer.Deserialize<List<string>>(row.PrerequisitesJson) ?? new List<string>();

        if (row.Kind == nameof(MandatoryCourse))
        {
            return new MandatoryCourse
            {
                Id = row.Id,
                DisplayName = row.DisplayName,
                Credits = row.Credits,
                AssessmentType = row.AssessmentType,
                Slot = slot,
                Semester = semester,
                Prerequisites = prereqs,
                Room = row.Room ?? "301CP"
            };
        }

        return new ElectiveCourse
        {
            Id = row.Id,
            DisplayName = row.DisplayName,
            Credits = row.Credits,
            AssessmentType = row.AssessmentType,
            Slot = slot,
            Semester = semester,
            Prerequisites = prereqs,
            Capacity = row.Capacity ?? 30
        };
    }
}

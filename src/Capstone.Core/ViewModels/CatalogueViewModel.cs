using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using SharpQuest.Contracts;

namespace Capstone.Core.ViewModels;

public sealed class CatalogueViewModel : ICatalogueViewModel
{
    private readonly CourseStore _store;
    private readonly string _filePath;
    private readonly ObservableCollection<IItem> _shown = new();
    private string _filter = "";
    private string _selectedSemester = "All";
    private IItem? _selected;
    private string _newId = "";
    private string _newName = "";
    private string _newCredits = "5";
    private string _newKind = "Mandatory";
    private string _newSemester = "Y1 T1";
    private string _newPrereqs = "";
    private string _statusMessage = "Ready";

    private bool _isEditing;
    private string _editName = "";
    private string _editCredits = "";
    private string _editAssessment = "";
    private string _editSemester = "Y1 T1";
    private string _editDay = "Monday";
    private string _editStart = "10:00";
    private string _editEnd = "12:00";
    private string _editRoom = "";
    private string _editPrereqs = "";

    private readonly RelayCommand _addCommand;
    private readonly RelayCommand _removeCommand;
    private readonly RelayCommand _addFormCommand;
    private readonly RelayCommand _editCommand;
    private readonly RelayCommand _saveEditCommand;
    private readonly RelayCommand _cancelEditCommand;
    private readonly AsyncRelayCommand _saveCommand;

    public event PropertyChangedEventHandler? PropertyChanged;

    public CatalogueViewModel(IItemStore store, string filePath = "curriculum.json")
    {
        ArgumentNullException.ThrowIfNull(store);
        _store = (CourseStore)store;
        _filePath = filePath;

        _addCommand = new RelayCommand(p =>
        {
            if (p is IItem item)
            {
                _store.Add(item);
            }
        });

        _removeCommand = new RelayCommand(
            _ => RemoveSelected(),
            _ => _selected is not null);

        _addFormCommand = new RelayCommand(
            _ => AddFromForm(),
            _ => !string.IsNullOrWhiteSpace(_newId) && !string.IsNullOrWhiteSpace(_newName));

        _editCommand = new RelayCommand(
            _ => BeginEdit(),
            _ => _selected is Course && !_isEditing);

        _saveEditCommand = new RelayCommand(
            _ => ApplyEdit(),
            _ => _isEditing && !string.IsNullOrWhiteSpace(_editName));

        _cancelEditCommand = new RelayCommand(
            _ =>
            {
                IsEditing = false;
                StatusMessage = "Edit cancelled.";
            },
            _ => _isEditing);

        _saveCommand = new AsyncRelayCommand(
            SaveAsync,
            ex => StatusMessage = $"Save failed: {ex.Message}");

        _store.ItemAdded += OnItemAdded;
        Refill();
    }

    public IEnumerable<IItem> Items => _shown;

    public int Count => _shown.Count;

    public int TotalCount => _store.Count;

    public string TotalCreditsText => $"{_store.GetTotalCredits()} ECTS";

    public string ClashesText
    {
        get
        {
            var all = _store.All().OfType<Course>().ToList();
            var clashes = new List<string>();
            for (int i = 0; i < all.Count; i++)
            {
                for (int j = i + 1; j < all.Count; j++)
                {
                    if (all[i].Slot.Overlaps(all[j].Slot))
                    {
                        clashes.Add($"{all[i].Id} ↔ {all[j].Id} ({all[i].Slot.Day})");
                    }
                }
            }
            return clashes.Count == 0 ? "No clashes" : string.Join(", ", clashes);
        }
    }

    public IReadOnlyList<string> SemesterOptions { get; } = new[]
    {
        "All", "Y1 T1", "Y1 T2", "Y2 T1", "Y2 T2", "Y3 T1", "Y3 T2"
    };

    public IReadOnlyList<string> KindOptions { get; } = new[]
    {
        "Mandatory", "Elective"
    };

    public IReadOnlyList<string> FormSemesterOptions { get; } = new[]
    {
        "Y1 T1", "Y1 T2", "Y2 T1", "Y2 T2", "Y3 T1", "Y3 T2"
    };

    public IReadOnlyList<string> DayOptions { get; } = Enum.GetNames<DayOfWeek>();

    public IReadOnlyList<string> AssessmentOptions { get; } = Enum.GetNames<Assessment>();

    public string Filter
    {
        get => _filter;
        set
        {
            var wanted = value ?? "";
            if (wanted == _filter) return;
            _filter = wanted;
            Announce();
            Refill();
        }
    }

    public string SelectedSemester
    {
        get => _selectedSemester;
        set
        {
            var wanted = string.IsNullOrWhiteSpace(value) ? "All" : value;
            if (wanted == _selectedSemester) return;
            _selectedSemester = wanted;
            Announce();
            Refill();
        }
    }

    public IItem? Selected
    {
        get => _selected;
        set
        {
            if (ReferenceEquals(value, _selected)) return;
            _selected = value;
            if (_isEditing)
            {
                IsEditing = false;
            }
            Announce();
            Announce(nameof(Details));
            _removeCommand.RaiseCanExecuteChanged();
            _editCommand.RaiseCanExecuteChanged();
        }
    }

    public bool IsEditing
    {
        get => _isEditing;
        private set
        {
            if (value == _isEditing) return;
            _isEditing = value;
            Announce();
            Announce(nameof(IsViewing));
            _editCommand.RaiseCanExecuteChanged();
            _saveEditCommand.RaiseCanExecuteChanged();
            _cancelEditCommand.RaiseCanExecuteChanged();
        }
    }

    public bool IsViewing => !_isEditing;

    public string Details
    {
        get
        {
            if (_selected is null) return "Select a course from the list on the left to inspect credits, schedule, room, and prerequisites.";

            if (_selected is Course c)
            {
                string kind = c is MandatoryCourse ? "Mandatory" : "Elective";
                string room = c.Slot.Room ?? "TBA";
                string prereqs = c.Prerequisites.Count == 0 ? "None" : string.Join(", ", c.Prerequisites);
                string extra = c is MandatoryCourse m
                    ? $"Room: {m.Room}"
                    : $"Capacity: {((ElectiveCourse)c).Capacity}";

                return $"{c.Id} — {c.DisplayName}\n\n" +
                       $"Kind:          {kind} ({extra})\n" +
                       $"Credits:       {c.Credits} ECTS\n" +
                       $"Assessment:    {c.AssessmentType}\n" +
                       $"Semester:      Year {c.Semester.Year}, Term {c.Semester.Term}\n" +
                       $"Schedule:      {c.Slot.Day} {c.Slot.Start:HH:mm} - {c.Slot.End:HH:mm} (Room: {room})\n" +
                       $"Prerequisites: {prereqs}";
            }

            return $"{_selected.Id} — {_selected.DisplayName}";
        }
    }

    public string EditName
    {
        get => _editName;
        set
        {
            var wanted = value ?? "";
            if (wanted == _editName) return;
            _editName = wanted;
            Announce();
            _saveEditCommand.RaiseCanExecuteChanged();
        }
    }

    public string EditCredits
    {
        get => _editCredits;
        set
        {
            var wanted = value ?? "";
            if (wanted == _editCredits) return;
            _editCredits = wanted;
            Announce();
        }
    }

    public string EditAssessment
    {
        get => _editAssessment;
        set
        {
            var wanted = value ?? "";
            if (wanted == _editAssessment) return;
            _editAssessment = wanted;
            Announce();
        }
    }

    public string EditSemester
    {
        get => _editSemester;
        set
        {
            var wanted = string.IsNullOrWhiteSpace(value) ? "Y1 T1" : value;
            if (wanted == _editSemester) return;
            _editSemester = wanted;
            Announce();
        }
    }

    public string EditDay
    {
        get => _editDay;
        set
        {
            var wanted = string.IsNullOrWhiteSpace(value) ? "Monday" : value;
            if (wanted == _editDay) return;
            _editDay = wanted;
            Announce();
        }
    }

    public string EditStart
    {
        get => _editStart;
        set
        {
            var wanted = value ?? "";
            if (wanted == _editStart) return;
            _editStart = wanted;
            Announce();
        }
    }

    public string EditEnd
    {
        get => _editEnd;
        set
        {
            var wanted = value ?? "";
            if (wanted == _editEnd) return;
            _editEnd = wanted;
            Announce();
        }
    }

    public string EditRoom
    {
        get => _editRoom;
        set
        {
            var wanted = value ?? "";
            if (wanted == _editRoom) return;
            _editRoom = wanted;
            Announce();
        }
    }

    public string EditPrereqs
    {
        get => _editPrereqs;
        set
        {
            var wanted = value ?? "";
            if (wanted == _editPrereqs) return;
            _editPrereqs = wanted;
            Announce();
        }
    }

    public string NewId
    {
        get => _newId;
        set
        {
            var wanted = value ?? "";
            if (wanted == _newId) return;
            _newId = wanted;
            Announce();
            _addFormCommand.RaiseCanExecuteChanged();
        }
    }

    public string NewName
    {
        get => _newName;
        set
        {
            var wanted = value ?? "";
            if (wanted == _newName) return;
            _newName = wanted;
            Announce();
            _addFormCommand.RaiseCanExecuteChanged();
        }
    }

    public string NewCredits
    {
        get => _newCredits;
        set
        {
            var wanted = value ?? "";
            if (wanted == _newCredits) return;
            _newCredits = wanted;
            Announce();
        }
    }

    public string NewKind
    {
        get => _newKind;
        set
        {
            var wanted = string.IsNullOrWhiteSpace(value) ? "Mandatory" : value;
            if (wanted == _newKind) return;
            _newKind = wanted;
            Announce();
        }
    }

    public string NewSemester
    {
        get => _newSemester;
        set
        {
            var wanted = string.IsNullOrWhiteSpace(value) ? "Y1 T1" : value;
            if (wanted == _newSemester) return;
            _newSemester = wanted;
            Announce();
        }
    }

    public string NewPrereqs
    {
        get => _newPrereqs;
        set
        {
            var wanted = value ?? "";
            if (wanted == _newPrereqs) return;
            _newPrereqs = wanted;
            Announce();
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (value == _statusMessage) return;
            _statusMessage = value;
            Announce();
        }
    }

    public ICommand AddCommand => _addCommand;

    public ICommand RemoveCommand => _removeCommand;

    public ICommand AddFormCommand => _addFormCommand;

    public ICommand EditCommand => _editCommand;

    public ICommand SaveEditCommand => _saveEditCommand;

    public ICommand CancelEditCommand => _cancelEditCommand;

    public ICommand SaveCommand => _saveCommand;

    private void BeginEdit()
    {
        if (_selected is not Course c) return;

        EditName = c.DisplayName;
        EditCredits = c.Credits.ToString();
        EditAssessment = c.AssessmentType.ToString();
        EditSemester = $"Y{c.Semester.Year} T{c.Semester.Term}";
        EditDay = c.Slot.Day.ToString();
        EditStart = c.Slot.Start.ToString("HH:mm");
        EditEnd = c.Slot.End.ToString("HH:mm");
        EditRoom = c.Slot.Room ?? "";
        EditPrereqs = string.Join(", ", c.Prerequisites);
        IsEditing = true;
    }

    private void ApplyEdit()
    {
        if (_selected is not Course old) return;

        string name = _editName.Trim();
        if (string.IsNullOrWhiteSpace(name)) return;

        if (!int.TryParse(_editCredits, out int credits) || credits <= 0)
        {
            StatusMessage = "Credits must be a positive number.";
            return;
        }

        if (!TimeOnly.TryParse(_editStart, out var start) || !TimeOnly.TryParse(_editEnd, out var end))
        {
            StatusMessage = "Use HH:mm format for Start and End time (e.g. 10:00).";
            return;
        }

        if (end <= start)
        {
            StatusMessage = "End time must be after start time.";
            return;
        }

        var day = Enum.TryParse<DayOfWeek>(_editDay, out var parsedDay) ? parsedDay : old.Slot.Day;
        var assessment = Enum.TryParse<Assessment>(_editAssessment, out var parsedAssessment) ? parsedAssessment : old.AssessmentType;
        var semParts = _editSemester.Split(' ');
        int year = semParts.Length > 0 && semParts[0].Length > 1 && int.TryParse(semParts[0][1..], out int y) ? y : old.Semester.Year;
        int term = semParts.Length > 1 && semParts[1].Length > 1 && int.TryParse(semParts[1][1..], out int t) ? t : old.Semester.Term;
        string? room = string.IsNullOrWhiteSpace(_editRoom) ? null : _editRoom.Trim();
        var prereqs = _editPrereqs
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

        Course updated = old is ElectiveCourse elective
            ? new ElectiveCourse
            {
                Id = old.Id,
                DisplayName = name,
                Credits = credits,
                AssessmentType = assessment,
                Slot = new TimeSlot(day, start, end, room),
                Semester = new Semester(year, term),
                Prerequisites = prereqs,
                Capacity = elective.Capacity
            }
            : new MandatoryCourse
            {
                Id = old.Id,
                DisplayName = name,
                Credits = credits,
                AssessmentType = assessment,
                Slot = new TimeSlot(day, start, end, room),
                Semester = new Semester(year, term),
                Prerequisites = prereqs,
                Room = room ?? "TBA"
            };

        _store.Remove(old.Id);
        _shown.Remove(old);
        _store.Add(updated);
        IsEditing = false;
        Selected = updated;
        Announce(nameof(Count));
        AnnounceStats();
        StatusMessage = $"Updated {updated.Id}. Click Save Changes to persist.";
    }

    private void OnItemAdded(IItem item)
    {
        if (Matches(item))
        {
            _shown.Add(item);
            Announce(nameof(Count));
        }
        AnnounceStats();
    }

    private void RemoveSelected()
    {
        if (_selected is null) return;

        var target = _selected;
        if (_store.Remove(target.Id))
        {
            _shown.Remove(target);
            Selected = null;
            Announce(nameof(Count));
            AnnounceStats();
            StatusMessage = $"Removed {target.Id}. Click Save to write to disk.";
        }
    }

    private void AddFromForm()
    {
        string id = _newId.Trim();
        string name = _newName.Trim();
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name)) return;

        int credits = int.TryParse(_newCredits, out int parsed) && parsed > 0 ? parsed : 4;
        var prereqs = _newPrereqs
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

        var semParts = _newSemester.Split(' ');
        int year = semParts.Length > 0 && semParts[0].Length > 1 && int.TryParse(semParts[0][1..], out int y) ? y : 1;
        int term = semParts.Length > 1 && semParts[1].Length > 1 && int.TryParse(semParts[1][1..], out int t) ? t : 1;

        Course course = _newKind == "Elective"
            ? new ElectiveCourse
            {
                Id = id,
                DisplayName = name,
                Credits = credits,
                AssessmentType = Assessment.Project,
                Slot = new TimeSlot(DayOfWeek.Thursday, new TimeOnly(12, 0), new TimeOnly(14, 0), null),
                Semester = new Semester(year, term),
                Prerequisites = prereqs,
                Capacity = 30
            }
            : new MandatoryCourse
            {
                Id = id,
                DisplayName = name,
                Credits = credits,
                AssessmentType = Assessment.Exam,
                Slot = new TimeSlot(DayOfWeek.Tuesday, new TimeOnly(10, 0), new TimeOnly(12, 0), "A202"),
                Semester = new Semester(year, term),
                Prerequisites = prereqs,
                Room = "A202"
            };

        try
        {
            _addCommand.Execute(course);
            NewId = "";
            NewName = "";
            NewPrereqs = "";
            StatusMessage = $"Added {course.Id}. Click Save to persist.";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }

    private async Task SaveAsync()
    {
        await CourseStorage.SaveAsync(_store, _filePath);
        StatusMessage = $"Saved {_store.Count} courses to {_filePath}.";
    }

    private void Refill()
    {
        _shown.Clear();
        foreach (var item in _store.All())
        {
            if (Matches(item))
            {
                _shown.Add(item);
            }
        }
        Announce(nameof(Count));
    }

    private void AnnounceStats()
    {
        Announce(nameof(TotalCount));
        Announce(nameof(TotalCreditsText));
        Announce(nameof(ClashesText));
    }

    private bool Matches(IItem item)
    {
        bool textMatches = string.IsNullOrWhiteSpace(_filter)
            || item.DisplayName.Contains(_filter, StringComparison.OrdinalIgnoreCase);

        if (!textMatches) return false;
        if (_selectedSemester == "All") return true;

        return item is Course c && $"Y{c.Semester.Year} T{c.Semester.Term}" == _selectedSemester;
    }

    private void Announce([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

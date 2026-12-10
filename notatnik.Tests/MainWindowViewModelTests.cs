using System;
using System.Collections.Generic;
using System.IO;
using notatnik.Models;
using notatnik.Services;
using notatnik.ViewModels;

namespace notatnik.Tests;

public sealed class MainWindowViewModelTests : IDisposable
{
    private readonly string _tempDirectory;
    private readonly NoteStorage _storage;

    public MainWindowViewModelTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), $"notatnik-vm-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDirectory);
        _storage = new NoteStorage(Path.Combine(_tempDirectory, "notes.json"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }

    [Fact]
    public void SaveNoteCommand_DisabledWhenTitleIsEmptyOrWhitespace()
    {
        var vm = new MainWindowViewModel(_storage);

        Assert.False(vm.SaveNoteCommand.CanExecute(null));

        vm.Title = "   ";
        Assert.False(vm.SaveNoteCommand.CanExecute(null));

        vm.Title = "Zakupy";
        Assert.True(vm.SaveNoteCommand.CanExecute(null));
    }

    [Fact]
    public void SaveNote_CreatesNewNoteAndSelectsIt()
    {
        var vm = new MainWindowViewModel(_storage);
        vm.Title = "Lista zadań";
        vm.Content = "Kupić mleko";

        vm.SaveNoteCommand.Execute(null);

        var saved = Assert.Single(vm.Notes);
        Assert.Equal("Lista zadań", saved.Title);
        Assert.Equal("Kupić mleko", saved.Content);
        Assert.Same(saved, vm.SelectedNote);
        Assert.True(vm.DeleteNoteCommand.CanExecute(null));

        var loaded = _storage.LoadNotes();
        Assert.Single(loaded.Notes);
    }

    [Fact]
    public void SaveNote_UpdatesExistingNoteAndMovesItToTop()
    {
        var older = new Note
        {
            Id = Guid.NewGuid(),
            Title = "Starsza",
            Content = "Stara treść",
            UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1)
        };
        var newer = new Note
        {
            Id = Guid.NewGuid(),
            Title = "Nowsza",
            Content = "Nowsza treść",
            UpdatedAt = DateTimeOffset.UtcNow
        };
        _storage.SaveNotes([older, newer]);

        var vm = new MainWindowViewModel(_storage);
        vm.SelectedNote = vm.Notes[1];
        Assert.Equal("Starsza", vm.Title);

        vm.Title = "Starsza po edycji";
        vm.Content = "Nowa treść";
        vm.SaveNoteCommand.Execute(null);

        Assert.Equal(2, vm.Notes.Count);
        Assert.Equal(older.Id, vm.Notes[0].Id);
        Assert.Equal("Starsza po edycji", vm.Notes[0].Title);
        Assert.Same(vm.Notes[0], vm.SelectedNote);
    }

    [Fact]
    public void NewNote_ClearsSelectionAndEditorFields()
    {
        var vm = new MainWindowViewModel(_storage)
        {
            Title = "Notatka",
            Content = "Treść"
        };
        vm.SaveNoteCommand.Execute(null);

        vm.NewNoteCommand.Execute(null);

        Assert.Null(vm.SelectedNote);
        Assert.Equal(string.Empty, vm.Title);
        Assert.Equal(string.Empty, vm.Content);
        Assert.False(vm.DeleteNoteCommand.CanExecute(null));
    }

    [Fact]
    public void DeleteNote_RemovesSelectedNoteAndPersists()
    {
        var vm = new MainWindowViewModel(_storage)
        {
            Title = "Do usunięcia",
            Content = "Treść"
        };
        vm.SaveNoteCommand.Execute(null);

        vm.DeleteNoteCommand.Execute(null);

        Assert.Empty(vm.Notes);
        Assert.Null(vm.SelectedNote);
        Assert.Equal(string.Empty, vm.Title);
        Assert.Empty(_storage.LoadNotes().Notes);
    }

    [Fact]
    public void SaveNote_WhenStorageThrows_DoesNotMutateNotesList()
    {
        var failingStorage = new FailingSaveNoteStorage();
        var vm = new MainWindowViewModel(failingStorage)
        {
            Title = "Nie zapisze się",
            Content = "Treść"
        };

        vm.SaveNoteCommand.Execute(null);

        Assert.Empty(vm.Notes);
        Assert.Null(vm.SelectedNote);
        Assert.StartsWith("Błąd zapisu:", vm.StatusMessage);
    }

    [Fact]
    public void DeleteNote_WhenStorageThrows_KeepsNoteInList()
    {
        var existing = new Note { Title = "Zostaje", Content = "Treść" };
        var failingStorage = new FailingSaveNoteStorage(existing);
        var vm = new MainWindowViewModel(failingStorage);
        vm.SelectedNote = vm.Notes[0];

        vm.DeleteNoteCommand.Execute(null);

        var remaining = Assert.Single(vm.Notes);
        Assert.Equal("Zostaje", remaining.Title);
        Assert.Same(remaining, vm.SelectedNote);
        Assert.StartsWith("Błąd usuwania:", vm.StatusMessage);
    }

    private sealed class FailingSaveNoteStorage(params Note[] initialNotes) : INoteStorage
    {
        public string FilePath => "fake-notes.json";

        public NoteLoadResult LoadNotes() => new(initialNotes, null);

        public void SaveNotes(IEnumerable<Note> notes) =>
            throw new IOException("Plik jest zablokowany.");
    }
}

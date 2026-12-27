// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Input;

namespace WpfLinks.Demo;

public sealed class EditHistory : ICommand, INotifyPropertyChanged
{
    private readonly ObservableCollection<Link> links;
    private readonly Action<Link?> select;
    private readonly Stack<LinkEdit> undo = new();
    private readonly Stack<LinkEdit> redo = new();
    private bool locked;
    private bool applying;
    private bool expectedChange;
    private bool invalidated;
    private string? lastAction;

    public EditHistory(ObservableCollection<Link> links, Action<Link?> select)
    {
        this.links = links;
        this.select = select;
        links.CollectionChanged += CollectionChanged;
    }

    public event EventHandler? CanExecuteChanged;
    public event PropertyChangedEventHandler? PropertyChanged;

    public bool IsLocked
    {
        get => locked;
        set
        {
            if (locked == value)
                return;
            locked = value;
            PropertyChanged?.Invoke(this, new(nameof(IsLocked)));
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
            NotifyHistory();
        }
    }

    public bool CanUndo => !locked && undo.Count > 0;
    public bool CanRedo => !locked && redo.Count > 0;
    public string Summary => $"{lastAction ?? "No edits yet"}  ·  Undo {undo.Count}  ·  Redo {redo.Count}";

    public bool CanExecute(object? parameter) => !locked && !applying && parameter is LinkEdit;

    public void Execute(object? parameter)
    {
        if (parameter is not LinkEdit edit || !CanExecute(edit) || !Apply(() => edit.ApplyTo(links)))
            return;

        redo.Clear();
        undo.Push(edit);
        Finish(edit, edit.Proposed);
    }

    public void Undo()
    {
        if (!CanUndo || applying)
            return;
        var edit = undo.Peek();
        if (!Apply(() => Restore(edit.Index, edit.Proposed, edit.Original)))
            return;
        undo.Pop();
        redo.Push(edit);
        Finish(edit, edit.Original, "Undo · ");
    }

    public void Redo()
    {
        if (!CanRedo || applying)
            return;
        var edit = redo.Peek();
        if (!Apply(() => Restore(edit.Index, edit.Original, edit.Proposed)))
            return;
        redo.Pop();
        undo.Push(edit);
        Finish(edit, edit.Proposed, "Redo · ");
    }

    private bool Restore(int index, Link? current, Link? replacement)
    {
        if (current == null)
            links.Insert(index, replacement!);
        else if (index >= links.Count || !ReferenceEquals(links[index], current))
        {
            Clear();
            return false;
        }
        else if (replacement == null)
            links.RemoveAt(index);
        else
            links[index] = replacement;
        return true;
    }

    private bool Apply(Func<bool> change)
    {
        applying = expectedChange = true;
        invalidated = false;
        try
        {
            return change() && !expectedChange && !invalidated;
        }
        catch
        {
            Clear();
            throw;
        }
        finally
        {
            applying = expectedChange = false;
        }
    }

    private void CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // A command changes one item. Any extra notification invalidates stored indices.
        if (expectedChange)
            expectedChange = false;
        else
            Clear();
    }

    public void Clear()
    {
        invalidated = applying;
        if (undo.Count == 0 && redo.Count == 0)
            return;
        undo.Clear();
        redo.Clear();
        lastAction = null;
        NotifyHistory();
    }

    private void Finish(LinkEdit edit, Link? selection, string prefix = "")
    {
        var link = edit.Proposed ?? edit.Original!;
        var action = edit.Kind switch
        {
            LinkEditKind.Delete => "Delete",
            LinkEditKind.Reconnect => "Reconnect",
            _ when edit.Original != null => "Replace",
            _ => "Add"
        };
        lastAction = $"{prefix}{action} {link.Source} → {link.Target}";
        select(selection);
        NotifyHistory();
    }

    private void NotifyHistory()
    {
        PropertyChanged?.Invoke(this, new(nameof(CanUndo)));
        PropertyChanged?.Invoke(this, new(nameof(CanRedo)));
        PropertyChanged?.Invoke(this, new(nameof(Summary)));
    }
}

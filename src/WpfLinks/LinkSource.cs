// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace WpfLinks;

internal interface ILinkSource
{
    bool CanWrite { get; }
}

/// <summary>Projects application records into a connection collection. Dispose the adapter with its owner.</summary>
/// <remarks>Change the source on the host dispatcher. A repeated record instance has one
/// subscription and one projected link per occurrence. Use a command for asynchronous edits.</remarks>
public sealed class LinkSource<T> : ObservableCollection<Link>, IDisposable, ILinkSource where T : class
{
    private sealed class Identity : IEqualityComparer<T>
    {
        public bool Equals(T? a, T? b) => ReferenceEquals(a, b);
        public int GetHashCode(T item) => RuntimeHelpers.GetHashCode(item);
    }

    private readonly Dictionary<T, int> observed = new(new Identity());
    private Dictionary<T, List<int>>? positions;
    private readonly Func<T, Link> project;
    private readonly Func<Link, T?, T>? convert;
    private ObservableCollection<T>? source;
    private Link? proposal;
    private T? converted;

    /// <summary>Creates a live projection. The optional writer returns a new record for an insert or replacement.</summary>
    /// <param name="records">The observable collection owned by the application.</param>
    /// <param name="selector">A pure mapping from a record to its endpoint IDs, ports, ID and style.</param>
    /// <param name="writer">Maps a link and the previous record (null for inserts) back to a record.
    /// The record must project to the same link. Without this delegate the projection is read-only.</param>
    public LinkSource(ObservableCollection<T> records, Func<T, Link> selector, Func<Link, T?, T>? writer = null)
    {
        project = selector ?? throw new ArgumentNullException(nameof(selector));
        convert = writer;
        ReplaceSource(records);
    }

    /// <summary>Gets the underlying records. Mutating this collection updates the projection.</summary>
    public ObservableCollection<T> Records => source ?? throw new ObjectDisposedException(nameof(LinkSource<T>));

    /// <summary>Gets whether edits can be sent directly to the underlying collection.</summary>
    public bool CanWrite => convert != null && source != null;

    /// <summary>Detaches all old publishers, switches data sets and raises one Reset.</summary>
    public void ReplaceSource(ObservableCollection<T> records)
    {
        if (records == null)
            throw new ArgumentNullException(nameof(records));
        if (disposed)
            throw new ObjectDisposedException(nameof(LinkSource<T>));
        if (ReferenceEquals(records, source))
            return;
        CheckReentrancy();
        var snapshot = records.Select(Read).ToArray();
        Detach();
        source = records;
        source.CollectionChanged += Changed;
        Reset(snapshot);
    }

    private Link Read(T item)
    {
        if (item == null)
            throw new ArgumentException("A source record cannot be null.");
        var mapped = project(item) ?? throw new InvalidOperationException("The selector returned no link.");
        // Give repeated occurrences distinct identities even if the selector caches values.
        return mapped with { };
    }

    private void Observe(T item)
    {
        if (item is not INotifyPropertyChanged publisher)
            return;
        if (observed.TryGetValue(item, out var count))
            observed[item] = count + 1;
        else
        {
            observed.Add(item, 1);
            publisher.PropertyChanged += RecordChanged;
        }
    }

    private void Forget(T item)
    {
        if (!observed.TryGetValue(item, out int count))
            return;
        if (count > 1)
            observed[item] = count - 1;
        else
        {
            observed.Remove(item);
            ((INotifyPropertyChanged)item).PropertyChanged -= RecordChanged;
        }
    }

    private readonly Queue<T> pending = new();
    private int notifying;
    private bool draining;

    /// <inheritdoc />
    protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
    {
        notifying++;
        try { base.OnCollectionChanged(e); }
        finally { notifying--; }
        DrainChanges();
    }

    private void RecordChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (source == null || sender is not T item || !observed.ContainsKey(item))
            return;
        pending.Enqueue(item);
        DrainChanges();
    }

    private void DrainChanges()
    {
        if (draining || notifying != 0 || pending.Count == 0)
            return;
        // A collection listener can change a record during Replace. Wait for
        // every listener to finish before publishing that record's new value.
        draining = true;
        try
        {
            while (pending.Count != 0)
            {
                var item = pending.Dequeue();
                if (observed.ContainsKey(item))
                    RefreshRecord(item);
            }
        }
        finally
        {
            draining = false;
            pending.Clear();
        }
    }

    private void RefreshRecord(T item)
    {
        var mapped = Read(item);
        // A subscriber can move or remove records during a Replace notification.
        // Restart against the new positions, skipping occurrences already updated.
        while (source != null && observed.ContainsKey(item))
        {
            var index = positions ??= BuildPositions();
            foreach (int i in index[item])
            {
                if (this[i] != mapped)
                    base.SetItem(i, mapped with { });
                foreach (var queued in pending)
                    if (ReferenceEquals(queued, item))
                        return;
                if (!ReferenceEquals(index, positions))
                    break;
            }
            if (ReferenceEquals(index, positions))
                return;
        }
    }

    private Dictionary<T, List<int>> BuildPositions()
    {
        var index = new Dictionary<T, List<int>>(observed.Count, observed.Comparer);
        for (int i = 0; i < Records.Count; i++)
        {
            var record = Records[i];
            if (record is not INotifyPropertyChanged)
                continue;
            if (!index.TryGetValue(record, out var matches))
                index.Add(record, matches = []);
            matches.Add(i);
        }
        return index;
    }

    private void ClearObservers()
    {
        foreach (var item in observed.Keys)
            ((INotifyPropertyChanged)item).PropertyChanged -= RecordChanged;
        observed.Clear();
        pending.Clear();
        positions = null;
    }

    private void Reset(IEnumerable<Link> snapshot)
    {
        ClearObservers();
        Items.Clear();
        foreach (var link in snapshot)
            Items.Add(link);
        if (source != null)
            foreach (var item in source)
                Observe(item);
        OnPropertyChanged(new(nameof(Count)));
        OnPropertyChanged(new("Item[]"));
        OnCollectionChanged(new(NotifyCollectionChangedAction.Reset));
    }

    private void Changed(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (source == null || !ReferenceEquals(sender, source))
            return;
        // Rebuild only if another record changes after a structural edit.
        positions = null;
        int from = e.OldStartingIndex, to = e.NewStartingIndex;
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Move when e.OldItems?.Count == 1 && from >= 0 && to >= 0:
                base.MoveItem(from, to);
                break;
            case NotifyCollectionChangedAction.Remove when e.OldItems?.Count == 1 && from >= 0:
                Forget((T)e.OldItems[0]!);
                base.RemoveItem(from);
                break;
            case NotifyCollectionChangedAction.Add when e.NewItems?.Count == 1 && to >= 0:
            case NotifyCollectionChangedAction.Replace when e.NewItems?.Count == 1 &&
                e.OldItems?.Count == 1 && to == from && to >= 0:
                var record = source[to];
                var link = ReferenceEquals(record, converted) && proposal != null ? proposal : Read(record);
                bool replace = e.Action == NotifyCollectionChangedAction.Replace;
                if (replace)
                    Forget((T)e.OldItems![0]!);
                Observe(record);
                if (replace)
                    base.SetItem(to, link);
                else
                    base.InsertItem(to, link);
                break;
            default:
                // Custom collections can send a range change without usable indices.
                Reset(source.Select(Read).ToArray());
                break;
        }
    }

    private ObservableCollection<T> Writable()
    {
        CheckReentrancy();
        if (!CanWrite || proposal != null)
            throw new InvalidOperationException("The projection is read-only or an edit is already in progress.");
        return Records;
    }

    private void Write(int index, Link item, bool replace)
    {
        var records = Writable();
        if (item == null)
            throw new ArgumentNullException(nameof(item));
        proposal = item;
        try
        {
            converted = convert!(item, replace ? records[index] : null);
            if (converted == null || Read(converted) != item)
                throw new InvalidOperationException("The new record must project to the proposed link.");
            if (replace)
                records[index] = converted;
            else
                records.Insert(index, converted);
        }
        finally
        {
            proposal = null;
            converted = null;
        }
    }

    /// <inheritdoc />
    protected override void InsertItem(int index, Link item) => Write(index, item, false);
    /// <inheritdoc />
    protected override void SetItem(int index, Link item) => Write(index, item, true);
    /// <inheritdoc />
    protected override void RemoveItem(int index) => Writable().RemoveAt(index);
    /// <inheritdoc />
    protected override void ClearItems() => Writable().Clear();
    /// <inheritdoc />
    protected override void MoveItem(int oldIndex, int newIndex) => Writable().Move(oldIndex, newIndex);

    private bool disposed;

    private void Detach()
    {
        if (source != null)
            source.CollectionChanged -= Changed;
        source = null;
        ClearObservers();
    }

    /// <summary>Releases collection and item subscriptions and empties the projection.</summary>
    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;
        Detach();
        Reset([]);
    }
}

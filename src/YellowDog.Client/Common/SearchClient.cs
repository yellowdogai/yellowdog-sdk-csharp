using System;
using System.Collections;
using System.Collections.Generic;

using YellowDog.Client.Model;

namespace YellowDog.Client.Common;

/// <summary>
/// Wraps a slice-fetching function exposed by a search-style client method, giving callers
/// either page-by-page access (<see cref="Slice"/>), lazy iteration (<see cref="Iterate"/>
/// - via <see cref="IEnumerable{T}"/>), or the full result set in one call
/// (<see cref="ListAll"/>).
/// </summary>
public sealed class SearchClient<T> : IEnumerable<T>
{
    private readonly Func<SliceReference, Slice<T>> getNextSlice;

    internal SearchClient(Func<SliceReference, Slice<T>> getNextSlice)
    {
        this.getNextSlice = getNextSlice;
    }

    /// <summary>
    /// Retrieves a single slice of items starting from the given slice reference.
    /// </summary>
    public Slice<T> Slice(SliceReference sliceReference)
    {
        ArgumentNullException.ThrowIfNull(sliceReference);
        return getNextSlice(sliceReference);
    }

    /// <summary>
    /// Loads and returns every item by iterating over all response slices.
    /// </summary>
    public List<T> ListAll()
    {
        List<T> items = new();
        foreach (T item in this)
        {
            items.Add(item);
        }
        return items;
    }

    /// <summary>
    /// Lazily iterates over every item, loading further slices only as required.
    /// </summary>
    public IEnumerator<T> Iterate() => GetEnumerator();

    public IEnumerator<T> GetEnumerator()
    {
        SliceReference? sliceReference = new SliceReference();

        while (sliceReference != null)
        {
            Slice<T> slice = getNextSlice(sliceReference);

            if (slice.Items == null || slice.Items.Count == 0)
            {
                yield break;
            }

            foreach (T item in slice.Items)
            {
                yield return item;
            }

            sliceReference = slice.NextSliceId != null
                ? new SliceReference { SliceId = slice.NextSliceId }
                : null;
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

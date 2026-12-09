using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace Toutye.Internal
{
    internal static class Paging
    {
        /// <summary>
        /// Walks pages newest first: each next page asks for items before the last item's time and id.
        /// Stops on an empty page, on a page shorter than the caller's limit, or when the cursor does not move.
        /// </summary>
        public static async IAsyncEnumerable<T> AutoPageAsync<T>(
            int? limit,
            DateTimeOffset? firstBefore,
            string? firstBeforeId,
            Func<DateTimeOffset?, string?, CancellationToken, Task<IReadOnlyList<T>>> fetch,
            Func<T, DateTimeOffset> timeOf,
            Func<T, string> idOf,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            var before = firstBefore;
            var beforeId = firstBeforeId;
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var page = await fetch(before, beforeId, cancellationToken).ConfigureAwait(false);
                if (page.Count == 0) yield break;
                foreach (var item in page)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    yield return item;
                }
                if (limit.HasValue && page.Count < limit.Value) yield break;
                var last = page[page.Count - 1];
                var nextBefore = timeOf(last);
                var nextBeforeId = idOf(last);
                if (before.HasValue && before.Value == nextBefore && string.Equals(beforeId, nextBeforeId, StringComparison.Ordinal)) yield break;
                before = nextBefore;
                beforeId = nextBeforeId;
            }
        }
    }
}

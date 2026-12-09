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
        /// Walks pages newest first: each next page asks for items before the last item's time.
        /// Stops on an empty page or when the cursor does not move.
        /// </summary>
        public static async IAsyncEnumerable<T> AutoPageAsync<T>(
            DateTimeOffset? firstBefore,
            Func<DateTimeOffset?, CancellationToken, Task<IReadOnlyList<T>>> fetch,
            Func<T, DateTimeOffset> cursorOf,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            var before = firstBefore;
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var page = await fetch(before, cancellationToken).ConfigureAwait(false);
                if (page.Count == 0) yield break;
                foreach (var item in page)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    yield return item;
                }
                var next = cursorOf(page[page.Count - 1]);
                if (before.HasValue && before.Value == next) yield break;
                before = next;
            }
        }
    }
}

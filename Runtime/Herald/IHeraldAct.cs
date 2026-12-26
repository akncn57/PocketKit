using System.Threading;
using Cysharp.Threading.Tasks;

namespace PocketKit.Herald
{
    /// <summary>
    /// One thing that may open by itself when the player arrives (a weekly reward, a full piggy bank, a rate us
    /// reminder). The feature that owns it writes it; <see cref="HeraldQueue"/> decides when its turn comes.
    /// </summary>
    public interface IHeraldAct
    {
        /// <summary>Matches an entry in <see cref="HeraldLineup"/>, which gives the order and the rules.</summary>
        string Id { get; }

        /// <summary>
        /// True when there is something to show now. Asked again on every turn, so keep it quick: an act that needs a
        /// server should keep the last answer and return it here. Past the lineup's timeout it counts as false.
        /// </summary>
        UniTask<bool> IsReadyAsync(CancellationToken cancellation);

        /// <summary>Opens the screen and finishes when it is closed. The next act waits for it.</summary>
        UniTask ShowAsync(CancellationToken cancellation);
    }
}

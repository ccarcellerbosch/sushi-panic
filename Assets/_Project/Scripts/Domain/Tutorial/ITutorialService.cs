using SushiPanic.Domain.Save;
using SushiPanic.Domain.Services;
using SushiPanic.Domain.Catalogue;

namespace SushiPanic.Domain.Tutorial
{
    /// <summary>
    /// The tutorial's side of the rules (spec §8): it saves which chapters are done and which features are revealed,
    /// and answers what the tutorial asks about the game, such as which dishes merge or which upgrade is affordable.
    /// The chapters themselves, and when they run, belong to the game layer.
    /// </summary>
    public interface ITutorialService : IService, ISaveParticipant
    {
        bool IsChapterDone(string chapter);

        void MarkChapterDone(string chapter);

        bool IsRevealed(string feature);

        void Reveal(string feature);

        /// <summary>Two board cells whose dishes merge, the first dropped on the second. Cheap enough to ask every frame.</summary>
        bool TryGetMergePair(out int from, out int into);

        /// <summary>A table whose order the board can serve now. Cheap enough to ask every frame.</summary>
        bool TryGetServableTable(out int table);

        /// <summary>The station's cheapest upgrade, when the wallet can pay for it.</summary>
        bool TryGetAffordableUpgrade(int station, out UpgradeKind kind);

        /// <summary>The cheapest decoration still for sale (tables don't count), when the wallet can pay for it.</summary>
        bool TryGetAffordableDecoration(out int furniture);
    }
}

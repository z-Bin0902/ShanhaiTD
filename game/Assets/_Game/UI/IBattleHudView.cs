using ShanhaiTD.Presentation;

namespace ShanhaiTD.UI
{
    /// <summary>Rendering boundary; the deterministic battle layer never references this interface.</summary>
    public interface IBattleHudView
    {
        void Render(BattlePresentationSnapshot snapshot);
    }
}

using Game.Core;

namespace Game.Runtime.Saving
{
    /// <summary>Keeps the <see cref="Progress"/> in a local file.</summary>
    public sealed class ProgressStore : JsonStore<Progress>
    {
        public ProgressStore(string folder) : base(folder, "progress.json")
        {
        }

        protected override Progress CreateFresh() => new Progress();

        protected override bool IsUsable(Progress loaded) =>
            loaded.Version == Progress.CurrentVersion && loaded.NextLevel >= 0 && loaded.Results != null;
    }
}

using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using Unbroken.LaunchBox.Plugins;
using Unbroken.LaunchBox.Plugins.Services.Storage;

namespace Skyhoshi.Launchbox.AuditExport
{
    public class SkyhoshiAuditPlugin : ISystemMenuItemPlugin, IPluginFileSystemStore, IPluginDataStore
    {
        public string RootDirectory { get; } = "Data";

        public string Caption => "Duplicate Games Audit & Export";

        public System.Drawing.Image IconImage => null;

        public bool ShowInLaunchBox => true;

        public bool ShowInBigBox => false;

        public bool AllowInBigBoxWhenLocked => ShowInBigBox;

        public void OnSelected()
        {
            //var games = PluginHelper.DataManager.GetAllGames();
            //var duplicateGroups = GameSimilarityGrouper.GroupGames(games)
            //    .Where(group => group.Games.Count > 1)
            //    .ToList();
            
            var window = new DuplicateGamesWindow();
            using var process = Process.GetCurrentProcess();
            var ownerHandle = process.MainWindowHandle;
            if (ownerHandle != IntPtr.Zero)
            {
                new WindowInteropHelper(window).Owner = ownerHandle;
                window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }
            
            window.ShowDialog();
        }

        public Task<byte[]?> GetValueAsync(PluginDataStoreGetRequest request, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        public Task SetValueAsync(PluginDataStoreSetRequest request, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        public Task RemoveValueAsync(PluginDataStoreRemoveRequest request, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }
    }
}

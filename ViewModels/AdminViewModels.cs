using MangedFileTransferV1.Models;

namespace MangedFileTransferV1.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int TotalUsers { get; set; }
        public int TotalFiles { get; set; }
        public int PublicFilesCount { get; set; }
        public int PrivateFilesCount { get; set; }
        public int SharedFilesCount { get; set; }
        public List<FileRecord> RecentFiles { get; set; } = new();
    }

    public class UserManagementViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public int FilesCount { get; set; }
    }
}

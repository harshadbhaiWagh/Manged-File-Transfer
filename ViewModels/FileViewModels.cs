using System.ComponentModel.DataAnnotations;
using MangedFileTransferV1.Models;

namespace MangedFileTransferV1.ViewModels
{
    public class FileUploadViewModel
    {
        [Required]
        [Display(Name = "Select File")]
        public IFormFile? File { get; set; }

        [Required]
        [Display(Name = "Access Type")]
        public AccessType AccessType { get; set; } = AccessType.Private;
    }

    public class FileShareViewModel
    {
        public int FileId { get; set; }
        public string FileName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [Display(Name = "Share with User (Email)")]
        public string ShareWithEmail { get; set; } = string.Empty;
    }

    public class FileListViewModel
    {
        public IEnumerable<FileRecord> Files { get; set; } = new List<FileRecord>();
        public bool IsAdmin { get; set; }
        public string? CurrentUserId { get; set; }
    }
}

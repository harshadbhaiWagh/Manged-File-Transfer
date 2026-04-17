using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MangedFileTransferV1.Models
{
    public enum AccessType
    {
        Public,
        Private,
        Shared
    }

    public class FileRecord
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(255)]
        public string FileName { get; set; } = string.Empty;

        [Required]
        public string FileUrl { get; set; } = string.Empty;

        [Required]
        public string CloudinaryPublicId { get; set; } = string.Empty;

        [Required]
        public string UploadedById { get; set; } = string.Empty;

        [ForeignKey("UploadedById")]
        public virtual ApplicationUser? UploadedBy { get; set; }

        [Required]
        public AccessType AccessType { get; set; } = AccessType.Private;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public long Size { get; set; }

        // Navigation properties
        public virtual ICollection<FileAccessRecord> SharedAccess { get; set; } = new List<FileAccessRecord>();
    }
}

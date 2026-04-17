using Microsoft.AspNetCore.Identity;

namespace MangedFileTransferV1.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string Name { get; set; } = string.Empty;
        public string Role { get; set; } = "User"; // Default role
        
        // Navigation properties
        public virtual ICollection<FileRecord> UploadedFiles { get; set; } = new List<FileRecord>();
    }
}

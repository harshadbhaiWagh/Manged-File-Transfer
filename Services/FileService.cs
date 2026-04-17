using Microsoft.EntityFrameworkCore;
using MangedFileTransferV1.Data;
using MangedFileTransferV1.Models;

namespace MangedFileTransferV1.Services
{
    public interface IFileService
    {
        Task<IEnumerable<FileRecord>> GetUserFilesAsync(string userId, bool isAdmin = false);
        Task<FileRecord?> GetFileByIdAsync(int fileId);
        Task<bool> HasAccessAsync(int fileId, string userId, bool isAdmin = false);
        Task<FileRecord> CreateFileAsync(FileRecord file);
        Task<bool> DeleteFileAsync(int fileId);
        Task<bool> ShareFileAsync(int fileId, string sharedWithEmail);
        Task<IEnumerable<ApplicationUser>> GetAllUsersAsync(); // Needed for sharing/admin
    }

    public class FileService : IFileService
    {
        private readonly ApplicationDbContext _context;
        private readonly ICloudinaryService _cloudinaryService;

        public FileService(ApplicationDbContext context, ICloudinaryService cloudinaryService)
        {
            _context = context;
            _cloudinaryService = cloudinaryService;
        }

        public async Task<IEnumerable<FileRecord>> GetUserFilesAsync(string userId, bool isAdmin = false)
        {
            if (isAdmin)
            {
                return await _context.Files
                    .Include(f => f.UploadedBy)
                    .OrderByDescending(f => f.CreatedAt)
                    .ToListAsync();
            }

            // Files owned by user OR Public files OR Shared with user
            return await _context.Files
                .Include(f => f.UploadedBy)
                .Where(f => f.UploadedById == userId || 
                            f.AccessType == AccessType.Public || 
                            f.SharedAccess.Any(sa => sa.UserId == userId))
                .OrderByDescending(f => f.CreatedAt)
                .ToListAsync();
        }

        public async Task<FileRecord?> GetFileByIdAsync(int fileId)
        {
            return await _context.Files
                .Include(f => f.UploadedBy)
                .Include(f => f.SharedAccess)
                .FirstOrDefaultAsync(f => f.Id == fileId);
        }

        public async Task<bool> HasAccessAsync(int fileId, string userId, bool isAdmin = false)
        {
            if (isAdmin) return true;

            var file = await _context.Files
                .Include(f => f.SharedAccess)
                .FirstOrDefaultAsync(f => f.Id == fileId);

            if (file == null) return false;

            if (file.AccessType == AccessType.Public) return true;
            if (file.UploadedById == userId) return true;
            if (file.SharedAccess.Any(sa => sa.UserId == userId)) return true;

            return false;
        }

        public async Task<FileRecord> CreateFileAsync(FileRecord file)
        {
            _context.Files.Add(file);
            await _context.SaveChangesAsync();
            return file;
        }

        public async Task<bool> DeleteFileAsync(int fileId)
        {
            var file = await _context.Files.FindAsync(fileId);
            if (file == null) return false;

            // Remove from Cloudinary first
            if (!string.IsNullOrEmpty(file.CloudinaryPublicId))
            {
                await _cloudinaryService.DeleteFileAsync(file.CloudinaryPublicId);
            }

            _context.Files.Remove(file);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> ShareFileAsync(int fileId, string sharedWithEmail)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == sharedWithEmail);
            if (user == null) return false;

            var file = await _context.Files.FindAsync(fileId);
            if (file == null) return false;

            // Check if already shared
            var alreadyShared = await _context.FileAccesses
                .AnyAsync(sa => sa.FileId == fileId && sa.UserId == user.Id);
            
            if (alreadyShared) return true;

            var access = new FileAccessRecord
            {
                FileId = fileId,
                UserId = user.Id
            };

            _context.FileAccesses.Add(access);
            
            // If it was private, update to shared? Actually, AccessType is just a hint. 
            // Better to keep it consistent if explicitly shared.
            if (file.AccessType == AccessType.Private)
            {
                file.AccessType = AccessType.Shared;
            }

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<ApplicationUser>> GetAllUsersAsync()
        {
            return await _context.Users.ToListAsync();
        }
    }
}

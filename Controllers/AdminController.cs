using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MangedFileTransferV1.Data;
using MangedFileTransferV1.Models;
using MangedFileTransferV1.Services;
using MangedFileTransferV1.ViewModels;

namespace MangedFileTransferV1.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IFileService _fileService;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(ApplicationDbContext context, IFileService fileService, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _fileService = fileService;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var totalUsers = await _context.Users.CountAsync();
            var totalFiles = await _context.Files.CountAsync();
            var publicFiles = await _context.Files.CountAsync(f => f.AccessType == AccessType.Public);
            var privateFiles = await _context.Files.CountAsync(f => f.AccessType == AccessType.Private);
            var sharedFiles = await _context.Files.CountAsync(f => f.AccessType == AccessType.Shared);

            var model = new AdminDashboardViewModel
            {
                TotalUsers = totalUsers,
                TotalFiles = totalFiles,
                PublicFilesCount = publicFiles,
                PrivateFilesCount = privateFiles,
                SharedFilesCount = sharedFiles,
                RecentFiles = await _context.Files
                    .Include(f => f.UploadedBy)
                    .OrderByDescending(f => f.CreatedAt)
                    .Take(5)
                    .ToListAsync()
            };

            return View(model);
        }

        public async Task<IActionResult> Users()
        {
            // Fetch all users
            var users = await _context.Users.ToListAsync();

            // Build a dictionary of file counts
            var fileCounts = new Dictionary<string, int>();
            foreach (var user in users)
            {
                var count = await _context.Files.CountAsync(f => f.UploadedById == user.Id);
                fileCounts[user.Id] = count;
            }

            // Map to view models
            var userViewModels = users.Select(u => new UserManagementViewModel
            {
                Id = u.Id,
                Name = u.Name ?? "",
                Email = u.Email ?? "",
                Role = u.Role ?? "",
                FilesCount = fileCounts.GetValueOrDefault(u.Id, 0)
            }).ToList();

            return View(userViewModels);
        }

        public async Task<IActionResult> Files()
        {
            var files = await _context.Files
                .Include(f => f.UploadedBy)
                .OrderByDescending(f => f.CreatedAt)
                .ToListAsync();

            return View(files);
        }

        [HttpPost]
        public async Task<IActionResult> DeleteFile(int id)
        {
            var result = await _fileService.DeleteFileAsync(id);
            if (result)
            {
                TempData["Success"] = "File deleted successfully.";
            }
            else
            {
                TempData["Error"] = "Error deleting file.";
            }
            return RedirectToAction(nameof(Files));
        }

        [HttpPost]
        public async Task<IActionResult> DeleteUser(string id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            if (user.Role == "Admin")
            {
                TempData["Error"] = "Cannot delete an Admin user.";
                return RedirectToAction(nameof(Users));
            }

            // Delete all user files first (handled by EF Core if Cascade, but we have Restrict in OnModelCreating)
            // Actually, FileService.DeleteFileAsync handles Cloudinary. So we should loop through files.
            var userFiles = await _context.Files.Where(f => f.UploadedById == id).ToListAsync();
            foreach (var file in userFiles)
            {
                await _fileService.DeleteFileAsync(file.Id);
            }

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();

            TempData["Success"] = "User and their files deleted successfully.";
            return RedirectToAction(nameof(Users));
        }
    }
}

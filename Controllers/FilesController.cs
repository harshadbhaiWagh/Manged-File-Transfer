using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using MangedFileTransferV1.Models;
using MangedFileTransferV1.Services;
using MangedFileTransferV1.ViewModels;

namespace MangedFileTransferV1.Controllers
{
    [Authorize]
    public class FilesController : Controller
    {
        private readonly IFileService _fileService;
        private readonly ICloudinaryService _cloudinaryService;
        private readonly UserManager<ApplicationUser> _userManager;

        public FilesController(IFileService fileService, ICloudinaryService cloudinaryService, UserManager<ApplicationUser> userManager)
        {
            _fileService = fileService;
            _cloudinaryService = cloudinaryService;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var isAdmin = User.IsInRole("Admin");

            var files = await _fileService.GetUserFilesAsync(userId!, isAdmin);

            Console.WriteLine("=== DEBUG: FilesController.Index() ===");
            Console.WriteLine($"Total files fetched: {files.Count()}");
            foreach (var file in files)
            {
                Console.WriteLine($"FileId: {file.Id} | FileName: {file.FileName} | Size: {file.Size} bytes | UploadedById: {file.UploadedById}");
            }
            Console.WriteLine("=====================================");

            var model = new FileListViewModel
            {
                Files = files,
                IsAdmin = isAdmin,
                CurrentUserId = userId
            };

            return View(model);
        }

        [HttpGet]
        public IActionResult Upload()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upload(FileUploadViewModel model)
        {
            if (ModelState.IsValid && model.File != null)
            {
                // Validate file size (e.g., 10MB limit)
                if (model.File.Length > 10 * 1024 * 1024)
                {
                    ModelState.AddModelError("File", "File size cannot exceed 10MB.");
                    return View(model);
                }

                // Reject empty files
                if (model.File.Length == 0)
                {
                    ModelState.AddModelError("File", "File is empty or invalid.");
                    return View(model);
                }

                // Upload to Cloudinary
                var uploadResult = await _cloudinaryService.UploadFileAsync(model.File);

                if (uploadResult.Error != null)
                {
                    ModelState.AddModelError(string.Empty, "Cloudinary Upload Failed: " + uploadResult.Error.Message);
                    return View(model);
                }

                var userId = _userManager.GetUserId(User);

                var fileRecord = new FileRecord
                {
                    FileName = model.File.FileName,
                    FileUrl = uploadResult.SecureUrl.ToString(),
                    CloudinaryPublicId = uploadResult.PublicId,
                    UploadedById = userId!,
                    AccessType = model.AccessType,
                    CreatedAt = DateTime.UtcNow,
                    Size = model.File.Length
                };

                await _fileService.CreateFileAsync(fileRecord);

                return RedirectToAction(nameof(Index));
            }

            return View(model);
        }

        public async Task<IActionResult> Download(int id)
        {
            var userId = _userManager.GetUserId(User);
            var isAdmin = User.IsInRole("Admin");

            var hasAccess = await _fileService.HasAccessAsync(id, userId!, isAdmin);
            if (!hasAccess)
            {
                return Forbid();
            }

            var file = await _fileService.GetFileByIdAsync(id);
            if (file == null) return NotFound();

            // Production approach: Download from Cloudinary URL and stream to user
            // to avoid exposing direct URL if needed, or simply redirect if security allows.
            // Requirement says "Download through backend, not direct URL".
            
            using var client = new HttpClient();
            var response = await client.GetAsync(file.FileUrl);
            
            if (!response.IsSuccessStatusCode) return BadRequest("Could not download file from storage.");

            var fileBytes = await response.Content.ReadAsByteArrayAsync();
            return File(fileBytes, "application/octet-stream", file.FileName);
        }

        [HttpGet]
        public async Task<IActionResult> Share(int id)
        {
            var userId = _userManager.GetUserId(User);
            var file = await _fileService.GetFileByIdAsync(id);

            // File not found
            if (file == null)
            {
                TempData["Error"] = "File not found.";
                return RedirectToAction(nameof(Index));
            }

            // Check if current user is the owner
            if (file.UploadedById != userId)
            {
                // User-friendly message for non-owners
                TempData["Error"] = "You do not have permission to share this file. Only the owner can share it.";
                return RedirectToAction(nameof(Index));
            }

            var model = new FileShareViewModel
            {
                FileId = id,
                FileName = file.FileName
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Share(FileShareViewModel model)
        {
            if (ModelState.IsValid)
            {
                var success = await _fileService.ShareFileAsync(model.FileId, model.ShareWithEmail);
                if (success)
                {
                    TempData["Success"] = $"File shared with {model.ShareWithEmail}";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("ShareWithEmail", "User not found or sharing failed.");
            }
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = _userManager.GetUserId(User);
            var isAdmin = User.IsInRole("Admin");

            var file = await _fileService.GetFileByIdAsync(id);
            if (file == null) return NotFound();

            if (!isAdmin && file.UploadedById != userId)
            {
                return Forbid();
            }

            // Delete from Cloudinary
            var deleteResult = await _cloudinaryService.DeleteFileAsync(file.CloudinaryPublicId);
            
            // Delete from DB
            await _fileService.DeleteFileAsync(id);

            TempData["Success"] = "File deleted successfully.";
            return RedirectToAction(nameof(Index));
        }
    }
}



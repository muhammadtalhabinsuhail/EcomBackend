using EcomBackend.Auth.Services.Interfaces;
using EcomBackend.Dtos;
using EcomBackend.DTOs;
using EcomBackend.Interfaces;
using EcomBackend.Services;
using Microsoft.AspNetCore.Mvc;
using ShopZoneAdmin.Api.Interfaces;
using System.Security.Claims;
namespace EcomBackend.Controllers
{
    /// <summary>
    /// All admin-panel endpoints for Category and Product management.
    ///
    /// ABSTRACTION: this controller depends only on ICategoryService / IProductService /
    /// ICloudinaryService — it has zero knowledge of EF Core, Cloudinary, or SMTP. Those
    /// details live behind the interfaces and are injected by the DI container (see
    /// Program.cs registration at the bottom of this file's companion notes).
    /// </summary>
    [ApiController]
    [Route("api/admin")]
    // [Authorize(Roles = "admin,manager")]  // enable once your JWT auth is wired up
    public class AdminController : ControllerBase
    {
        private readonly ICategoryService _categoryService;
        private readonly IProductService _productService;
        private readonly ICloudinaryService _cloudinaryService;
        private readonly IReportService _reports;
        private readonly IAdminCustomerService _customerService;
        private readonly INotificationService _notificationService;

        public AdminController(
            ICategoryService categoryService,
            IProductService productService,
            ICloudinaryService cloudinaryService,
            IReportService reports,
            IAdminCustomerService customerService,   
            INotificationService notificationService
           )
        {
            _categoryService = categoryService;
            _productService = productService;
            _cloudinaryService = cloudinaryService;
            _reports = reports;
            _customerService = customerService;
            _notificationService = notificationService;
        }

        // Helper: reads the logged-in admin's id from the JWT claims once auth is wired up.
        // Returns null for now so the app still works without auth during development.
        private int? CurrentAdminId()
        {
            var claim = User?.FindFirst("adminId")?.Value;
            return int.TryParse(claim, out var id) ? id : null;
        }

        // ================================================================
        //  CATEGORIES
        // ================================================================

        // GET api/admin/categories
        [HttpGet("categories")]
        public async Task<IActionResult> GetCategories()
        {
            var categories = await _categoryService.GetAllAsync();
            return Ok(categories);
        }

        // GET api/admin/categories/5
        [HttpGet("categories/{id:int}")]
        public async Task<IActionResult> GetCategory(int id)
        {
            var category = await _categoryService.GetByIdAsync(id);
            if (category == null) return NotFound(new { message = "Category not found." });
            return Ok(category);
        }

        // POST api/admin/categories   (multipart/form-data — supports an icon file upload)
        [HttpPost("categories")]
        public async Task<IActionResult> CreateCategory([FromForm] CreateCategoryDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Name))
                return BadRequest(new { message = "Category name is required." });

            try
            {
                var created = await _categoryService.CreateAsync(dto);
                return CreatedAtAction(nameof(GetCategory), new { id = created.Id }, created);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Failed to create category.", detail = ex.Message });
            }
        }

        // PUT api/admin/categories/5   (multipart/form-data)
        [HttpPut("categories/{id:int}")]
        public async Task<IActionResult> UpdateCategory(int id, [FromForm] UpdateCategoryDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Name))
                return BadRequest(new { message = "Category name is required." });

            var updated = await _categoryService.UpdateAsync(id, dto);
            if (updated == null) return NotFound(new { message = "Category not found." });
            return Ok(updated);
        }

        // PATCH api/admin/categories/5/status  → toggles Active/Inactive
        [HttpPatch("categories/{id:int}/status")]
        public async Task<IActionResult> ToggleCategoryStatus(int id)
        {
            var updated = await _categoryService.ToggleStatusAsync(id);
            if (updated == null) return NotFound(new { message = "Category not found." });
            return Ok(updated);
        }

        // DELETE api/admin/categories/5
        [HttpDelete("categories/{id:int}")]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            try
            {
                var deleted = await _categoryService.DeleteAsync(id);
                if (!deleted) return NotFound(new { message = "Category not found." });
                return Ok(new { message = "Category deleted successfully." });
            }
            catch (InvalidOperationException ex)
            {
                // Thrown by CategoryService.DeleteAsync when the category still has
                // products or subcategories attached to it.
                return BadRequest(new { message = ex.Message });
            }
        }

        // ================================================================
        //  PRODUCTS
        // ================================================================

        // GET api/admin/products?search=&category=All&page=1&pageSize=10
        [HttpGet("products")]
        public async Task<IActionResult> GetProducts(
            [FromQuery] string? search,
            [FromQuery] string? category,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10)
        {
            var result = await _productService.GetAllAsync(search, category, page, pageSize);
            return Ok(result);
        }

        // GET api/admin/products/5
        [HttpGet("products/{id:int}")]
        public async Task<IActionResult> GetProduct(int id)
        {
            var product = await _productService.GetByIdAsync(id);
            if (product == null) return NotFound(new { message = "Product not found." });
            return Ok(product);
        }

        // GET api/admin/products/brands  (helper for the Add/Edit product brand dropdown)
        [HttpGet("products/brands")]
        public async Task<IActionResult> GetBrands()
        {
            var brands = await _productService.GetBrandsAsync();
            return Ok(brands);
        }

        // POST api/admin/products   (multipart/form-data — supports a product image upload)
        [HttpPost("products")]
        public async Task<IActionResult> CreateProduct([FromForm] CreateProductDto dto)
        {
            var validationError = ValidateProduct(dto.Name, dto.Price, dto.Stock, dto.Badge);
            if (validationError != null) return BadRequest(new { message = validationError });

            try
            {
                var created = await _productService.CreateAsync(dto, CurrentAdminId());
                return CreatedAtAction(nameof(GetProduct), new { id = created.Id }, created);
            }
            catch (InvalidOperationException ex)
            {
                // e.g. duplicate SKU — a validation problem, not a server fault.
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Failed to create product.", detail = ex.Message });
            }
        }

        // PUT api/admin/products/5   (multipart/form-data)
        [HttpPut("products/{id:int}")]
        public async Task<IActionResult> UpdateProduct(int id, [FromForm] UpdateProductDto dto)
        {
            var validationError = ValidateProduct(dto.Name, dto.Price, dto.Stock, dto.Badge);
            if (validationError != null) return BadRequest(new { message = validationError });

            try
            {
                var updated = await _productService.UpdateAsync(id, dto, CurrentAdminId());
                if (updated == null) return NotFound(new { message = "Product not found." });
                return Ok(updated);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Failed to update product.", detail = ex.Message });
            }
        }

        // PATCH api/admin/products/5/stock   → quick stock adjustment (used by Inventory page)
        [HttpPatch("products/{id:int}/stock")]
        public async Task<IActionResult> UpdateStock(int id, [FromBody] UpdateStockDto dto)
        {
            if (dto.Stock < 0) return BadRequest(new { message = "Stock cannot be negative." });

            try
            {
                var updated = await _productService.UpdateStockAsync(id, dto, CurrentAdminId());
                if (updated == null) return NotFound(new { message = "Product not found." });
                return Ok(updated);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Failed to update stock.", detail = ex.Message });
            }
        }

        // DELETE api/admin/products/5
        [HttpDelete("products/{id:int}")]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            var deleted = await _productService.DeleteAsync(id);
            if (!deleted) return NotFound(new { message = "Product not found." });
            return Ok(new { message = "Product deleted successfully." });
        }

        // ================================================================
        //  INVENTORY  (Inventory.tsx — stock list + per-product change history)
        // ================================================================

        // GET api/admin/inventory
        [HttpGet("inventory")]
        public async Task<IActionResult> GetInventory()
        {
            var items = await _productService.GetInventoryAsync();
            return Ok(items);
        }

        // GET api/admin/inventory/5/history
        [HttpGet("inventory/{productId:int}/history")]
        public async Task<IActionResult> GetInventoryHistory(int productId)
        {
            var history = await _productService.GetInventoryHistoryAsync(productId);
            return Ok(history);
        }

        // ================================================================
        //  STANDALONE IMAGE UPLOAD (optional helper the frontend can call
        //  to preview an image before submitting the rest of the form)
        // ================================================================

        [HttpPost("upload-image")]
        public async Task<IActionResult> UploadImage(IFormFile file, [FromQuery] string folder = "misc")
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "No file uploaded." });

            try
            {
                var url = await _cloudinaryService.UploadImageAsync(file, folder);
                return Ok(new { url });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Image upload failed.", detail = ex.Message });
            }
        }

        // ------------------------------------------------------------------
        private static string? ValidateProduct(string name, decimal price, int stock, string? badge)
        {
            if (string.IsNullOrWhiteSpace(name)) return "Product name is required.";
            if (price <= 0) return "Enter a valid selling price.";
            if (stock < 0) return "Enter a valid stock quantity.";
            if (!ProductBadges.IsValid(badge))
                return $"Invalid badge value '{badge}'. Allowed: {string.Join(", ", ProductBadges.Allowed)}.";
            return null;
        }











        // ═══════════════════════════════════════════════════════════════════
        //  REPORTS  (Reports.tsx)
        // ═══════════════════════════════════════════════════════════════════

     

        /// <summary>Backs Reports.tsx's three tabs (Daily Sales / Weekly Sales / Inventory Report)
        /// in a single round-trip — real data, no mock arrays.</summary>
        [HttpGet("reports/page")]
        public async Task<IActionResult> GetReportsPage()
        {
            try
            {
                var result = await _reports.GetReportsPageAsync();
                return Ok(new { success = true, message = (string?)null, data = result });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Unexpected error: " + ex.Message, data = (object?) null });
            }
        }



        // ================================================================
        //  CUSTOMERS  (Customers.tsx list + CustomerDetail.tsx profile page)
        // ================================================================

        // GET api/admin/customers?search=&status=All&page=1&pageSize=10
        [HttpGet("customers")]
        public async Task<IActionResult> GetCustomers(
            [FromQuery] string? search,
            [FromQuery] string? status,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10)
        {
            var result = await _customerService.GetAllAsync(search, status, page, pageSize);
            return Ok(result);
        }

        // GET api/admin/customers/5
        [HttpGet("customers/{id:int}")]
        public async Task<IActionResult> GetCustomer(int id)
        {
            var customer = await _customerService.GetByIdAsync(id);
            if (customer == null) return NotFound(new { message = "Customer not found." });
            return Ok(customer);
        }



        // GET api/admin/notifications?filter=all|unread|order|inventory|customer|system|report
        [HttpGet("notifications")]
        public async Task<ActionResult<NotificationListDto>> GetNotifications([FromQuery] string filter = "all")
        {
            var adminId = CurrentAdminId() ?? 1; // TODO: remove "?? 1" fallback once JWT auth is enforced
            var result = await _notificationService.GetNotificationsAsync(adminId, filter);
            return Ok(result);
        }



        // GET api/admin/notifications/unread-count
        [HttpGet("notifications/unread-count")]
        public async Task<ActionResult<int>> GetUnreadNotificationCount()
        {
            var adminId = CurrentAdminId() ?? 1;
            var count = await _notificationService.GetUnreadCountAsync(adminId);
            return Ok(count);
        }

        // PUT api/admin/notifications/{id}/read
        [HttpPut("notifications/{id}/read")]
        public async Task<IActionResult> MarkNotificationRead(int id)
        {
            var adminId = CurrentAdminId() ?? 1;
            try
            {
                await _notificationService.MarkAsReadAsync(adminId, id);
                return NoContent();
            }
            catch (KeyNotFoundException)
            {
                return NotFound(new { message = $"Notification {id} not found." });
            }
        }

        // PUT api/admin/notifications/read-all
        [HttpPut("notifications/read-all")]
        public async Task<IActionResult> MarkAllNotificationsRead()
        {
            var adminId = CurrentAdminId() ?? 1;
            await _notificationService.MarkAllAsReadAsync(adminId);
            return NoContent();
        }

        // Helper — swap this out for however you currently pull the admin id
        // (e.g. from the JWT claims set at login).









    }
}


using EcomBackend.DTOs;

namespace EcomBackend.Interfaces
{
    public interface IProductService
    {
        Task<AdminPagedResult<ProductListItemDto>> GetAllAsync(string? search, string? category, int page, int pageSize);
        Task<ProductDto?> GetByIdAsync(int id);
        Task<ProductDto> CreateAsync(CreateProductDto dto, int? adminId);
        Task<ProductDto?> UpdateAsync(int id, UpdateProductDto dto, int? adminId);
        Task<bool> DeleteAsync(int id);
        Task<ProductDto?> UpdateStockAsync(int id, UpdateStockDto dto, int? adminId);
        Task<List<BrandDto>> GetBrandsAsync();
        Task<List<InventoryItemDto>> GetInventoryAsync();
        Task<List<InventoryLogDto>> GetInventoryHistoryAsync(int productId);


    }
}
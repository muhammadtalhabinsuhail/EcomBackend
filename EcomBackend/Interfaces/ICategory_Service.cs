using EcomBackend.DTOs;

namespace EcomBackend.Services.Interfaces;

public interface ICategory_Service
{
    Task<List<CategoryDto>> GetAllActiveAsync();
    Task<CategoryDto?> GetBySlugAsync(string slug);
}

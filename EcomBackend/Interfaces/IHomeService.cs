using EcomBackend.DTOs.Home;

namespace EcomBackend.Services.Interfaces;

public interface IHomeService
{
    Task<HomeFeedDto> GetHomeFeedAsync();
}
    
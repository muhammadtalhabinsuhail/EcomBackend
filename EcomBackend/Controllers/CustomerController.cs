using EcomBackend.Auth.DTOs;
using EcomBackend.Auth.Services.Interfaces;
using EcomBackend.Interfaces;
using Humanizer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Threading.Tasks;

namespace EcomBackend.Auth.Controllers
{
    /// <summary>
    /// Everything a logged-in customer does to *their own* account after auth is already
    /// established. Kept separate from AuthController on purpose: AuthController is about
    /// proving who you are (login/register/tokens/password recovery); this one is about
    /// what you do once you're already signed in. Every action here requires a valid
    /// Customer-role JWT and only ever touches the caller's own data (id comes from the
    /// token, never from the request body or route).
    /// </summary>
    [ApiController]
    [Authorize(Roles = "Customer")]
    [Route("api/customer")]
    public class CustomerController : ControllerBase
    {
        private readonly ICustomerService _customerService;
        private readonly ICloudinaryService _cloudinaryService;

        public CustomerController(ICustomerService customerService, ICloudinaryService cloudinaryService)
        {
            _customerService = customerService;
        }

        // GET api/customer/dashboard
        [HttpGet("dashboard")]
        public async Task<IActionResult> GetDashboard()
        {
            var result = await _customerService.GetDashboardSummaryAsync(CurrentUserId());
            return result.Success ? Ok(result) : NotFound(result);
        }

        // GET api/customer/address
        [HttpGet("address")]
        public async Task<IActionResult> GetAddress()
        {
            var result = await _customerService.GetAddressAsync(CurrentUserId());
            return Ok(result); // Data is null when no address exists yet - that's a valid state, not an error
        }

        // PUT api/customer/address  (create-or-update, since only one address exists per user)
        [HttpPut("address")]
        public async Task<IActionResult> UpsertAddress([FromBody] UpsertAddressDto dto)
        {
            var result = await _customerService.UpsertAddressAsync(CurrentUserId(), dto);
            return result.Success ? Ok(result) : BadRequest(result);
        }

        // DELETE api/customer/address
        [HttpDelete("address")]
        public async Task<IActionResult> DeleteAddress()
        {
            var result = await _customerService.DeleteAddressAsync(CurrentUserId());
            return result.Success ? Ok(result) : NotFound(result);
        }

        // POST api/customer/avatar  (multipart/form-data, field name "file")
        [HttpPost("avatar")]
        public async Task<IActionResult> UploadAvatar(IFormFile file)
        {
            try
            {

          
            var imageUrl = await _cloudinaryService.UploadImageAsync(file, "useravatar");
                return Ok(imageUrl);
            }
            catch (Exception ex){
                return  BadRequest();
            }


            //var result = await _customerService.UpdateAvatarAsync(CurrentUserId(), file);
            
        }

        private int CurrentUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}

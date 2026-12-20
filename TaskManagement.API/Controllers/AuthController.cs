using Microsoft.AspNetCore.Mvc;
using TaskManagement.Application.Services.Auth;
using RegisterRequest = TaskManagement.API.DTOs.Auth.RegisterRequest;
using LoginRequest = TaskManagement.API.DTOs.Auth.LoginRequest;
using TaskManagement.Application.Contracts.Identity;
using Microsoft.AspNetCore.Identity.Data;
namespace TaskManagement.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController(
        RegisterUserService registerUserService,
        LoginUserService loginUserService) : ControllerBase
    {
        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterRequest request)
        {
            IdentityResult result = await registerUserService.ExecuteAsync(request.Email, request.Password, request.FirstName, request.LastName);
            if (!result.Succeeded)
            return BadRequest(result.Errors);

            return StatusCode(201, new
            {
                Message = "Registration successful."
            });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginRequest request)
        {
            string? token = await loginUserService.ExecuteAsync(request.Email, request.Password);
            if(token is null) return Unauthorized(new {Message = "Invalid Email or Password"});

            return Ok(new {Token = token});
        }
    }
}

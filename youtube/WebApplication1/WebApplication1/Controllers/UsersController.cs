using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using WebApplication1.DTOs;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UsersController : ControllerBase
    {
        private readonly UserService _userService;

        public UsersController(UserService userService)
        {
            _userService = userService;
        }




        [HttpDelete("delete/{id}")]
        [Authorize(Roles = "Admin")] // Only Admin can call
        public IActionResult DeleteUser(int id)
        {
            var role = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Role)?.Value;

            if (string.IsNullOrEmpty(role))
                return Unauthorized("No role found in token.");

            var success = _userService.DeleteUser(id, role);

            if (!success)
                return StatusCode(500, "Failed to delete user. Please try again.");

            return Ok("User soft-deleted successfully.");
        }

        [HttpPost("register")]
        public IActionResult Register([FromBody] UserRegisterDto dto)
        {
            if (dto == null) return BadRequest("Invalid data");
            var success = _userService.Register(dto);
            return success ? Ok(new { Message = "User registered successfully" })
                           : BadRequest("User not created");
        }

        [Authorize] // JWT required
        [HttpGet("all")]
        public IActionResult GetAllUsers()
        {
            var users = _userService.GetAllUsers();
            return Ok(users);
        }


        [HttpPost("login")]
        public IActionResult Login([FromBody] UserLoginDto dto)
        {
            var token = _userService.Login(dto);
            return token != null ? Ok(new { Token = token, Message = "Login successful" })
                                 : Unauthorized(new { Message = "Invalid username or password" });
        }

        [Authorize]
        [HttpPut("update")]
        public IActionResult Update([FromBody] UserUpdateDto dto)


        {
            var success = _userService.UpdateUser(dto);
            return success ? Ok(new { Message = "User updated successfully" })
                           : BadRequest(new { Message = "User update failed" });
        }
    }







}

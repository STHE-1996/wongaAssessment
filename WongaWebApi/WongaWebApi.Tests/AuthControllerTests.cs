using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;
using System.Security.Claims;
using WongaWebApi.Controller;
using WongaWebApi.Data;
using WongaWebApi.Models;
using Xunit;

namespace WongaWebApi.WongaWebApi.Tests
{
    public class AuthControllerTests : IDisposable
    {
        private readonly AppDbContext _db;
        private readonly IConfiguration _config;
        private readonly AuthController _controller;

        public AuthControllerTests()
        {
        
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _db = new AppDbContext(options);

            var inMemorySettings = new Dictionary<string, string>
            {
                { "Jwt:Key", "super-secret-key-that-is-long-enough-32chars!" }
            };

            _config = new ConfigurationBuilder()
                .AddInMemoryCollection(inMemorySettings)
                .Build();

            _controller = new AuthController(_db, _config);
        }

        public void Dispose() => _db.Dispose();

        

        [Fact]
        public async Task Register_HappyPath_ReturnsOkWithUserDetails()
        {
            
            var dto = new UserRegisterDto("Jane", "Doe", "jane@example.com", "Password123!");

            var result = await _controller.Register(dto);

            var ok = Assert.IsType<OkObjectResult>(result);
            var body = ok.Value!;

            var id = (int)body.GetType().GetProperty("Id")!.GetValue(body)!;
            var firstName = (string)body.GetType().GetProperty("FirstName")!.GetValue(body)!;
            var email = (string)body.GetType().GetProperty("Email")!.GetValue(body)!;

            Assert.True(id > 0);
            Assert.Equal("Jane", firstName);
            Assert.Equal("jane@example.com", email);
        }

        [Fact]
        public async Task Register_HappyPath_PasswordIsHashedInDatabase()
        {
            var dto = new UserRegisterDto("Jane", "Doe", "jane@example.com", "Password123!");

            await _controller.Register(dto);

            var saved = await _db.Users.SingleAsync(u => u.Email == dto.Email);
            Assert.NotEqual(dto.Password, saved.PasswordHash);
            Assert.False(string.IsNullOrWhiteSpace(saved.PasswordHash));
        }

        [Fact]
        public async Task Register_DuplicateEmail_ReturnsBadRequest()
        {
           
            _db.Users.Add(new User
            {
                FirstName = "Existing",
                LastName = "User",
                Email = "sthe@gmail.com",
                PasswordHash = "somehash"
            });
            await _db.SaveChangesAsync();

            var dto = new UserRegisterDto("New", "User", "taken@example.com", "Password123!");

            var result = await _controller.Register(dto);

 
            var bad = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("Email already in use", bad.Value);
        }


        [Fact]
        public async Task Login_ValidCredentials_ReturnsOkWithToken()
        {
        
            var registerDto = new UserRegisterDto("John", "Smith", "john@example.com", "SecurePass1!");
            await _controller.Register(registerDto);

            var loginDto = new UserLoginDto("john@example.com", "SecurePass1!");

    
            var result = await _controller.Login(loginDto);

            var ok = Assert.IsType<OkObjectResult>(result);
            var body = ok.Value!;
            var token = (string)body.GetType().GetProperty("token")!.GetValue(body)!;

            Assert.False(string.IsNullOrWhiteSpace(token));
            Assert.Equal(3, token.Split('.').Length);
        }

        [Fact]
        public async Task Login_WrongPassword_ReturnsUnauthorized()
        {

            var registerDto = new UserRegisterDto("John", "Smith", "john@example.com", "CorrectPass!");
            await _controller.Register(registerDto);

            var loginDto = new UserLoginDto("john@example.com", "WrongPass!");


            var result = await _controller.Login(loginDto);

            var unauthorized = Assert.IsType<UnauthorizedObjectResult>(result);
            Assert.Equal("Invalid credentials", unauthorized.Value);
        }

        [Fact]
        public async Task Login_UnknownEmail_ReturnsUnauthorized()
        {

            var dto = new UserLoginDto("ghost@example.com", "AnyPass!");

            var result = await _controller.Login(dto);

            var unauthorized = Assert.IsType<UnauthorizedObjectResult>(result);
            Assert.Equal("Invalid credentials", unauthorized.Value);
        }


        [Fact]
        public async Task GetCurrentUser_AuthorizedUser_ReturnsCorrectProfile()
        {
            var user = new User
            {
                FirstName = "Alice",
                LastName = "Wonder",
                Email = "alice@example.com",
                PasswordHash = "irrelevant"
            };
            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            SetAuthenticatedUser(_controller, user.Id);


            var result = await _controller.GetCurrentUser();

 
            var ok = Assert.IsType<OkObjectResult>(result);
            var body = ok.Value!;

            var returnedId = (int)body.GetType().GetProperty("Id")!.GetValue(body)!;
            var returnedEmail = (string)body.GetType().GetProperty("Email")!.GetValue(body)!;

            Assert.Equal(user.Id, returnedId);
            Assert.Equal("alice@example.com", returnedEmail);
        }

        [Fact]
        public async Task GetCurrentUser_UserNotFoundInDb_ReturnsOkWithNull()
        {
            SetAuthenticatedUser(_controller, userId: 9999);

            var result = await _controller.GetCurrentUser();
            var ok = Assert.IsType<OkObjectResult>(result);
            Assert.Null(ok.Value);
        }

      

        private static void SetAuthenticatedUser(ControllerBase controller, int userId)
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Email, $"user{userId}@example.com")
            };

            var identity = new ClaimsIdentity(claims, authenticationType: "TestAuth");
            var principal = new ClaimsPrincipal(identity);

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = principal }
            };
        }
    }
}
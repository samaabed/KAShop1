using KASHOP.BLL.Common;
using KASHOP.DAL.DTO.Requests;
using KASHOP.DAL.DTO.Responses;
using KASHOP.DAL.Models;
using Mapster;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace KASHOP.BLL
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManger;
        private readonly IConfiguration _configuration;
        private readonly ITokenService _tokenService;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IEmailService _emailService;
        private readonly ILogger<AuthService> _logger;

        public AuthService(UserManager<ApplicationUser> userManger,
            IConfiguration configuration,
            ITokenService tokenService,
            SignInManager<ApplicationUser> signInManager,
            IEmailService emailService,
            ILogger<AuthService> logger)
        {
            _userManger = userManger;
            _configuration = configuration;
            _tokenService = tokenService;
            _signInManager = signInManager;
            _emailService = emailService;
            _logger = logger;
        }

        public async Task<Result<bool>> RegisterAsync(RegisterRequest request)
        {
            var user = request.Adapt<ApplicationUser>();

            var result = await _userManger.CreateAsync(user, request.Password);

            if (!result.Succeeded)
                return Result<bool>.Validation(result.Errors.Select(e => e.Description).ToList());

            var token = await _userManger.GenerateEmailConfirmationTokenAsync(user);
            var encodedToken = Uri.EscapeDataString(token);
            var link = $"https://localhost:7089/api/Auth/confirm-email?userId={user.Id}&token={encodedToken}";

            await _emailService.SendEmailAsync(user.Email, "Confirm Your Email", "" +
                "<div>"+
                $"<h2>Welcome {user.UserName}</h2>"+
                "<p>Please confirm your email by clicking on the link below</p>"+
                $"<a href='{link}'>Confirm Email</a>"+
                "</div>" 
                );

            await _userManger.AddToRoleAsync(user, "User");

            _logger.LogInformation("User {UserId} registered", user.Id);

            return Result<bool>.Success(true);
        }

        public async Task<Result<LoginResponse>> LoginAsync(LoginRequest request)
        {
            var user = await _userManger.FindByEmailAsync(request.Email);

            if (user is null)
            {
                _logger.LogWarning("Login failed: email not found {Email}", request.Email);
                return Result<LoginResponse>.UnAuthorized(["Invalid Email or Password"]);
            }
                

            var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, true);

            if (result.IsNotAllowed)
                return Result<LoginResponse>.Forbidden(["Confirm your email"]);

            if (result.IsLockedOut)
                return Result<LoginResponse>.Forbidden(["Account is locked, try again later"]);

            if (!result.Succeeded)
                return Result<LoginResponse>.UnAuthorized(["Invalid Email or Password"]);

            var token = await _tokenService.GenerateJwt(user);
            var response = new LoginResponse()
            {
                Token = token
            };

            return Result<LoginResponse>.Success(response);

        }

        public async Task<Result<bool>> ConfirmEmailAsync(string userId, string token)
        {
            var user = await _userManger.FindByIdAsync(userId);

            if (user is null)
                return Result<bool>.Validation(["Invalied confirmation link"]);

            if (user.EmailConfirmed)
                return Result<bool>.Success(true);

            var result = await _userManger.ConfirmEmailAsync(user, token);

            _logger.LogInformation("User {UserId} confirmed email", userId);

            return result.Succeeded ? Result<bool>.Success(true) : Result<bool>.Validation(["Invalied or expired confirmation link"]);
        }
    }
}

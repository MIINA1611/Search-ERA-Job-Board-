using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using JobBoard.Domain.Model;
using JobBoard.Infrastructure.DTO.AccountDTO;
using JobBoard.Infrastructure.Repository;
using JobBoard.Infrastructure.Repository.IServicesRepository;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace Job_Board_Graduation_Project.Controllers.Identity
{
    [Route("api/[controller]")]
    [ApiController]
    [AllowAnonymous]
    public class AccountController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IConfiguration _configuration;
        private readonly IEmailSender _emailSender;
        private readonly IEmailTemplateService _emailTemplate;
        private readonly ILogger<AccountController> _logger;

        public AccountController(IUnitOfWork unitOfWork,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<IdentityRole> roleManager,
            IConfiguration configuration,
            IEmailSender emailSender,
            IEmailTemplateService emailTemplate,
            ILogger<AccountController> logger)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _configuration = configuration;
            _emailSender = emailSender;
            _emailTemplate = emailTemplate;
            _logger = logger;
        }

        [HttpPost("Register")]
        public async Task<IActionResult> Register([FromBody] RegisterDTO registerDTO)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var user = new ApplicationUser
            {
                UserName = registerDTO.Email,
                Email = registerDTO.Email,
                PhoneNumber = registerDTO.PhoneNumber ?? "0000000000000",
                FirstName = registerDTO.FirstName,
                LastName = registerDTO.LastName,
                CurrentStatus = (int)Helper.UserStatus.Active,
                CreatedAt = DateTime.UtcNow,
                UserType = registerDTO.UserType,
                EmailConfirmed = false
            };

            var result = await _userManager.CreateAsync(user, registerDTO.Password);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return BadRequest(ModelState);
            }

            var resRole = await _userManager.AddToRoleAsync(user, user.UserType);
            if (!resRole.Succeeded)
            {
                await _userManager.DeleteAsync(user);
                return BadRequest(resRole.Errors);
            }

            try
            {
                var blankProfile = new Profile { Id = Guid.NewGuid(), UserId = user.Id };
                await _unitOfWork.Profile.AddAsync(blankProfile);
                await _unitOfWork.CompleteAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create profile for user: {UserId}", user.Id);

                var deleteResult = await _userManager.DeleteAsync(user);
                if (!deleteResult.Succeeded)
                {
                    _logger.LogError("Failed to rollback user {UserId} after profile creation failure", user.Id);
                }

                return StatusCode(500, "Database error while creating profile.");
            }

            try
            {
                var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                var confirmationLink = Url.Action("ConfirmEmail", "Account",
                    new { userId = user.Id, token = token }, Request.Scheme);

                var emailBody = await _emailTemplate.RenderTemplateAsync("EmailConfirmation",
                    new Dictionary<string, string>
                    {
                    { "TITLE", "Confirm Your Email - Searchera" },
                    { "USER_NAME", $"{user.FirstName} {user.LastName}" },
                    { "CONFIRMATION_LINK", confirmationLink ?? "#" }
                    });

                await _emailSender.SendEmailAsync(user.Email, "Confirm Your Email - Searchera", emailBody);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send confirmation email for user: {UserId}", user.Id);
                return Ok(new { message = "User registered, but failed to send confirmation email. Please contact support." });
            }

            return Ok(new { message = "User registered successfully. Please check your email to confirm your account." });
        }

        [HttpGet("ConfirmEmail")]
        public async Task<IActionResult> ConfirmEmail(string userId, string token)
        {
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token))
                return BadRequest("Invalid Email Confirmation Request");

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return NotFound($"Unable to load user with ID '{userId}'.");

            var result = await _userManager.ConfirmEmailAsync(user, token);

            var frontendUrl = _configuration["FrontendUrl"];

            if (result.Succeeded)
            {
                user.CurrentStatus = (int)Helper.UserStatus.Active;
                await _userManager.UpdateAsync(user);

                try
                {
                    var welcomeEmail = await _emailTemplate.RenderTemplateAsync("Welcome",
                        new Dictionary<string, string>
                        {
                    { "TITLE", "Welcome to Searchera!" },
                    { "USER_NAME", $"{user.FirstName} {user.LastName}" },
                    { "LOGIN_LINK", $"{frontendUrl}/login" }
                        });

                    await _emailSender.SendEmailAsync(
                        user.Email,
                        "Welcome to Searchera! 🎉",
                        welcomeEmail);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to send welcome email for user: {UserId}", user.Id);
                }

                // ✅ Redirect لصفحة نجاح في الفرونت
                return Redirect($"{frontendUrl}/email-confirmed?status=success");
            }

            // ✅ Redirect لصفحة فشل في الفرونت
            return Redirect($"{frontendUrl}/email-confirmed?status=failed");
        }

        [HttpPost("Login")]
        public async Task<IActionResult> Login([FromBody] LoginDTO DTOUser)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.FindByNameAsync(DTOUser.Email);
                if (user != null)
                {
                    if (user.LockoutEnd != null && user.LockoutEnd > DateTimeOffset.UtcNow)
                    {
                        return Unauthorized(new { message = "This Account is NOT AUTHORIZED" });
                    }

                    if (!user.EmailConfirmed)
                    {
                        return Unauthorized(new { message = "Please confirm your email before logging in." });
                    }

                    var checkpass = await _userManager.CheckPasswordAsync(user, DTOUser.Password);

                    if (checkpass == true)
                    {
                        List<Claim> UserClaims = new List<Claim>
                    {
                        new Claim(ClaimTypes.NameIdentifier, user.Id),
                        new Claim(ClaimTypes.Name, user.UserName),
                        new Claim(ClaimTypes.Email, user.Email),
                        new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
                    };

                        var UserRoles = await _userManager.GetRolesAsync(user);
                        foreach (var role in UserRoles)
                        {
                            UserClaims.Add(new Claim(ClaimTypes.Role, role));
                        }

                        var SignKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["JWT:Key"]));
                        var token = new JwtSecurityToken(
                           issuer: _configuration["JWT:Issuer"],
                           audience: _configuration["JWT:Audience"],
                           expires: DateTime.Now.AddDays(30),
                            claims: UserClaims,
                            signingCredentials: new SigningCredentials(SignKey, SecurityAlgorithms.HmacSha256)
                        );

                        return Ok(new
                        {
                            token = new JwtSecurityTokenHandler().WriteToken(token),
                            expiration = token.ValidTo
                        });
                    }
                }
                return Unauthorized("Invalid Email or Password");
            }
            return BadRequest(ModelState);
        }

        [HttpGet("ExternalLogin")]
        public IActionResult ExternalLogin(string provider, string role, string returnUrl = null)
        {
            if (string.IsNullOrEmpty(role) || (role != Helper.JobSeekerRole && role != Helper.EmployerRole))
                return BadRequest("A valid role (JobSeeker or Employer) is required.");

            var finalReturnUrl = string.IsNullOrEmpty(returnUrl)
                ? $"{_configuration["FrontendUrl"]}/auth-callback"
                : returnUrl;

            var redirectUrl = Url.Action("ExternalLoginCallback", "Account", new { role, returnUrl = finalReturnUrl });
            var properties = _signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);
            return Challenge(properties, provider);
        }

        [HttpGet("ExternalLoginCallback")]
        public async Task<IActionResult> ExternalLoginCallback(string role, string returnUrl, string remoteError = null)
        {
            if (remoteError != null) return Redirect($"{returnUrl}?error={Uri.EscapeDataString(remoteError)}");

            var info = await _signInManager.GetExternalLoginInfoAsync();
            if (info == null) return Redirect($"{returnUrl}?error=ExternalInfoNotFound");

            var email = info.Principal.FindFirstValue(ClaimTypes.Email);

            var result = await _signInManager.ExternalLoginSignInAsync(info.LoginProvider, info.ProviderKey, isPersistent: false);

            if (result.Succeeded)
            {
                var user = await _userManager.FindByLoginAsync(info.LoginProvider, info.ProviderKey);
                return await RedirectToFrontend(user!, returnUrl);
            }

            var existingUser = await _userManager.FindByEmailAsync(email!);

            if (existingUser != null)
            {
                var addLoginResult = await _userManager.AddLoginAsync(existingUser, info);
                if (addLoginResult.Succeeded)
                {
                    return await RedirectToFrontend(existingUser, returnUrl);
                }
                return Redirect($"{returnUrl}?error=LinkingFailed");
            }

            var userNew = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FirstName = info.Principal.FindFirstValue(ClaimTypes.GivenName) ?? "",
                LastName = info.Principal.FindFirstValue(ClaimTypes.Surname) ?? "",
                UserType = role,
                EmailConfirmed = true,
                CurrentStatus = (int)Helper.UserStatus.Active,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await _userManager.CreateAsync(userNew);
            if (createResult.Succeeded)
            {
                await _userManager.AddToRoleAsync(userNew, role);
                await _userManager.AddLoginAsync(userNew, info);

                try
                {
                    var blankProfile = new Profile { Id = Guid.NewGuid(), UserId = userNew.Id };
                    await _unitOfWork.Profile.AddAsync(blankProfile);

                    if (role == Helper.EmployerRole)
                    {
                        await _unitOfWork.Company.AddAsync(new Company
                        {
                            Id = Guid.NewGuid(),
                            EmployerId = userNew.Id,
                            CompanyName = $"{userNew.FirstName}'s Company"
                        });
                    }

                    await _unitOfWork.CompleteAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to create profile/company for external login user: {UserId}", userNew.Id);
                    await _userManager.DeleteAsync(userNew);
                    return Redirect($"{returnUrl}?error=ProfileCreationFailed");
                }

                return await RedirectToFrontend(userNew, returnUrl);
            }

            return Redirect($"{returnUrl}?error=RegistrationFailed");
        }

        private async Task<string> CreateTokenString(ApplicationUser user)
        {
            var userRoles = await _userManager.GetRolesAsync(user);
            var authClaims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Name, user.UserName!),
            new Claim(ClaimTypes.Email, user.Email!),
            new Claim("UserType", user.UserType),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };

            foreach (var role in userRoles)
            {
                authClaims.Add(new Claim(ClaimTypes.Role, role));
            }

            var authSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["JWT:Key"]!));

            var token = new JwtSecurityToken(
                issuer: _configuration["JWT:Issuer"],
                audience: _configuration["JWT:Audience"],
                expires: DateTime.UtcNow.AddDays(30),
                claims: authClaims,
                signingCredentials: new SigningCredentials(authSigningKey, SecurityAlgorithms.HmacSha256)
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private async Task<IActionResult> GenerateTokenResponse(ApplicationUser user)
        {
            var tokenString = await CreateTokenString(user);
            return Ok(new
            {
                token = tokenString,
                expiration = DateTime.UtcNow.AddDays(30),
                userType = user.UserType
            });
        }

        private async Task<IActionResult> RedirectToFrontend(ApplicationUser user, string returnUrl)
        {
            var token = await CreateTokenString(user);
            var finalUrl = $"{returnUrl}?token={token}&userType={user.UserType}";
            return Redirect(finalUrl);
        }

        [HttpPost("ForgotPassword")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDTO model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var user = await _userManager.FindByEmailAsync(model.Email);

            if (user == null)
                return Ok("If your email exists in our system, you will receive a reset link.");

            try
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);

                var frontendUrl = _configuration["FrontendUrl"];
                var callbackUrl = $"{frontendUrl}/reset-password?token={Uri.EscapeDataString(token)}&email={Uri.EscapeDataString(user.Email)}";

                var emailBody = await _emailTemplate.RenderTemplateAsync("ResetPassword",
                    new Dictionary<string, string>
                    {
                    { "TITLE", "Reset Your Password - Searchera" },
                    { "USER_NAME", $"{user.FirstName} {user.LastName}" },
                    { "RESET_LINK", callbackUrl }
                    });

                await _emailSender.SendEmailAsync(
                    user.Email,
                    "Reset Your Password - Searchera",
                    emailBody);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send password reset email to: {Email}", model.Email);
            }

            return Ok("If your email exists in our system, you will receive a reset link.");
        }

        [HttpPost("ResetPassword")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDTO model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null) return BadRequest("Invalid Request");

            var result = await _userManager.ResetPasswordAsync(user, model.Token, model.NewPassword);

            if (result.Succeeded)
            {
                try
                {
                    var frontendUrl = _configuration["FrontendUrl"];
                    var confirmEmail = await _emailTemplate.RenderTemplateAsync("PasswordChanged",
                        new Dictionary<string, string>
                        {
                        { "TITLE", "Password Changed - Searchera" },
                        { "USER_NAME", $"{user.FirstName} {user.LastName}" },
                        { "CHANGE_DATE", DateTime.UtcNow.ToString("MMM dd, yyyy 'at' HH:mm 'UTC'") },
                        { "LOGIN_LINK", $"{frontendUrl}/login" }
                        });

                    await _emailSender.SendEmailAsync(
                        user.Email,
                        "Your Password Has Been Changed - Searchera",
                        confirmEmail);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to send password changed email to: {Email}", user.Email);
                }

                return Ok("Password has been reset successfully.");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return BadRequest(ModelState);
        }
    }
}


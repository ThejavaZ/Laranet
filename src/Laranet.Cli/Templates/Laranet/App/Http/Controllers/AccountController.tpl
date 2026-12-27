using System.ComponentModel.DataAnnotations;
using {{RootNamespace}}.Models;
using {{RootNamespace}}.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace {{RootNamespace}}.App.Http.Controllers;

/// <summary>
/// Web authentication views backed by ASP.NET Core Identity cookies.
/// <c>/api/Auth/*</c> stays JWT-only for API clients.
/// </summary>
public sealed class AccountController(
    UserManager<User> users,
    SignInManager<User> signIn,
    IResetLinkSender resetLinks,
    IConfiguration configuration,
    ILogger<AccountController> logger) : Controller
{
    /// <summary>Shows the sign-in form.</summary>
    [HttpGet("/login")]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null) =>
        View(new LoginForm { ReturnUrl = returnUrl });

    /// <summary>Signs in with a cookie on valid credentials.</summary>
    [HttpPost("/login")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginForm form)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var user = await users.FindByEmailAsync(form.Email.Trim().ToLowerInvariant());

        if (user is null)
        {
            // Deliberately identical whether the account exists or the password is wrong.
            ModelState.AddModelError(string.Empty, "Invalid email or password.");

            return View(form);
        }

        var result = await signIn.PasswordSignInAsync(
            user,
            form.Password,
            form.RememberMe,
            lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(
                string.Empty,
                result.IsLockedOut
                    ? "This account is temporarily locked. Try again later."
                    : "Invalid email or password.");

            return View(form);
        }

        logger.LogInformation("Signed in {Email}", user.Email);

        return Redirect(
            Url.IsLocalUrl(form.ReturnUrl) ? form.ReturnUrl! : "/users");
    }

    /// <summary>Shows the registration form when registration is enabled.</summary>
    [HttpGet("/register")]
    [AllowAnonymous]
    public IActionResult Register() => View(new RegisterForm());

    /// <summary>Creates an account and signs it in.</summary>
    [HttpPost("/register")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterForm form)
    {
        if (!configuration.GetValue("Auth:RegistrationEnabled", false))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var normalizedEmail = form.Email.Trim().ToLowerInvariant();
        var user = new User
        {
            Name = form.Name.Trim(),
            UserName = normalizedEmail,
            Email = normalizedEmail,
            EmailConfirmed = true,
        };

        var result = await users.CreateAsync(user, form.Password);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(form);
        }

        await signIn.SignInAsync(user, isPersistent: false);
        logger.LogInformation("Registered {Email}", user.Email);

        return RedirectToAction("Index", "Users");
    }

    /// <summary>Shows the forgot-password form.</summary>
    [HttpGet("/forgot-password")]
    [AllowAnonymous]
    public IActionResult ForgotPassword() => View(new ForgotPasswordForm());

    /// <summary>
    /// Generates a real Identity reset token and delivers it through
    /// <see cref="IResetLinkSender"/>; the response never reveals whether the
    /// account exists.
    /// </summary>
    [HttpPost("/forgot-password")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordForm form)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var user = await users.FindByEmailAsync(form.Email.Trim().ToLowerInvariant());

        if (user is not null && !string.IsNullOrEmpty(user.Email))
        {
            var token = await users.GeneratePasswordResetTokenAsync(user);
            var link = Url.Action(
                "ResetPassword",
                "Account",
                new { email = user.Email, token },
                Request.Scheme);

            if (!string.IsNullOrEmpty(link))
            {
                await resetLinks.SendAsync(user.Email, link, HttpContext.RequestAborted);
            }
        }

        TempData["Status"] =
            "If an account exists for that email, a password reset link has been sent.";

        return RedirectToAction(nameof(ForgotPassword));
    }

    /// <summary>Shows the password reset form for a token from the reset link.</summary>
    [HttpGet("/reset-password")]
    [AllowAnonymous]
    public IActionResult ResetPassword(string? email = null, string? token = null) =>
        View(new ResetPasswordForm
        {
            Email = email ?? string.Empty,
            Token = token ?? string.Empty,
        });

    /// <summary>Applies a password reset token.</summary>
    [HttpPost("/reset-password")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordForm form)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var user = await users.FindByEmailAsync(form.Email.Trim().ToLowerInvariant());

        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "This reset link is invalid or has expired.");

            return View(form);
        }

        var result = await users.ResetPasswordAsync(user, form.Token, form.Password);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(form);
        }

        logger.LogInformation("Password reset for {Email}", user.Email);
        TempData["Status"] = "Your password has been reset. Sign in with your new password.";

        return RedirectToAction(nameof(Login));
    }

    /// <summary>Signs out of the web cookie.</summary>
    [HttpPost("/logout")]
    [Authorize(AuthenticationSchemes = "Identity.Application")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();

        return RedirectToAction(nameof(Login));
    }

    /// <summary>Shows the authenticated user's profile.</summary>
    [HttpGet("/profile")]
    [Authorize(AuthenticationSchemes = "Identity.Application")]
    public async Task<IActionResult> Profile()
    {
        var user = await users.GetUserAsync(User);

        return user is null
            ? RedirectToAction(nameof(Login))
            : View(new ProfileForm
            {
                Name = user.Name ?? string.Empty,
                Email = user.Email ?? string.Empty,
            });
    }

    /// <summary>Updates the authenticated user's display name.</summary>
    [HttpPost("/profile")]
    [Authorize(AuthenticationSchemes = "Identity.Application")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileForm form)
    {
        var user = await users.GetUserAsync(User);

        if (user is null)
        {
            return RedirectToAction(nameof(Login));
        }

        if (!ModelState.IsValid)
        {
            return View(form);
        }

        user.Name = form.Name.Trim();
        var result = await users.UpdateAsync(user);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(form);
        }

        await signIn.RefreshSignInAsync(user);
        TempData["Status"] = "Your profile has been updated.";

        return RedirectToAction(nameof(Profile));
    }

    /// <summary>Sign-in form.</summary>
    public sealed record LoginForm
    {
        [Required, EmailAddress]
        public string Email { get; init; } = string.Empty;

        [Required, DataType(DataType.Password)]
        public string Password { get; init; } = string.Empty;

        public bool RememberMe { get; init; }

        public string? ReturnUrl { get; init; }
    }

    /// <summary>Registration form.</summary>
    public sealed record RegisterForm
    {
        [Required, MaxLength(100)]
        public string Name { get; init; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; init; } = string.Empty;

        [Required, DataType(DataType.Password), MinLength(12)]
        [RegularExpression(
            @"^(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).+$",
            ErrorMessage = "Use at least 12 characters, one uppercase letter, one digit, and one symbol.")]
        public string Password { get; init; } = string.Empty;
    }

    /// <summary>Forgot-password form.</summary>
    public sealed record ForgotPasswordForm
    {
        [Required, EmailAddress]
        public string Email { get; init; } = string.Empty;
    }

    /// <summary>Reset-password form.</summary>
    public sealed record ResetPasswordForm
    {
        [Required, EmailAddress]
        public string Email { get; init; } = string.Empty;

        [Required]
        public string Token { get; init; } = string.Empty;

        [Required, DataType(DataType.Password), MinLength(12)]
        [RegularExpression(
            @"^(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).+$",
            ErrorMessage = "Use at least 12 characters, one uppercase letter, one digit, and one symbol.")]
        public string Password { get; init; } = string.Empty;
    }

    /// <summary>Authenticated profile form.</summary>
    public sealed record ProfileForm
    {
        [Required, MaxLength(100)]
        public string Name { get; init; } = string.Empty;

        public string Email { get; init; } = string.Empty;
    }
}

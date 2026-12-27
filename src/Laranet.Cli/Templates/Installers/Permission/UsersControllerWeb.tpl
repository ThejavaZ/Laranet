using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using {{Namespace}}.Common;
using {{Namespace}}.Models;
using {{Namespace}}.Services.Interfaces;
using Laranet.Data.Pagination;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace {{Namespace}}.App.Http.Controllers;

/// <summary>
/// Web CRUD for users, authenticated with the Identity cookie. API clients keep
/// using <see cref="UserController"/>.
/// </summary>
[Authorize(AuthenticationSchemes = "Identity.Application")]
public sealed class UsersController(
    IUserService users,
    UserManager<User> userManager) : Controller
{
    /// <summary>Lists users with search, sorting, and pagination.</summary>
    [HttpGet("/users")]
    public async Task<IActionResult> Index(
        [FromQuery] PagedQuery query,
        CancellationToken cancellationToken)
    {
        var result = await users.ListAsync(query, cancellationToken);

        return View(result);
    }

    /// <summary>Shows the create-user form.</summary>
    [HttpGet("/users/create")]
    public IActionResult Create() => View(new CreateUserForm());

    /// <summary>Creates a user with a password the account can sign in with.</summary>
    [HttpPost("/users")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Store(CreateUserForm form)
    {
        if (!ModelState.IsValid)
        {
            return View("Create", form);
        }

        var normalizedEmail = form.Email.Trim().ToLowerInvariant();
        var user = new User
        {
            Name = form.Name.Trim(),
            UserName = normalizedEmail,
            Email = normalizedEmail,
            EmailConfirmed = true,
        };
        var result = await userManager.CreateAsync(user, form.Password);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View("Create", form);
        }

        TempData["Status"] = $"User '{user.Email}' created.";

        return RedirectToAction(nameof(Index));
    }

    /// <summary>Shows the edit form for one user.</summary>
    [HttpGet("/users/{id}/edit")]
    public async Task<IActionResult> Edit(string id, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(id, cancellationToken);

        if (user is null)
        {
            return NotFound();
        }

        ViewData["UserId"] = id;

        return View(new EditUserForm
        {
            Name = user.Name ?? string.Empty,
            Email = user.Email ?? string.Empty,
            Status = user.Status,
        });
    }

    /// <summary>Updates a user's name, email, and status.</summary>
    [HttpPost("/users/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(
        string id,
        EditUserForm form,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            ViewData["UserId"] = id;

            return View("Edit", form);
        }

        var updated = await users.UpdateAsync(
            id,
            form.Name,
            form.Email,
            form.Status,
            cancellationToken);

        if (updated is null)
        {
            TempData["Error"] = "The user no longer exists.";

            return RedirectToAction(nameof(Index));
        }

        TempData["Status"] = $"User '{updated.Email}' updated.";

        return RedirectToAction(nameof(Index));
    }

    /// <summary>Deletes a user; an administrator cannot delete their own account.</summary>
    [HttpPost("/users/{id}/delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.Equals(currentUserId, id, StringComparison.Ordinal))
        {
            TempData["Error"] = "You cannot delete your own account.";

            return RedirectToAction(nameof(Index));
        }

        if (await users.DeleteAsync(id, cancellationToken))
        {
            TempData["Status"] = "User deleted.";
        }
        else
        {
            TempData["Error"] = "The user no longer exists.";
        }

        return RedirectToAction(nameof(Index));
    }

    /// <summary>Create-user form bound from the browser.</summary>
    public sealed record CreateUserForm
    {
        [Required]
        [MaxLength(100)]
        public string Name { get; init; } = string.Empty;

        [Required]
        [EmailAddress]
        [MaxLength(255)]
        public string Email { get; init; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        [MinLength(12)]
        [RegularExpression(
            @"^(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).+$",
            ErrorMessage = "Use at least 12 characters, one uppercase letter, one digit, and one symbol.")]
        public string Password { get; init; } = string.Empty;
    }

    /// <summary>Edit-user form bound from the browser.</summary>
    public sealed record EditUserForm
    {
        [Required]
        [MaxLength(100)]
        public string Name { get; init; } = string.Empty;

        [Required]
        [EmailAddress]
        [MaxLength(255)]
        public string Email { get; init; } = string.Empty;

        public bool Status { get; init; } = true;
    }
}

using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using {{Namespace}}.Common;
using {{Namespace}}.Models;
using {{Namespace}}.Services.Interfaces;
using Laranet.Data.Pagination;
using Laranet.Permission;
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
    UserManager<User> userManager,
    RoleManager<IdentityRole> roles,
    PermissionCache cache) : Controller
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

    /// <summary>Shows the role assignments for one user.</summary>
    [HttpGet("/users/{id}/roles")]
    public async Task<IActionResult> UserRoles(string id, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(id, cancellationToken);

        if (user is null)
        {
            return NotFound();
        }

        return View("Roles", new UserRolesModel
        {
            User = user,
            Assigned = (await userManager.GetRolesAsync(user)).ToArray(),
            All = roles.Roles.OrderBy(role => role.Name).ToArray(),
        });
    }

    /// <summary>Replaces the Identity roles assigned to a user.</summary>
    [HttpPost("/users/{id}/roles")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateUserRoles(
        string id,
        List<string>? selected,
        CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(id, cancellationToken);

        if (user is null)
        {
            return NotFound();
        }

        var current = await userManager.GetRolesAsync(user);
        var requested = selected ?? [];
        var toRemove = current.Except(requested, StringComparer.Ordinal).ToArray();
        var toAdd = requested.Except(current, StringComparer.Ordinal).ToArray();
        var errors = new List<string>();

        if (toRemove.Length > 0)
        {
            var result = await userManager.RemoveFromRolesAsync(user, toRemove);

            if (!result.Succeeded)
            {
                errors.AddRange(result.Errors.Select(error => error.Description));
            }
        }

        if (toAdd.Length > 0)
        {
            var result = await userManager.AddToRolesAsync(user, toAdd);

            if (!result.Succeeded)
            {
                errors.AddRange(result.Errors.Select(error => error.Description));
            }
        }

        if (errors.Count > 0)
        {
            TempData["Error"] = string.Join("; ", errors);
        }
        else
        {
            // Role membership changes effective permissions; invalidate the cache.
            cache.Invalidate();
            TempData["Status"] = "Roles updated.";
        }

        return Redirect($"/users/{id}/roles");
    }

    /// <summary>User plus its Identity roles for the assignment screen.</summary>
    public sealed record UserRolesModel
    {
        public required User User { get; init; }

        public IReadOnlyList<string> Assigned { get; init; } = [];

        public IReadOnlyList<IdentityRole> All { get; init; } = [];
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

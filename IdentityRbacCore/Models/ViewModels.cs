using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace IdentityRbacCore.Models;

// ---------------------------------------------------------------- accesso e registrazione

public class LoginViewModel
{
    [Required]
    [EmailAddress]
    [Display(Name = "Email")]
    public string Email { get; set; } = "";

    [Required]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = "";

    [Display(Name = "Remember me?")]
    public bool RememberMe { get; set; }
}

public class RegisterViewModel
{
    [Required]
    [EmailAddress]
    [Display(Name = "Email")]
    public string Email { get; set; } = "";

    [Display(Name = "Name")]
    public string? Name { get; set; }

    [Display(Name = "SurName")]
    public string? SurName { get; set; }

    [Required]
    [StringLength(100, ErrorMessage = "The {0} must be at least {2} characters long.", MinimumLength = 6)]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = "";

    [DataType(DataType.Password)]
    [Display(Name = "Confirm password")]
    [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
    public string? ConfirmPassword { get; set; }
}

public class ForgotPasswordViewModel
{
    [Required]
    [EmailAddress]
    [Display(Name = "Email")]
    public string Email { get; set; } = "";
}

public class ResetPasswordViewModel
{
    [Required]
    [EmailAddress]
    [Display(Name = "Email")]
    public string Email { get; set; } = "";

    [Required]
    [StringLength(100, ErrorMessage = "The {0} must be at least {2} characters long.", MinimumLength = 6)]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = "";

    [DataType(DataType.Password)]
    [Display(Name = "Confirm password")]
    [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
    public string? ConfirmPassword { get; set; }

    public string? Code { get; set; }
}

public class ChangePasswordViewModel
{
    [Required]
    [DataType(DataType.Password)]
    [Display(Name = "Current password")]
    public string OldPassword { get; set; } = "";

    [Required]
    [StringLength(100, ErrorMessage = "The {0} must be at least {2} characters long.", MinimumLength = 6)]
    [DataType(DataType.Password)]
    [Display(Name = "New password")]
    public string NewPassword { get; set; } = "";

    [DataType(DataType.Password)]
    [Display(Name = "Confirm new password")]
    [Compare("NewPassword", ErrorMessage = "The new password and confirmation password do not match.")]
    public string? ConfirmPassword { get; set; }
}

public enum ManageMessageId
{
    ChangePasswordSuccess,
    Error
}

// ------------------------------------------------------------------------ amministrazione

public class RoleViewModel
{
    public int Id { get; set; }

    [Required(AllowEmptyStrings = false)]
    [StringLength(256)]
    [Display(Name = "RoleName")]
    public string Name { get; set; } = "";
}

public class RoleDetailsViewModel
{
    public ApplicationRole Role { get; set; } = new();
    public List<ApplicationUser> Users { get; set; } = new();
}

public class EditUserViewModel
{
    public int Id { get; set; }

    [Required(AllowEmptyStrings = false)]
    [EmailAddress]
    [Display(Name = "Email")]
    public string Email { get; set; } = "";

    [Display(Name = "Name")]
    public string? Name { get; set; }

    [Display(Name = "SurName")]
    public string? SurName { get; set; }

    public List<SelectListItem> GroupsList { get; set; } = new();
}

public class UserDetailsViewModel
{
    public ApplicationUser User { get; set; } = new();
    public List<string> GroupNames { get; set; } = new();
}

public class GroupViewModel
{
    public int Id { get; set; }

    [Required(AllowEmptyStrings = false)]
    [StringLength(256)]
    public string Name { get; set; } = "";

    public string? Description { get; set; }

    public List<SelectListItem> RolesList { get; set; } = new();
}

public class GroupDetailsViewModel
{
    public ApplicationGroup Group { get; set; } = new();
    public List<string> RoleNames { get; set; } = new();
}

// ------------------------------------------------------------------------------- elenchi

// Una pagina di un elenco, con i dati che servono alla vista per ordinamento, ricerca e paginazione.
public class PagedList<T>
{
    public List<T> Items { get; }
    public int PageNumber { get; }
    public int PageCount { get; }
    public int TotalItemCount { get; }
    public string? SortOrder { get; init; }
    public string? CurrentFilter { get; init; }

    public PagedList(List<T> items, int totalItemCount, int pageNumber, int pageSize)
    {
        Items = items;
        TotalItemCount = totalItemCount;
        PageNumber = pageNumber;
        PageCount = totalItemCount > 0 ? (int)Math.Ceiling(totalItemCount / (double)pageSize) : 0;
    }

    public PagerViewModel Pager => new(PageNumber, PageCount, SortOrder, CurrentFilter);
}

public record PagerViewModel(int PageNumber, int PageCount, string? SortOrder, string? CurrentFilter);

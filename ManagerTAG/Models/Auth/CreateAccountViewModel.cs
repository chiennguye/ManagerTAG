using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace ManagerTAG.Models.Auth
{
    public class CreateAccountViewModel
    {
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [MinLength(8, ErrorMessage = "Password have from 8 charactor")]
        public string Password { get; set; } = string.Empty;

        [Compare("Password", ErrorMessage = "Confirm password does not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Username is required.")]
        public string Username { get; set; } = string.Empty;

        public string? FullName { get; set; }
        public string? AvatarUrl { get; set; }

        public IFormFile? AvatarFile { get; set; }

        public string? PhoneNumber { get; set; }

        public List<int> SelectedRoleId { get; set; } = new List<int>();

    }
}

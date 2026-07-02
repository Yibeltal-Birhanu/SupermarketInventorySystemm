using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace managementSystem.Models.ViewModels
{
    public class AdminCreateUserViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MinLength(6)]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public List<string> Roles { get; set; } = new();
        public List<string> SelectedRoles { get; set; } = new();
    }
}

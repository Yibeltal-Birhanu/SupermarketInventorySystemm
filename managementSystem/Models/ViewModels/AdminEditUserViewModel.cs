using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace managementSystem.Models.ViewModels
{
    public class AdminEditUserViewModel
    {
        public string Id { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        public List<string> Roles { get; set; } = new();
        public List<string> SelectedRoles { get; set; } = new();

      
        [DataType(DataType.Password)]
        public string? NewPassword { get; set; }
    }
}

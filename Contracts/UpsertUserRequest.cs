using System.ComponentModel.DataAnnotations;

namespace UserManagementWebApi.Contracts
{
    public class UpsertUserRequest
    {
        private string _firstName = string.Empty;
        private string _lastName = string.Empty;
        private string _email = string.Empty;
        private string _department = string.Empty;

        [Required(ErrorMessage = "First name is required.")]
        [StringLength(
            50,
            MinimumLength = 2,
            ErrorMessage = "First name must be between 2 and 50 characters."
        )]
        public string FirstName
        {
            get => _firstName;
            set => _firstName = value?.Trim() ?? string.Empty;
        }

        [Required(ErrorMessage = "Last name is required.")]
        [StringLength(
            50,
            MinimumLength = 2,
            ErrorMessage = "Last name must be between 2 and 50 characters."
        )]
        public string LastName
        {
            get => _lastName;
            set => _lastName = value?.Trim() ?? string.Empty;
        }

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Email must be a valid email address.")]
        [StringLength(256, ErrorMessage = "Email cannot exceed 256 characters.")]
        public string Email
        {
            get => _email;
            set => _email = value?.Trim() ?? string.Empty;
        }

        [Required(ErrorMessage = "Department is required.")]
        [StringLength(
            100,
            MinimumLength = 2,
            ErrorMessage = "Department must be between 2 and 100 characters."
        )]
        public string Department
        {
            get => _department;
            set => _department = value?.Trim() ?? string.Empty;
        }
    }
}

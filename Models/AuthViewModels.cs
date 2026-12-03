


namespace ASPProject.Models
{
    public class LoginViewModel
    {
        public string? Email { get; set; }
        public string? Password { get; set; }
        public string? Role { get; set; }
        public bool RememberMe { get; set; }
        public string? ReturnUrl { get; set; }
    }

    public class RegisterViewModel
    {
        public string? FullName { get; set; }
        public string? Email { get; set; }
        public string? Password { get; set; }
        public string? ConfirmPassword { get; set; }
        public string? Role { get; set; }
    }

    public class AuthPageViewModel
    {
        public string ActiveRole { get; set; } = "Student";
        public string ActiveTab { get; set; } = "login";
        public string? Error { get; set; }
        public string? Success { get; set; }
        public string? FullName { get; set; }
        public string? Email { get; set; }
        public string? ReturnUrl { get; set; }
    }
}
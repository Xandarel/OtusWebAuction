using System.ComponentModel.DataAnnotations;

namespace OtusWebAuction.Auth.BL.Users.Register
{
    /// <summary>
    /// Запрос для регистрации пользователя
    /// </summary>
    public sealed record RegisterUserRequest
    {
        /// <summary>
        /// Имя
        /// </summary>
        [Required(ErrorMessage = "Имя обязательно")]
        public required string Name { get; set; }

        /// <summary>
        /// Фамилия
        /// </summary>
        [Required(ErrorMessage = "Фамилия обязательна")]
        public required string Surname { get; set; }

        /// <summary>
        /// Адресс электронной почты
        /// </summary>
        [Required(ErrorMessage = "Email обязателен")]
        [EmailAddress(ErrorMessage = "Неверный формат email")]
        public required string Email { get; set; }

        /// <summary>
        /// Пароль
        /// </summary>
        [Required(ErrorMessage = "Пароль обязателен")]
        [StringLength(50, MinimumLength = 8, ErrorMessage = "Пароль должен быть от {2} до {1} символов")]
        public required string Password { get; set; }
    }
}

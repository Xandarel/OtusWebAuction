using System.ComponentModel.DataAnnotations;

namespace OtusWebAuction.DB.Models
{
    /// <summary>
    /// Локальная проекция пользователя для внешних ключей.
    /// Полные данные живут в Auth-сервисе.
    /// </summary>
    public class User
    {
        [Key]
        public Guid Id { get; set; }

        public DateTime CreatedDate { get; set; }
    }
}

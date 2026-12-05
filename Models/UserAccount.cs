using System;

namespace JewelryStore.Models
{
    public enum UserRole
    {
        Admin,
        Master
        // GeneralManager — добавим как третью роль позже
    }

    public class UserAccount
    {
        public int Id { get; set; }
        public string Login { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public UserRole Role { get; set; }
        public string DisplayName { get; set; } = string.Empty;
    }
}
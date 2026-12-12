using QuanITSoft.Hotel.Core.Enums;

namespace QuanITSoft.Hotel.Core.Entities;

public sealed class User
{
    public int Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Username { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public string? Note { get; set; }

    public UserRole Role { get; set; } = UserRole.Receptionist;

    public string? Tel { get; set; }

    public string? Address { get; set; }

    public string? Born { get; set; }

    public bool IsCancel { get; set; }

    public DateTime CreateDate { get; set; }

    public string? CreateBy { get; set; }

    public DateTime? ModifiedDate { get; set; }

    public string? ModifiedBy { get; set; }

    public bool IsActive => !IsCancel;
}

using QuanITSoft.Hotel.Core.Enums;

namespace QuanITSoft.Hotel.Application.DTOs.Auth;

public sealed record AuthenticatedUserDto(
    int Id,
    string Username,
    string FullName,
    UserRole Role,
    string RoleDisplayName);

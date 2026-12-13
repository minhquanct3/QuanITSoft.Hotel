namespace QuanITSoft.Hotel.Application.Interfaces;

public interface ILicenseLimitProvider
{
    string CurrentEdition { get; }

    int MaxRooms { get; }
}

public sealed class DefaultLicenseLimitProvider : ILicenseLimitProvider
{
    public string CurrentEdition => "Standard";

    public int MaxRooms => 10;
}

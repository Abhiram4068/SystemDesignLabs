namespace EMS.Service.Configurations;

public class RateLimitSettings
{
    public LoginRateLimitSettings Login { get; set; } = new();
}

public class LoginRateLimitSettings
{
    public int PermitLimit { get; set; }

    public int WindowInMinutes { get; set; }

    public int QueueLimit { get; set; }
}
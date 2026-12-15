namespace AssetTracker.Api.Services;

public interface ICurrentUser
{
    string Name { get; }
}

public class CurrentUser : ICurrentUser
{
    private const string HeaderName = "X-User";
    private const string DefaultName = "anonymous";
    private const int MaxLength = 100;

    private readonly IHttpContextAccessor _accessor;

    public CurrentUser(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    public string Name
    {
        get
        {
            var value = _accessor.HttpContext?.Request.Headers[HeaderName].ToString().Trim();

            if (string.IsNullOrEmpty(value))
            {
                return DefaultName;
            }

            return value.Length > MaxLength ? value[..MaxLength] : value;
        }
    }
}

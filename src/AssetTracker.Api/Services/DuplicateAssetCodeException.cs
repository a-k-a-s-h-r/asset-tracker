namespace AssetTracker.Api.Services;

public class DuplicateAssetCodeException : Exception
{
    public DuplicateAssetCodeException(string assetCode)
        : base($"Asset code {assetCode} is already in use.")
    {
        AssetCode = assetCode;
    }

    public string AssetCode { get; }
}

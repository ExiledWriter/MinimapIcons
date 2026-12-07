using System.Numerics;

namespace MinimapIcons;

internal struct TerrainHeightCache
{
    private Vector2 _position;
    private float _height;
    private int _areaVersion;
    private long _dataAddress;
    private bool _hasValue;

    internal bool TryGet(Vector2 position, int areaVersion, long dataAddress, out float height)
    {
        height = _height;
        return _hasValue && _areaVersion == areaVersion && _dataAddress == dataAddress && _position == position;
    }
    internal void Store(Vector2 position, int areaVersion, long dataAddress, float height)
    {
        _position = position;
        _areaVersion = areaVersion;
        _dataAddress = dataAddress;
        _height = height;
        _hasValue = true;
    }
}

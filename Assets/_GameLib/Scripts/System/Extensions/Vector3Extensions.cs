using UnityEngine;

public static class Vector3Extensions
{
    public static Vector3 GetXY(this Vector3 self)
    {
        return new Vector3(self.x, self.y, 0.0f);
    }

    public static Vector3 GetXZ(this Vector3 self)
    {
        return new Vector3(self.x, 0.0f, self.z);
    }

    public static Vector3 GetYZ(this Vector3 self)
    {
        return new Vector3(0.0f, self.y, self.z);
    }

    /// <summary>
    /// インスタンスのコピーではなく、値のコピーをするために作成.
    /// </summary>
    public static Vector3 CopyValue(this Vector3 self)
    {
        return new Vector3(self.x, self.y, self.z);
    }

    //２点間の距離が指定範囲内か
    public static bool InRange(this Vector3 v0, Vector3 v1, float range)
    {
        return SqrDistance(v0, v1) < (range * range);
    }

    // 距離の2乗
    public static float SqrDistance(this Vector3 v0, Vector3 v1)
    {
        return (v0 - v1).sqrMagnitude;
    }

    // 全要素同じVector3を作成
    public static Vector3 CreateSetVector(float value)
    {
        return new Vector3(value, value, value);
    }
}

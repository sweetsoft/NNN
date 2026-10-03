using UnityEngine;
using System.Collections;

/// <summary>
/// 時間で消滅
/// </summary>
public class DestroyFromTime : MonoBehaviour
{
	/// <summary>
	/// 生存時間
	/// </summary>
	public float AliveTime;

	float m_TimeCount = 0.0f;

	void Update()
	{
		m_TimeCount += Time.deltaTime;
		if (m_TimeCount >= AliveTime)
		{
			Destroy(this.gameObject);
		}
	}
}

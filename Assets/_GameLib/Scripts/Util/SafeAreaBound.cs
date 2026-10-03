using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>
/// iPhoneXセーフエリア対応
/// </summary>
public class SafeAreaBound : MonoBehaviour
{
	public RectTransform Target;

	void ApplySafeArea(Rect area)
	{
		var anchorMin = area.position;
		var anchorMax = area.position + area.size;
		anchorMin.x /= Screen.width;
		anchorMin.y /= Screen.height;
		anchorMax.x /= Screen.width;
		anchorMax.y /= Screen.height;
		Target.anchorMin = anchorMin;
		Target.anchorMax = anchorMax;
	}

    private void Awake()
    {
		Rect safeArea = Screen.safeArea;

		ApplySafeArea(safeArea);
	}
}

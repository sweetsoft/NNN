using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class SceneData : ScriptableObject
{
	[System.Serializable]
	public class Param
	{
		public string Name;
		public int  No;
	}

	[SerializeField]
	public List<Param> list = new List<Param>();
}

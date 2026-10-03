using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ターゲットへ移動
/// </summary>
public class AutoTargetMove : MonoBehaviour
{
	public Vector3 TargetPosition;
	public float MoveSpeed;

	Vector3 m_StartPos;
	Vector3 m_MovePow;

    private void Awake()
    {
		m_MovePow = Vector3.zero;
	}

	void Start()
    {
		m_StartPos = this.transform.position;
	}

    // Update is called once per frame
    void Update()
    {
		var diff = this.TargetPosition - this.transform.position;
		var dir = diff.normalized;
		m_MovePow = dir * this.MoveSpeed * Time.deltaTime;

		this.transform.position += m_MovePow;
    }
}

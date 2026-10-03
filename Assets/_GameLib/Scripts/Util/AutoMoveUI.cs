using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AutoMoveUI : MonoBehaviour
{
	public Vector3 MoveSpeed;
	public Vector3 MoveMinLimit = new Vector3(-100.0f,-100.0f,-100.0f);
    public Vector3 MoveMaxLimit = new Vector3(100.0f, 100.0f, 100.0f);

    Vector3 m_StartPos;
	Vector3 m_MovePow;

    RectTransform m_RectTransform;

	// Start is called before the first frame update
	void Start()
    {
        m_RectTransform = GetComponent<RectTransform>();
        m_StartPos = this.transform.position;
		m_MovePow = Vector3.zero;
	}

    // Update is called once per frame
    void Update()
    {
		var mov = MoveSpeed * Time.deltaTime;
		var x = m_RectTransform.anchoredPosition.x + mov.x;
		var y = m_RectTransform.anchoredPosition.y + mov.y;

		if (x < MoveMinLimit.x)	x = MoveMaxLimit.x;
        if (y < MoveMinLimit.y) y = MoveMaxLimit.y;

        if (x > MoveMaxLimit.x) x = MoveMinLimit.x;
        if (y > MoveMaxLimit.y) y = MoveMinLimit.y;

        m_RectTransform.anchoredPosition = new Vector2(x, y);
    }
}

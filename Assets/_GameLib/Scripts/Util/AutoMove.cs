using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AutoMove : MonoBehaviour
{
	public Vector3 MoveSpeed;
	public Vector3 MoveMinLimit = new Vector3(-100.0f,-100.0f,-100.0f);
    public Vector3 MoveMaxLimit = new Vector3(100.0f, 100.0f, 100.0f);

    void Update()
    {
		var mov = MoveSpeed * Time.deltaTime;
		var x = this.transform.position.x + mov.x;
		var y = this.transform.position.y + mov.y;

		if (x < MoveMinLimit.x)	x = MoveMaxLimit.x;
        if (y < MoveMinLimit.y) y = MoveMaxLimit.y;

        if (x > MoveMaxLimit.x) x = MoveMinLimit.x;
        if (y > MoveMaxLimit.y) y = MoveMinLimit.y;

        this.transform.position = new Vector3(x, y, this.transform.position.z);
    }
}
